using System.Numerics;
using TradeCore.Application.FinancialArithmetic;
using TradeCore.Application.FinancialArithmetic.Capacity;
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
    internal Dictionary<Guid, EntryLifecycleState> Entries = [];
    internal Dictionary<Guid, EntryLifecycleReceipt> EntryReceipts = [];
    internal Dictionary<Guid, ProtectedDependencyFacts> Dependencies = [];
    internal bool FinancialMarker;
}

internal enum OfflineStageMutation { State, Receipt, Availability, EntryState, EntryReceipt }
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
    private readonly ICapacityProfileRegistry? profileRegistry;
    private readonly BigInteger startingVersion;
    private BigInteger localVersion;
    private ReservationAmounts available;
    private readonly Dictionary<Guid, ReservationAccountState> states;
    private readonly Dictionary<Guid, ReservationStageReceipt> receipts;
    private readonly Dictionary<Guid, EntryLifecycleState> entries;
    private readonly Dictionary<Guid, EntryLifecycleReceipt> entryReceipts;
    private readonly List<(EntryLifecyclePlan Plan, EntryLifecycleSnapshot Snapshot)> entryPlans = [];
    private readonly Dictionary<Guid, ProtectedDependencyFacts> dependencies;
    private readonly Dictionary<Guid, ProtectedDependencyFacts> startingDependencies;
    private readonly Dictionary<Guid, ProtectedDependencyWork> dependencyWork = [];
    private readonly Dictionary<Guid, int> dependencyIntegerBits = [];
    private readonly HashSet<Guid> changedDependencies = [];
    internal IReadOnlyDictionary<Guid, ProtectedDependencyWork> DependencyWork =>
        new System.Collections.ObjectModel.ReadOnlyDictionary<Guid, ProtectedDependencyWork>(dependencyWork);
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
    internal Action? BeforeEntryStageLock { get; init; }
    public ReservationOwner Owner => backing.Owner;
    public BigInteger WriterFence { get; }
    public AllowedDirections Directions { get; }

    internal OfflineReservationTransaction(OfflineReservationBacking backing, ICapacityProfileRegistry? profileRegistry = null)
    {
        this.backing = backing;
        this.profileRegistry = profileRegistry;
        lock (backing.Gate)
        {
            startingVersion = localVersion = backing.Version;
            WriterFence = backing.Fence;
            Directions = backing.Directions;
            available = backing.Available;
            states = new(backing.States);
            receipts = new(backing.Receipts);
            entries = new(backing.Entries);
            entryReceipts = new(backing.EntryReceipts);
            dependencies = new(backing.Dependencies);
            startingDependencies = new(backing.Dependencies);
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
            hasDependentExposure, releaseAuthority, new(backing.ParentRiskCeiling.Value - receipts.Values
                .Where(r => r.Request.Kind == ReservationChangeKind.Admit && r.Request.Identity.ParentTradeId == identity.ParentTradeId)
                .Aggregate(BigInteger.Zero, (sum, r) => sum + r.Next.Granted.Risk.Value)));
        return snapshot;
    }

    public ReservationStageResult Stage(PreparedReservationChange change)
    {
        ArgumentNullException.ThrowIfNull(change);
        BeforeStageLock?.Invoke();
        lock (backing.Gate)
        {
            EnsureActive();
            return StageCore(change);
        }
    }

    private ReservationStageResult StageCore(PreparedReservationChange change)
    {
            if (change.Request.Identity.Owner != Owner) return Rejected("ownership");
            if (entryReceipts.ContainsKey(change.Request.OperationId)) return Rejected("operation-namespace");
            if (WriterFence != backing.Fence || change.ExpectedFence != backing.Fence) return Rejected("stale-writer");
            if (receipts.TryGetValue(change.Request.OperationId, out var old))
                return old.Request == change.Request ? new(ReservationStageStatus.Replay, "replay", old)
                    : new(ReservationStageStatus.Conflict, "payload-conflict");
            if (entryReceipts.Values.Any(r => r.Request.ConsumeOperationId == change.Request.OperationId ||
                r.Request.ReleaseOperationId == change.Request.OperationId)) return Rejected("operation-namespace");
            if (change.ExpectedAggregateVersion != localVersion) return new(ReservationStageStatus.Conflict, "aggregate-version");
            if (!change.IsValidFor(Snapshot(change.Request.Identity, change.Request.OperationId), Owner, WriterFence, Directions))
                return Rejected("preparation-integrity");
            var request = change.Request;
            var current = states.GetValueOrDefault(request.Identity.ReservationId);
            if (request.Kind == ReservationChangeKind.Admit)
            {
                if (current is not null) return Rejected("existing-reservation");
                if (receipts.Values.Any(r => r.Request.Kind == ReservationChangeKind.Admit &&
                    r.Request.Identity.ReservationId == request.Identity.ReservationId)) return Rejected("historical-reservation");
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

    internal EntryLifecycleSnapshot ResolveEntry(EntryOrderFacts order, Guid operationId,
        EntryProfileHistoryEvidence? profileHistory = null, ProtectedDependencyRequest? dependency = null)
    {
        lock (backing.Gate) { EnsureActive(); return EntrySnapshot(order, operationId, profileHistory, dependency); }
    }

    private CapacityProfile? ResolveHistoricalProfile(EntryProfileHistoryEvidence? evidence) =>
        evidence is null || string.IsNullOrEmpty(evidence.CapacityProfileId) ? null :
            profileRegistry?.Find(evidence.CapacityProfileId, evidence.Epoch?.ProfileVersion ?? 0);

    private EntryLifecycleSnapshot EntrySnapshot(EntryOrderFacts order, Guid operationId,
        EntryProfileHistoryEvidence? profileHistory = null, ProtectedDependencyRequest? dependency = null)
    {
        if (order.Receipt.Identity.Owner != Owner) throw new InvalidOperationException("Entry owner mismatch.");
        var receipt = entryReceipts.GetValueOrDefault(operationId);
        return new(Owner, WriterFence, backing.Fence, localVersion, backing.AccountingDomain,
            states[order.Receipt.Identity.ReservationId], receipts[order.Receipt.OriginOperationId],
            entries.GetValueOrDefault(order.Receipt.Identity.ReservationId), receipt,
            receipt is null ? (dependency is null ? ResolveHistoricalProfile(profileHistory) :
                profileRegistry?.Find(dependency.CapacityProfileId, order.Epoch.ProfileVersion)) : null,
            dependencies.GetValueOrDefault(order.Receipt.Identity.ReservationId),
            dependency is null ? 0 : checked(receipts.Count + entryReceipts.Count + (receipt is null ? 1 : 0)));
    }

    // TEST ONLY: an already trusted synthetic host observation joins the existing caller write-set.
    // Commit requires a corresponding staged lifecycle receipt; this cannot publish independently.
    internal void ObserveDependencies(ProtectedDependencyFacts facts)
    {
        SetWhileActive(() =>
        {
            try
            {
            if (facts.Order.Receipt.Identity.Owner != Owner) throw new InvalidOperationException("Dependency owner mismatch.");
            var id = facts.Order.Receipt.Identity.ReservationId;
            if (dependencies.TryGetValue(id, out var old) && (facts.Version != old.Version + 1 || facts.Head == old.Head))
                throw new InvalidOperationException("Dependency observation lineage.");
            dependencies[id] = facts; changedDependencies.Add(id); localVersion++;
            }
            catch { lifecycle = OfflineTransactionLifecycle.Faulted; throw; }
        });
    }

    internal EntryLifecycleResult StageProfileSuccessor(EntryLifecycleCommand command)
    {
        ArgumentNullException.ThrowIfNull(command);
        lock (backing.Gate)
        {
            EnsureActive();
            if (command.Order?.Receipt?.Identity.Owner != Owner)
                return new(EntryLifecycleStatus.Rejected, "ownership");
            if (command.ProfileHistory is null && (!entryReceipts.TryGetValue(command.OperationId, out var existing) ||
                existing.Request.ProfileHistory is null))
                return new(EntryLifecycleStatus.Rejected, "missing-successor-evidence");
        }
        return StageEntry(command);
    }

    internal EntryLifecycleResult StageEntry(EntryLifecycleCommand command)
    {
        if (command.Dependency is not null && command.Order.Receipt.Identity.Owner != Owner)
        {
            lock (backing.Gate) { EnsureActive(); lifecycle = OfflineTransactionLifecycle.Faulted; }
            return new(EntryLifecycleStatus.Rejected, "ownership", Dependency: new(ProtectedDependencyOutcome.Reject, "ownership", new(Checks: 1)));
        }
        try
        {
            var result = EntryLifecyclePlan.Prepare(ResolveEntry(command.Order, command.OperationId, command.ProfileHistory, command.Dependency), command);
            if (result.Plan is { } plan) return StageEntry(plan);
            if (result.Dependency is not null && result.Status is EntryLifecycleStatus.Rejected or EntryLifecycleStatus.Conflict)
                lock (backing.Gate) { EnsureActive(); lifecycle = OfflineTransactionLifecycle.Faulted; }
            return result;
        }
        catch
        {
            if (command.Dependency is not null) lock (backing.Gate)
                if (lifecycle == OfflineTransactionLifecycle.Active) lifecycle = OfflineTransactionLifecycle.Faulted;
            throw;
        }
    }

    internal EntryLifecycleResult StageEntry(EntryLifecyclePlan plan)
    {
        try { return StageEntryCore(plan); }
        catch
        {
            if (plan.Request.Dependency is not null) lock (backing.Gate)
                if (lifecycle == OfflineTransactionLifecycle.Active) lifecycle = OfflineTransactionLifecycle.Faulted;
            throw;
        }
    }

    private EntryLifecycleResult StageEntryCore(EntryLifecyclePlan plan)
    {
        BeforeEntryStageLock?.Invoke();
        lock (backing.Gate)
        {
            EnsureActive();
            var request = plan.Request;
            EntryLifecycleResult Denied(string reason, EntryLifecycleStatus status = EntryLifecycleStatus.Conflict)
            { if (request.Dependency is not null) lifecycle = OfflineTransactionLifecycle.Faulted; return new(status, reason); }
            if (request.Dependency is not null && request.Order.Receipt.Identity.Owner != Owner) return Denied("ownership", EntryLifecycleStatus.Rejected);
            var snapshot = EntrySnapshot(request.Order, request.OperationId, request.ProfileHistory, request.Dependency);
            if (snapshot.CurrentFence != WriterFence) return Denied("stale-writer", EntryLifecycleStatus.Rejected);
            if (snapshot.Receipt is { } old)
            {
                if (request.Dependency is not null || old.Request.Dependency is not null)
                {
                    var replay = EntryLifecyclePlan.Prepare(snapshot, request);
                    if (replay.Status != EntryLifecycleStatus.Replay) lifecycle = OfflineTransactionLifecycle.Faulted;
                    return replay;
                }
                return old.Request == request ? new(EntryLifecycleStatus.Replay, "replay", Receipt: old)
                    : new(EntryLifecycleStatus.Conflict, "payload-conflict");
            }
            var seed = plan.Dependency?.Work ?? new ProtectedDependencyWork();
            if (request.Dependency is not null)
            {
                seed += new ProtectedDependencyWork(StagePasses: 1);
                if (seed.Units > ProtectedDependencyBounds.WorkUnits) return Denied("dependency-work", EntryLifecycleStatus.Rejected);
            }
            var valid = plan.IsValidFor(snapshot, out var stageWork, seed);
            if (request.Dependency is not null) dependencyWork[request.OperationId] = stageWork;
            if (!valid) return Denied("preparation-integrity");
            if (request.Dependency is not null ? DependencyNamespaceConflict(request) : new[] { request.OperationId, request.ConsumeOperationId, request.ReleaseOperationId }
                .Any(id => receipts.ContainsKey(id) || entryReceipts.ContainsKey(id) ||
                    entryReceipts.Values.Any(r => r.Request.ConsumeOperationId == id || r.Request.ReleaseOperationId == id)))
                return Denied("operation-namespace");
            lifecycle = OfflineTransactionLifecycle.Staging;
            var savedAuthority = releaseAuthority;
            try
            {
                // Private effect view bypasses only public lifecycle entry, never financial validation.
                if (request.Dependency is null) releaseAuthority = UnusedReleaseAuthority.ConfirmedEntryRemainder;
                foreach (var effect in plan.Effects)
                {
                    var result = new ReservationParticipant().Stage(new EntryEffectView(this), effect);
                    if (result.Status != ReservationStageStatus.Prepared) throw new InvalidOperationException(result.Reason);
                    lifecycle = OfflineTransactionLifecycle.Staging;
                }
                entries[request.Order.Receipt.Identity.ReservationId] = plan.Next;
                afterStageMutation?.Invoke(OfflineStageMutation.EntryState);
                var receipt = new EntryLifecycleReceipt(request, plan.Next, plan.Outcome);
                entryReceipts.Add(request.OperationId, receipt);
                afterStageMutation?.Invoke(OfflineStageMutation.EntryReceipt);
                entryPlans.Add((plan, snapshot));
                localVersion++; // Metadata-only changes also contend on the caller's account CAS.
                lifecycle = OfflineTransactionLifecycle.Active;
                return new(plan.Outcome, "provisional-only", Receipt: receipt, Dependency: plan.Dependency);
            }
            catch { lifecycle = OfflineTransactionLifecycle.Faulted; throw; }
            finally { releaseAuthority = savedAuthority; }
        }
    }

    private void ChargeDependency(Guid operation, ProtectedDependencyWork debit)
    {
        var spent = dependencyWork[operation];
        if (!spent.TryDebit(debit, out var next)) throw new InvalidOperationException("dependency-work");
        dependencyWork[operation] = next;
    }

    private bool DependencyNamespaceConflict(EntryLifecycleCommand request)
    {
        // Explicit bounded scans replace LINQ/dictionary hidden work for this new path only.
        var keys = new[] { request.OperationId, request.ConsumeOperationId, request.ReleaseOperationId };
        foreach (var receipt in receipts.Values)
        {
            ChargeDependency(request.OperationId, new(Records: 1, Checks: 1));
            foreach (var key in keys)
            {
                ChargeDependency(request.OperationId, new(Identifiers: 1, IdentifierBytes: 32, Checks: 1));
                if (key == receipt.Request.OperationId) return true;
            }
            ChargeDependency(request.OperationId, new(Checks: 1));
        }
        ChargeDependency(request.OperationId, new(Checks: 1));
        foreach (var receipt in entryReceipts.Values)
        {
            ChargeDependency(request.OperationId, new(Records: 1, Checks: 1));
            var old = new[] { receipt.Request.OperationId, receipt.Request.ConsumeOperationId, receipt.Request.ReleaseOperationId };
            foreach (var key in keys) foreach (var prior in old)
            {
                ChargeDependency(request.OperationId, new(Identifiers: 1, IdentifierBytes: 32, Checks: 1));
                if (key == prior) return true;
            }
            ChargeDependency(request.OperationId, new(Checks: 4));
        }
        ChargeDependency(request.OperationId, new(Checks: 1));
        return false;
    }

    private sealed class EntryEffectView(OfflineReservationTransaction tx) : ICallerOwnedReservationTransaction
    {
        public ReservationOwner Owner => tx.Owner;
        public BigInteger WriterFence => tx.WriterFence;
        public AllowedDirections Directions => tx.Directions;
        public ReservationTransactionSnapshot Resolve(ReservationIdentity identity, Guid operationId) => tx.Snapshot(identity, operationId);
        public ReservationStageResult Stage(PreparedReservationChange change) => tx.StageCore(change);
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
                foreach (var (plan, snapshot) in entryPlans)
                {
                    var dependency = plan.Request.Dependency;
                    var id = plan.Request.Order.Receipt.Identity.ReservationId;
                    var current = snapshot with { HistoricalProfile = dependency is null ? ResolveHistoricalProfile(plan.Request.ProfileHistory) :
                        profileRegistry?.Find(dependency.CapacityProfileId, plan.Request.Order.Epoch.ProfileVersion),
                        Reservation = dependency is null ? snapshot.Reservation : states[id],
                        Dependencies = dependencies.GetValueOrDefault(id),
                        DependencyReceiptCount = dependency is null ? 0 : checked(receipts.Count + entryReceipts.Count) };
                    var seed = dependency is null ? new ProtectedDependencyWork() : dependencyWork[plan.Request.OperationId] + new ProtectedDependencyWork(CommitPasses: 1);
                    if (seed.Units > ProtectedDependencyBounds.WorkUnits) throw new InvalidOperationException("dependency-work");
                    var valid = plan.IsValidFor(current, out var commitWork, seed);
                    if (dependency is not null)
                    {
                        var work = ProtectedDependencyEvaluator.CompareRoots(startingDependencies.GetValueOrDefault(id), backing.Dependencies.GetValueOrDefault(id), commitWork, out var sameRoot);
                        dependencyWork[plan.Request.OperationId] = work;
                        if (work.Units > ProtectedDependencyBounds.WorkUnits) throw new InvalidOperationException("dependency-work");
                        if (!sameRoot) throw new InvalidOperationException("Dependency authority changed or bounded comparison exhausted.");
                        dependencyIntegerBits[plan.Request.OperationId] = current.HistoricalProfile!.Limits.IntegerBits;
                    }
                    if (!valid)
                        throw new InvalidOperationException("Invalid entry preparation history.");
                }
                foreach (var id in changedDependencies)
                {
                    var witnessed = false;
                    foreach (var prepared in entryPlans)
                    {
                        if (prepared.Plan.Request.Dependency is null) continue;
                        ChargeDependency(prepared.Plan.Request.OperationId, new(Identifiers: 1, IdentifierBytes: 32, Checks: 2));
                        if (prepared.Plan.Request.Order.Receipt.Identity.ReservationId == id &&
                            ReferenceEquals(prepared.Plan.Request.Dependency.Facts, dependencies[id])) { witnessed = true; break; }
                    }
                    if (!witnessed)
                        throw new InvalidOperationException("Dependency observation lacks staged lifecycle receipt.");
                }
                foreach (var entry in entries.Values)
                {
                    var resource = states[entry.Order.Receipt.Identity.ReservationId];
                    EntryLifecyclePlan? guarded = null;
                    foreach (var prepared in entryPlans)
                    {
                        if (prepared.Plan.Request.Dependency is null) continue;
                        ChargeDependency(prepared.Plan.Request.OperationId, new(Identifiers: 1, IdentifierBytes: 32, Checks: 1));
                        if (prepared.Plan.Request.Order.Receipt.Identity.ReservationId == entry.Order.Receipt.Identity.ReservationId)
                        { guarded = prepared.Plan; break; }
                    }
                    if (guarded is not null)
                    {
                        var operation = guarded.Request.OperationId;
                        if (entryReceipts.Count > ProtectedDependencyBounds.Records) throw new InvalidOperationException("dependency-history-count");
                        var historyView = new List<EntryLifecycleReceipt>();
                        foreach (var receipt in entryReceipts.Values)
                        { ChargeDependency(operation, new(Records: 1, Checks: 1)); historyView.Add(receipt); }
                        var validation = ProtectedDependencyEvaluator.ValidateCallerHistory(historyView, entry, resource, dependencyWork[operation],dependencyIntegerBits[operation]);
                        dependencyWork[operation] = validation.Work;
                        if (validation.Outcome == ProtectedDependencyOutcome.Reject) throw new InvalidOperationException(validation.Reason);
                        continue;
                    }
                    if (resource.Consumed != entry.Consumed || resource.Released != entry.Released ||
                        resource.Identity != entry.Order.Receipt.Identity || resource.Epoch != entry.Order.Epoch)
                        throw new InvalidOperationException("Unreconciled caller effects after entry staging.");
                    var history = entryReceipts.Values.Where(r => r.Next.Order == entry.Order)
                        .OrderBy(r => r.Next.Version).ToArray();
                    EntryLifecycleState? previous = null;
                    foreach (var receipt in history)
                    {
                        var next = receipt.Next;
                        if (next.Version != (previous?.Version ?? 0) + 1 ||
                            receipt.Request.ExpectedHead != (previous?.Head ?? Guid.Empty) ||
                            receipt.Request.ExpectedVersion != (previous?.Version ?? 0) ||
                            next.Head != receipt.Request.OperationId ||
                            (previous is not null && (previous.UnusedObservations.Any(x => !next.UnusedObservations.Contains(x)) ||
                                previous.ValidatedUnusedHistory.Any(x => !next.ValidatedUnusedHistory.Contains(x)) ||
                                previous.UnusedSupersessions.Any(x => !next.UnusedSupersessions.Contains(x)) ||
                                (previous.PermanentHold && !next.PermanentHold))) ||
                            (next.Unused is not null && !next.ValidatedUnusedHistory.Contains(next.Unused)) ||
                            next.ValidatedUnusedHistory.GroupBy(x => x.CancellationEvidenceId).Any(g => g.Distinct().Count() != 1) ||
                            next.UnusedSupersessions.Any(s => !next.UnusedObservations.Contains(s.Observation) ||
                                !next.ValidatedUnusedHistory.Any(x => x.CancellationEvidenceId == s.ResolvingEvidenceId)) ||
                            (next.Released != ReservationAmounts.Zero && (next.Unused is null || !next.Released.Fits(next.Unused.ProvenUnused))))
                            throw new InvalidOperationException("Inconsistent canonical attribution history.");
                        previous = next;
                    }
                    if (previous != entry) throw new InvalidOperationException("Entry state differs from immutable receipt history.");
                }
                var publishedStates = new Dictionary<Guid, ReservationAccountState>(states);
                var publishedReceipts = new Dictionary<Guid, ReservationStageReceipt>(receipts);
                var publishedEntries = new Dictionary<Guid, EntryLifecycleState>(entries);
                var publishedEntryReceipts = new Dictionary<Guid, EntryLifecycleReceipt>(entryReceipts);
                var publishedDependencies = new Dictionary<Guid, ProtectedDependencyFacts>(dependencies);
                // A trusted callback must not publish another transaction. Recheck even if it does.
                if (backing.Fence != WriterFence || backing.Version != startingVersion)
                { lifecycle = OfflineTransactionLifecycle.Aborted; return false; }
                backing.States = publishedStates;
                backing.Receipts = publishedReceipts;
                backing.Entries = publishedEntries;
                backing.EntryReceipts = publishedEntryReceipts;
                backing.Dependencies = publishedDependencies;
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
