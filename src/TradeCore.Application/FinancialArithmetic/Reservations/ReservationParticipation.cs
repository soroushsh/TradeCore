using System.Numerics;

namespace TradeCore.Application.FinancialArithmetic.Reservations;

public enum ExposureDirection { Long = 1, Short = 2 }
public enum AllowedDirections { LongOnly = 1, ShortOnly = 2, Both = 3 }
public enum ReservationPositionMode { OneWay = 1, Hedge = 2 }
public enum ReservationChangeKind { Admit = 1, Consume = 2, ReleaseUnused = 3, Grow = 4, ReplaceEpoch = 5 }
public enum UnusedReleaseAuthority { None = 0, ConfirmedEntryRemainder = 1, ConfirmedFlat = 2 }
public enum ReservationStageStatus { Prepared, Replay, Conflict, Rejected }
public enum AggregateAdmissionScope { User, Account, Venue, Instrument, Channel, Strategy, Direction }

public sealed record ReservationOwner(Guid UserId, Guid AccountId, Guid VenueAccountId);
public sealed record SignalOrigin(Guid SourceId, Guid SignalId);
public sealed record ReservationIdentity(ReservationOwner Owner, Guid ParentTradeId, Guid StageId,
    Guid ReservationId, Guid InstrumentId, SignalOrigin Signal, ExposureDirection Direction,
    ReservationPositionMode PositionMode, Guid? LegId);
public sealed record ReservationEpoch(Guid EpochId, Guid ProfileId, int ProfileVersion, string ProfileHash);

/// <summary>Conservative resource-domain identity: ALL four dimensions of one immutable
/// profile revision. Equal IDs alone do not imply equal units. Different revisions/hashes
/// cannot share balances; future cross-profile compatibility needs an explicit reviewed proof.
/// The trusted host must establish profile provenance and its currency/resource definitions.</summary>
public sealed record ReservationAccountingDomain(Guid ProfileId, int ProfileVersion, string ProfileHash)
{
    public bool IsCompatible(ReservationEpoch epoch) => ProfileId != Guid.Empty && ProfileVersion > 0 &&
        ProfileHash is { Length: 64 } hash && hash.All(c => c is >= '0' and <= '9' or >= 'A' and <= 'F') &&
        ProfileId == epoch.ProfileId && ProfileVersion == epoch.ProfileVersion && ProfileHash == epoch.ProfileHash;
}

/// <summary>Distinct, nonconvertible accounting dimensions. Margin/risk use existing scale-112
/// book units; logical/protected amounts are opaque units of the pinned contract profile.
/// Not a capacity certificate, collateral model or physical-resource guarantee.</summary>
public sealed record ReservationAmounts(MoneyUnits Margin, MoneyUnits Risk, BigInteger Logical, BigInteger ProtectedClose)
{
    public static ReservationAmounts Zero { get; } = new(new(0), new(0), 0, 0);
    public bool IsNonnegative => Margin.Value.Sign >= 0 && Risk.Value.Sign >= 0 && Logical.Sign >= 0 && ProtectedClose.Sign >= 0;
    public bool Fits(ReservationAmounts ceiling) => Margin.Value <= ceiling.Margin.Value &&
        Risk.Value <= ceiling.Risk.Value && Logical <= ceiling.Logical && ProtectedClose <= ceiling.ProtectedClose;
    public static ReservationAmounts operator +(ReservationAmounts a, ReservationAmounts b) =>
        new(a.Margin + b.Margin, a.Risk + b.Risk, a.Logical + b.Logical, a.ProtectedClose + b.ProtectedClose);
    public static ReservationAmounts operator -(ReservationAmounts a, ReservationAmounts b) =>
        new(a.Margin - b.Margin, a.Risk - b.Risk, a.Logical - b.Logical, a.ProtectedClose - b.ProtectedClose);
}

