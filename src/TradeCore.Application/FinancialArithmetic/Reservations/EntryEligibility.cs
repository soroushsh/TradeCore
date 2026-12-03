namespace TradeCore.Application.FinancialArithmetic.Reservations;

public sealed record EntryDeadlinePolicy(int Minutes = 30, DateTimeOffset? ParentDeadline = null,
    DateTimeOffset? StageDeadline = null);

/// <summary>Trusted-host contract only: validation checks consistency, not authentication.
/// The host must retain this original receipt; later processing cannot manufacture a new anchor.</summary>
public sealed record ValidatedEntryReceipt
{
    public ReservationIdentity Identity { get; }
    public Guid OriginOperationId { get; }
    public Guid ValidationEvidenceId { get; }
    public Guid ConfigurationRevision { get; }
    public int SignalRevision { get; }
    public DateTimeOffset ReceivedUtc { get; }
    public DateTimeOffset DeadlineUtc { get; }
    public EntryDeadlinePolicy Policy { get; }

    private ValidatedEntryReceipt(ReservationIdentity identity, Guid operation, Guid evidence,
        Guid configuration, int revision, DateTimeOffset received, EntryDeadlinePolicy policy, DateTimeOffset deadline)
    {
        Identity = identity; OriginOperationId = operation; ValidationEvidenceId = evidence;
        ConfigurationRevision = configuration; SignalRevision = revision; ReceivedUtc = received;
        Policy = policy; DeadlineUtc = deadline;
    }

    public static ValidatedEntryReceipt Create(ReservationIdentity identity, Guid originOperationId,
        Guid validationEvidenceId, Guid configurationRevision, int signalRevision,
        DateTimeOffset receivedUtc, EntryDeadlinePolicy policy)
    {
        ArgumentNullException.ThrowIfNull(identity);
        ArgumentNullException.ThrowIfNull(policy);
        if (identity.Owner is not { } owner || owner.UserId == Guid.Empty || owner.AccountId == Guid.Empty ||
            owner.VenueAccountId == Guid.Empty || identity.ParentTradeId == Guid.Empty || identity.StageId == Guid.Empty ||
            identity.ReservationId == Guid.Empty || identity.InstrumentId == Guid.Empty || identity.Signal is not { } signal ||
            signal.SourceId == Guid.Empty || signal.SignalId == Guid.Empty || !Enum.IsDefined(identity.Direction) ||
            identity.PositionMode != ReservationPositionMode.OneWay || identity.LegId is not null ||
            originOperationId == Guid.Empty || validationEvidenceId == Guid.Empty || configurationRevision == Guid.Empty ||
            signalRevision <= 0 || policy.Minutes <= 0 || receivedUtc.Offset != TimeSpan.Zero ||
            policy.ParentDeadline is { Offset: var p } && p != TimeSpan.Zero ||
            policy.StageDeadline is { Offset: var s } && s != TimeSpan.Zero)
            throw new ArgumentException("Invalid trusted receipt facts.");
        var deadline = receivedUtc.AddTicks(checked((long)policy.Minutes * TimeSpan.TicksPerMinute));
        if (policy.ParentDeadline is { } parent && parent < deadline) deadline = parent;
        if (policy.StageDeadline is { } stage && stage < deadline) deadline = stage;
        if (deadline < receivedUtc) throw new ArgumentException("Deadline precedes receipt.");
        return new(identity, originOperationId, validationEvidenceId, configurationRevision,
            signalRevision, receivedUtc, policy, deadline);
    }
}

public enum EntryEligibility { Eligible, Expired, HeldInvalidChronology }
public sealed record EntryEligibilityState(ValidatedEntryReceipt Receipt, DateTimeOffset LatestEvaluationUtc,
    bool ExpirationLatched, EntryEligibility Eligibility);

public static class EntryEligibilityEvaluator
{
    public static EntryEligibilityState Evaluate(ValidatedEntryReceipt receipt, DateTimeOffset now,
        EntryEligibilityState? previous = null)
    {
        ArgumentNullException.ThrowIfNull(receipt);
        if (previous is not null && previous.Receipt != receipt)
            throw new ArgumentException("Original receipt cannot be replaced or extended.");
        var invalid = now.Offset != TimeSpan.Zero || now < receipt.ReceivedUtc ||
            previous is not null && now < previous.LatestEvaluationUtc;
        var expired = previous?.ExpirationLatched == true || now >= receipt.DeadlineUtc;
        var latest = previous is not null && previous.LatestEvaluationUtc > now ? previous.LatestEvaluationUtc : now;
        return new(receipt, latest, expired, invalid ? EntryEligibility.HeldInvalidChronology :
            expired ? EntryEligibility.Expired : EntryEligibility.Eligible);
    }
}
