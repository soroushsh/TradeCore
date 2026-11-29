using System.Numerics;
using TradeCore.Application.FinancialArithmetic;
using TradeCore.Application.FinancialArithmetic.Reservations;

namespace TradeCore.UnitTests;

/// <summary>TEST ONLY: shared in-memory authority, no IO/DB/process durability. Global account
/// CAS deliberately serializes conflicting simulated callers. Limits are explicit fixture inputs.</summary>
internal sealed class OfflineReservationBacking(ReservationOwner owner, ReservationAmounts ceiling,
    AllowedDirections directions, MoneyUnits parentRiskCeiling, ReservationAccountingDomain accountingDomain)
{
    internal readonly object Gate = new();
    internal readonly ReservationOwner Owner = owner;
    internal readonly ReservationAccountingDomain AccountingDomain = accountingDomain;
    internal ReservationAmounts Available = ceiling;
    internal AllowedDirections Directions = directions;
    internal MoneyUnits ParentRiskCeiling = parentRiskCeiling;
    internal BigInteger Version;
    internal BigInteger Fence = 1;
    internal Dictionary<Guid, ReservationAccountState> States = [];
    internal Dictionary<Guid, ReservationStageReceipt> Receipts = [];
    internal bool FinancialMarker;
}

internal enum OfflineStageMutation { State, Receipt, Availability }
internal enum OfflineTransactionLifecycle { Active, Staging, Validating, Faulted, Committed, RolledBack, Aborted }

/// <summary>TEST ONLY. All lifecycle decisions, coherent reads and fact/participant writes
/// serialize under backing.Gate. Stage linearizes its provisional write while Active;
/// Commit/Rollback close under that same lock. Staging/Validating reject reentrant operations.
/// Resolve's AfterResolve observer runs after its locked snapshot, so the ordinary Stage
/// revalidation must handle observer/concurrent changes. Pre-lock hooks only control test schedules.
/// Validation callbacks must be synchronous, bounded, side-effect-free and must not wait for
/// another operation needing this lock. No callback runs between final replacement assignments.</summary>
internal sealed class OfflineReservationTransaction : ICallerOwnedReservationTransaction
{
    private readonly OfflineReservationBacking backing;
    private readonly BigInteger startingVersion;
    private BigInteger localVersion;
    private ReservationAmounts available;
    private readonly Dictionary<Guid, ReservationAccountState> states;
    private readonly Dictionary<Guid, ReservationStageReceipt> receipts;
    private OfflineTransactionLifecycle lifecycle;
    private bool hasDependentExposure;
    private UnusedReleaseAuthority releaseAuthority;
    private bool financialMarker;
    private Action? afterResolve;
    private Action<OfflineStageMutation>? afterStageMutation;
    internal OfflineTransactionLifecycle Lifecycle { get { lock (backing.Gate) return lifecycle; } }
    internal bool HasDependentExposure { get { lock (backing.Gate) return hasDependentExposure; }
        set => SetWhileActive(() => hasDependentExposure = value); }
    internal UnusedReleaseAuthority ReleaseAuthority { get { lock (backing.Gate) return releaseAuthority; }
        set => SetWhileActive(() => releaseAuthority = value); }
    internal bool FinancialMarker { get { lock (backing.Gate) return financialMarker; }
        set => SetWhileActive(() => financialMarker = value); }
    internal Action? AfterResolve { get { lock (backing.Gate) return afterResolve; }
        set => SetWhileActive(() => afterResolve = value); }
    internal Action<OfflineStageMutation>? AfterStageMutation { get { lock (backing.Gate) return afterStageMutation; }
        set => SetWhileActive(() => afterStageMutation = value); }
    internal Action? BeforeStageLock { get; init; }
    internal Action? BeforeCommitLock { get; init; }
    public ReservationOwner Owner => backing.Owner;
    public BigInteger WriterFence { get; }
    public AllowedDirections Directions { get; }

    internal OfflineReservationTransaction(OfflineReservationBacking backing)
    {
        this.backing = backing;
        lock (backing.Gate)
        {
            startingVersion = localVersion = backing.Version;
            WriterFence = backing.Fence;
            Directions = backing.Directions;
            available = backing.Available;
            states = new(backing.States);
            receipts = new(backing.Receipts);
            financialMarker = backing.FinancialMarker;
        }
    }

    public ReservationTransactionSnapshot Resolve(ReservationIdentity identity, Guid operationId)
    {
        ReservationTransactionSnapshot snapshot;
        Action? observer;
        lock (backing.Gate)
        {
            EnsureActive();
            snapshot = Snapshot(identity, operationId);
            observer = afterResolve;
        }
        observer?.Invoke();
        return snapshot;
    }

    private ReservationTransactionSnapshot Snapshot(ReservationIdentity identity, Guid operationId)
    {
        if (identity.Owner != Owner) throw new InvalidOperationException("Test transaction owner mismatch.");
        var snapshot = new ReservationTransactionSnapshot(states.GetValueOrDefault(identity.ReservationId),
            receipts.GetValueOrDefault(operationId), available, backing.AccountingDomain, localVersion, backing.Fence,
            hasDependentExposure, releaseAuthority, new(backing.ParentRiskCeiling.Value - states.Values
                .Where(s => s.Identity.ParentTradeId == identity.ParentTradeId)
                .Aggregate(BigInteger.Zero, (sum, s) => sum + s.Granted.Risk.Value)));
        return snapshot;
    }