/// <summary>Host-created immutable facts, not an HTTP request or authenticated financial authority.
/// Complete record equality is this offline slice's payload identity, not a persistent hash grammar.</summary>
public sealed record ReservationChange(Guid OperationId, ReservationIdentity Identity, ReservationEpoch Epoch,
    BigInteger ExpectedVersion, Guid ExpectedHead, ReservationChangeKind Kind, ReservationAmounts Amounts);
public sealed record ReservationAccountState(ReservationIdentity Identity, ReservationEpoch Epoch,
    BigInteger Version, Guid Head, ReservationAmounts Granted, ReservationAmounts Remaining,
    ReservationAmounts Consumed, ReservationAmounts Released);
public sealed record ReservationStageReceipt(ReservationChange Request, ReservationAccountState Next);

/// <summary>One coherent trusted snapshot. ReleaseAuthority/exposure and aggregate availability
/// must come from locked financial facts. ParentRiskRemaining retains prior allocations even
/// after unused release: reallocation/recycling requires a separate approved proof not supported
/// by this slice. Caller IDs/flags alone cannot establish these facts.</summary>
public sealed record ReservationTransactionSnapshot(ReservationAccountState? State, ReservationStageReceipt? Receipt,
    ReservationAmounts Available, ReservationAccountingDomain AccountingDomain, BigInteger AggregateVersion, BigInteger CurrentFence,
    bool HasDependentExposure, UnusedReleaseAuthority ReleaseAuthority, MoneyUnits ParentRiskRemaining);

/// <summary>Immutable validated preparation. Raw construction is private to this class;
/// its assembly-visible factory derives every component through the preparation rules.
/// No public constructor, record cloning or setters can substitute a request/state/resource delta.
/// Stage implementations MUST call IsValidFor against their current coherent snapshot after
/// receipt-first replay and before provisional mutation. This grants no commit authority.</summary>
public sealed class PreparedReservationChange
{
    public ReservationChange Request { get; }
    public ReservationAccountState? Previous { get; }
    public ReservationAccountState Next { get; }
    public ReservationAmounts AvailableDelta { get; }
    public ReservationAccountingDomain AccountingDomain { get; }
    public BigInteger ExpectedAggregateVersion { get; }
    public BigInteger ExpectedFence { get; }

    private PreparedReservationChange(ReservationChange request, ReservationTransactionSnapshot snapshot,
        ReservationAccountState next, ReservationAmounts availableDelta)
    {
        Request = request; Previous = snapshot.State; Next = next; AvailableDelta = availableDelta;
        AccountingDomain = snapshot.AccountingDomain;
        ExpectedAggregateVersion = snapshot.AggregateVersion; ExpectedFence = snapshot.CurrentFence;
    }

    public bool IsValidFor(ReservationTransactionSnapshot snapshot, ReservationOwner owner,
        BigInteger writerFence, AllowedDirections directions)
    {
        ArgumentNullException.ThrowIfNull(snapshot);
        Prepare(owner, writerFence, directions, snapshot, Request, out var expected);
        return expected is not null && Previous == expected.Previous && Next == expected.Next &&
            AvailableDelta == expected.AvailableDelta && AccountingDomain == expected.AccountingDomain &&
            ExpectedAggregateVersion == expected.ExpectedAggregateVersion && ExpectedFence == expected.ExpectedFence;
    }

