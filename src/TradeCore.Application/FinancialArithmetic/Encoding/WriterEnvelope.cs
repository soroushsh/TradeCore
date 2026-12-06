using System.Collections.Immutable;
using System.Numerics;
using TradeCore.Application.FinancialArithmetic.Reservations;

namespace TradeCore.Application.FinancialArithmetic.Envelopes;

public enum WriterEnvelopeAction { ReduceFill = 1, RetainProtection = 2 }
public enum WriterVersionKind { Account = 1, Parent = 2, Position = 3, Order = 4, Reservation = 5 }
public enum WriterFactKind { Instrument = 1, FeeSchedule = 2, SlippageSchedule = 3, RiskPolicy = 4, DependencyHistory = 5 }
public sealed record WriterOwnedScope(Guid UserId, Guid AccountId, Guid VenueAccountId);
public sealed record WriterOrigin(Guid SourceId, Guid? SignalId, Guid? FillId, Guid OrderGeneration, string? SourceRevision);
public sealed record WriterTarget(Guid ParentId, Guid? StageId, Guid? PositionId, uint Mode, Guid? LegId, Guid EpochId);
public sealed record WriterOriginalProfile(string Id, uint Version, ImmutableArray<byte> Hash);
public sealed record WriterExpectedVersion(WriterVersionKind Kind, BigInteger Version);
public sealed record WriterPinnedFact(WriterFactKind Kind, string Revision, Rational Value);
public sealed record WriterWorkFloors(ProtectedDependencyWork Capture, ProtectedDependencyWork PrivatePlan, ProtectedDependencyWork Cumulative);

/// <summary>Detached supplied facts only. Neither canonical bytes nor a digest authenticate
/// ownership, certify the inner payload, commit finance or grant execution/release authority.</summary>
public sealed record WriterEnvelope(WriterOwnedScope Scope, string Namespace, string IdempotencyKey,
    WriterEnvelopeAction Action, WriterOrigin Origin, WriterTarget Target, WriterOriginalProfile Profile,
    ImmutableArray<WriterExpectedVersion> ExpectedVersions, ImmutableArray<WriterPinnedFact> PinnedFacts,
    DateTimeOffset ObservedUtc, DateTimeOffset? DeadlineUtc, string InnerGrammar, string? WorkGrammar,
    WriterWorkFloors Work, ImmutableArray<byte> InnerPayload);

public sealed record EncodedWriterEnvelope(ImmutableArray<byte> Bytes, string Digest);
public sealed class WriterEnvelopeException(string code) : ArgumentException(code)
{
    public string Code { get; } = code;
}

/// <summary>Caller-owned cumulative codec work, independent of supplied PDR-W1 floors.
/// One shared instance may be used concurrently. Reservations are atomic and never refunded.</summary>
public sealed class WriterCodecBudget
{
    private readonly object gate = new();
    private readonly long maximum;
    private long consumed;
    public WriterCodecBudget(long maximumWork)
    {
        ArgumentOutOfRangeException.ThrowIfNegative(maximumWork);
        maximum = maximumWork;
    }
    public long Consumed { get { lock (gate) return consumed; } }
    internal void Reserve()
    {
        lock (gate)
        {
            if (maximum - consumed < WriterEnvelopeCodec.OperationWork)
                throw new WriterEnvelopeException("codec-work");
            consumed += WriterEnvelopeCodec.OperationWork;
        }
    }
}