    public ReservationStageResult Stage(PreparedReservationChange change)
    {
        ArgumentNullException.ThrowIfNull(change);
        BeforeStageLock?.Invoke();
        lock (backing.Gate)
        {
            EnsureActive();
            if (change.Request.Identity.Owner != Owner) return Rejected("ownership");
            if (WriterFence != backing.Fence || change.ExpectedFence != backing.Fence) return Rejected("stale-writer");
            if (receipts.TryGetValue(change.Request.OperationId, out var old))
                return old.Request == change.Request ? new(ReservationStageStatus.Replay, "replay", old)
                    : new(ReservationStageStatus.Conflict, "payload-conflict");
            if (change.ExpectedAggregateVersion != localVersion) return new(ReservationStageStatus.Conflict, "aggregate-version");
            if (!change.IsValidFor(Snapshot(change.Request.Identity, change.Request.OperationId), Owner, WriterFence, Directions))
                return Rejected("preparation-integrity");
            var request = change.Request;
            var current = states.GetValueOrDefault(request.Identity.ReservationId);
            if (request.Kind == ReservationChangeKind.Admit)
            {
                if (current is not null) return Rejected("existing-reservation");
                if (states.Values.Any(s => s.Identity.Signal == request.Identity.Signal &&
                    s.Identity.ParentTradeId != request.Identity.ParentTradeId)) return Rejected("duplicate-signal");
                if (states.Values.Any(s => s.Identity.StageId == request.Identity.StageId)) return Rejected("duplicate-stage");
                if (states.Values.Any(s => s.Identity.ParentTradeId == request.Identity.ParentTradeId &&
                    (s.Identity.Signal != request.Identity.Signal || s.Identity.InstrumentId != request.Identity.InstrumentId ||
                     s.Identity.Direction != request.Identity.Direction))) return Rejected("parent-binding");
                // Conservative ONE-WAY same-instrument conflict boundary: never silently merge.
                if (states.Values.Any(s => s.Identity.InstrumentId == request.Identity.InstrumentId &&
                    s.Identity.ParentTradeId != request.Identity.ParentTradeId)) return Rejected("same-instrument-conflict");
            }
            else if (current is null || current.Version != request.ExpectedVersion || current.Head != request.ExpectedHead)
                return new(ReservationStageStatus.Conflict, "version-or-head");
            var nextAvailable = available + change.AvailableDelta;
            if (!nextAvailable.IsNonnegative) return Rejected("aggregate-capacity");
            var receipt = new ReservationStageReceipt(request, change.Next);
            lifecycle = OfflineTransactionLifecycle.Staging;
            try
            {
                states[request.Identity.ReservationId] = change.Next;
                afterStageMutation?.Invoke(OfflineStageMutation.State);
                receipts.Add(request.OperationId, receipt);
                afterStageMutation?.Invoke(OfflineStageMutation.Receipt);
                available = nextAvailable;
                localVersion++;
                afterStageMutation?.Invoke(OfflineStageMutation.Availability);
            }
            catch { lifecycle = OfflineTransactionLifecycle.Faulted; throw; }
            lifecycle = OfflineTransactionLifecycle.Active;
            return new(ReservationStageStatus.Prepared, "prepared-only", receipt);
        }
    }

    /// <summary>ONLY the test caller can publish a complete immutable replacement. This is
    /// simulated atomic publication, not PostgreSQL or authenticated financial commitment.</summary>
    internal bool Commit(params Action[] validateOtherParticipants)
    {
        BeforeCommitLock?.Invoke();
        lock (backing.Gate)
        {
            if (lifecycle == OfflineTransactionLifecycle.Faulted)
            { lifecycle = OfflineTransactionLifecycle.Aborted; return false; }
            EnsureActive();
            lifecycle = OfflineTransactionLifecycle.Validating;
            try
            {
                if (backing.Fence != WriterFence || backing.Version != startingVersion)
                { lifecycle = OfflineTransactionLifecycle.Aborted; return false; }
                // All validation and potentially throwing allocations precede shared replacement.
                foreach (var validate in validateOtherParticipants) validate();
                var publishedStates = new Dictionary<Guid, ReservationAccountState>(states);
                var publishedReceipts = new Dictionary<Guid, ReservationStageReceipt>(receipts);
                // A trusted callback must not publish another transaction. Recheck even if it does.
                if (backing.Fence != WriterFence || backing.Version != startingVersion)
                { lifecycle = OfflineTransactionLifecycle.Aborted; return false; }
                backing.States = publishedStates;
                backing.Receipts = publishedReceipts;
                backing.Available = available;
                backing.Version = localVersion;
                backing.FinancialMarker = financialMarker;
                lifecycle = OfflineTransactionLifecycle.Committed;
                return true;
            }
            catch { lifecycle = OfflineTransactionLifecycle.Aborted; throw; }
        }
    }

    internal void Rollback()
    {
        lock (backing.Gate)
        {
            if (lifecycle != OfflineTransactionLifecycle.Faulted) EnsureActive();
            lifecycle = OfflineTransactionLifecycle.RolledBack;
        }
    }
    private void SetWhileActive(Action assign)
    { lock (backing.Gate) { EnsureActive(); assign(); } }
    private void EnsureActive()
    {
        if (lifecycle != OfflineTransactionLifecycle.Active)
            throw new InvalidOperationException("Transaction is " + lifecycle + ".");
    }
    private static ReservationStageResult Rejected(string reason) => new(ReservationStageStatus.Rejected, reason);
}