    internal static ReservationStageResult Prepare(ReservationOwner owner, BigInteger writerFence,
        AllowedDirections directions, ReservationTransactionSnapshot snapshot, ReservationChange change,
        out PreparedReservationChange? prepared)
    {
        prepared = null;
        if (!Valid(change)) return Reject("invalid-contract");
        if (owner != change.Identity.Owner) return Reject("ownership");
        if (snapshot.CurrentFence != writerFence) return Reject("stale-writer");
        // Receipt precedes present version, epoch, direction and current-state validation.
        if (snapshot.Receipt is { } receipt)
            return receipt.Request == change
                ? new(ReservationStageStatus.Replay, "replay", receipt)
                : new(ReservationStageStatus.Conflict, "payload-conflict");
        if (snapshot.Available is null || !snapshot.Available.IsNonnegative || snapshot.AggregateVersion.Sign < 0)
            return Reject("invalid-snapshot");
        if (change.Identity.PositionMode != ReservationPositionMode.OneWay || change.Identity.LegId is not null)
            return Reject("unsupported-position-mode");
        if (change.Kind is ReservationChangeKind.Grow or ReservationChangeKind.ReplaceEpoch)
            return Reject("unsupported-certified-successor");
        ReservationAccountState next;
        var availableDelta = ReservationAmounts.Zero;
        if (change.Kind == ReservationChangeKind.Admit)
        {
            if (snapshot.AccountingDomain is null || !snapshot.AccountingDomain.IsCompatible(change.Epoch))
                return Reject("accounting-domain");
            if (snapshot.State is not null || !change.ExpectedVersion.IsZero || change.ExpectedHead != Guid.Empty)
                return Reject("admission-state");
            if (!Enum.IsDefined(directions) ||
                directions == AllowedDirections.LongOnly && change.Identity.Direction != ExposureDirection.Long ||
                directions == AllowedDirections.ShortOnly && change.Identity.Direction != ExposureDirection.Short)
                return Reject("direction");
            if (!change.Amounts.Fits(snapshot.Available)) return Reject("aggregate-capacity");
            if (change.Amounts.Risk.Value > snapshot.ParentRiskRemaining.Value) return Reject("parent-risk");
            next = new(change.Identity, change.Epoch, 1, change.OperationId, change.Amounts,
                change.Amounts, ReservationAmounts.Zero, ReservationAmounts.Zero);
            availableDelta = ReservationAmounts.Zero - change.Amounts;
        }
        else
        {
            var state = snapshot.State;
            if (state is null || !Valid(state) || state.Identity != change.Identity) return Reject("state-identity");
            if (state.Version != change.ExpectedVersion || state.Head != change.ExpectedHead)
                return new(ReservationStageStatus.Conflict, "version-or-head");
            if (state.Epoch != change.Epoch) return Reject("pinned-epoch");
            if (snapshot.AccountingDomain is null || !snapshot.AccountingDomain.IsCompatible(state.Epoch))
                return Reject("accounting-domain");
            if (!change.Amounts.Fits(state.Remaining)) return Reject("remaining-obligations");
            if (change.Kind == ReservationChangeKind.ReleaseUnused)
            {
                if (snapshot.ReleaseAuthority is not (UnusedReleaseAuthority.ConfirmedEntryRemainder or UnusedReleaseAuthority.ConfirmedFlat))
                    return Reject("unconfirmed-release");
                if (change.Amounts.ProtectedClose.Sign > 0 &&
                    (snapshot.HasDependentExposure || snapshot.ReleaseAuthority != UnusedReleaseAuthority.ConfirmedFlat))
                    return Reject("dependent-close-obligation");
                availableDelta = change.Amounts;
            }
            next = state with { Version = state.Version + 1, Head = change.OperationId,
                Remaining = state.Remaining - change.Amounts,
                Consumed = change.Kind == ReservationChangeKind.Consume ? state.Consumed + change.Amounts : state.Consumed,
                Released = change.Kind == ReservationChangeKind.ReleaseUnused ? state.Released + change.Amounts : state.Released };
        }
        prepared = new(change, snapshot, next, availableDelta);
        return new(ReservationStageStatus.Prepared, "validated-preparation");
    }

    internal static bool IsValidRequest(ReservationChange change) => Valid(change);
    private static ReservationStageResult Reject(string reason) => new(ReservationStageStatus.Rejected, reason);
    private static bool Valid(ReservationChange c) => c.OperationId != Guid.Empty && Valid(c.Identity) && Valid(c.Epoch) &&
        c.ExpectedVersion.Sign >= 0 && Enum.IsDefined(c.Kind) && c.Amounts is not null &&
        c.Amounts.IsNonnegative && c.Amounts != ReservationAmounts.Zero;
    private static bool Valid(ReservationIdentity? i) => i is not null && i.Owner is { } o &&
        o.UserId != Guid.Empty && o.AccountId != Guid.Empty && o.VenueAccountId != Guid.Empty &&
        i.ParentTradeId != Guid.Empty && i.StageId != Guid.Empty && i.ReservationId != Guid.Empty &&
        i.InstrumentId != Guid.Empty && i.Signal is { } s && s.SourceId != Guid.Empty && s.SignalId != Guid.Empty &&
        Enum.IsDefined(i.Direction) && Enum.IsDefined(i.PositionMode);
    private static bool Valid(ReservationEpoch? e) => e is not null && e.EpochId != Guid.Empty &&
        e.ProfileId != Guid.Empty && e.ProfileVersion > 0 && e.ProfileHash is { Length: 64 } hash &&
        hash.All(c => c is >= '0' and <= '9' or >= 'A' and <= 'F');
    private static bool Valid(ReservationAccountState s) => Valid(s.Identity) && Valid(s.Epoch) &&
        s.Version.Sign > 0 && s.Head != Guid.Empty && s.Granted is not null && s.Remaining is not null &&
        s.Consumed is not null && s.Released is not null && s.Granted.IsNonnegative && s.Remaining.IsNonnegative &&
        s.Consumed.IsNonnegative && s.Released.IsNonnegative && s.Remaining + s.Consumed + s.Released == s.Granted;

}
public sealed record ReservationStageResult(ReservationStageStatus Status, string Reason, ReservationStageReceipt? Receipt = null);

/// <summary>Extension boundary only. Every applicable aggregate includes filled, pending and
/// UNKNOWN obligations. No default ceiling, direction, period or financial formula is supplied.</summary>
public sealed record AggregateAdmissionRequirement(AggregateAdmissionScope Scope, Guid AuthorityId,
    Guid PolicyRevision, ReservationAmounts ExistingObligations, ReservationAmounts ProposedObligations,
    ReservationAmounts Ceiling);

/// <summary>Trusted caller-owned transaction view: NO commit/begin/save authority. Implementations
/// must scope all reads to Owner, atomically Resolve receipt/state, and Stage with receipt-first
/// duplicate checks then account/reservation CAS, fencing and PreparedReservationChange.IsValidFor.
/// Availability is bound to an immutable AccountingDomain, including across empty balances.
/// Any staging exception after mutation MUST abort the whole caller transaction.
/// Stage remains provisional until
/// the financial caller commits ALL participants. No production implementation is provided.</summary>
public interface ICallerOwnedReservationTransaction
{
    ReservationOwner Owner { get; }
    BigInteger WriterFence { get; }
    AllowedDirections Directions { get; }
    ReservationTransactionSnapshot Resolve(ReservationIdentity identity, Guid operationId);
    ReservationStageResult Stage(PreparedReservationChange change);
}

public interface IReservationParticipant
{
    ReservationStageResult Stage(ICallerOwnedReservationTransaction transaction, ReservationChange change);
}

/// <summary>Pure preparation only. No registration, persistence, financial pricing or certified
/// arithmetic/provider changes. Host must bound inputs/work using its approved pinned profile.
/// A Prepared receipt must NEVER be acknowledged as committed financial success.</summary>
public sealed class ReservationParticipant : IReservationParticipant
{
    public ReservationStageResult Stage(ICallerOwnedReservationTransaction transaction, ReservationChange change)
    {
        ArgumentNullException.ThrowIfNull(transaction);
        ArgumentNullException.ThrowIfNull(change);
        if (!PreparedReservationChange.IsValidRequest(change)) return new(ReservationStageStatus.Rejected, "invalid-contract");
        if (transaction.Owner != change.Identity.Owner) return new(ReservationStageStatus.Rejected, "ownership");
        var snapshot = transaction.Resolve(change.Identity, change.OperationId);
        var result = PreparedReservationChange.Prepare(transaction.Owner, transaction.WriterFence, transaction.Directions, snapshot, change, out var prepared);
        return prepared is null ? result : transaction.Stage(prepared);
    }
}
