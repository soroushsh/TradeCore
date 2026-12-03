using TradeCore.Application.FinancialArithmetic.Reservations;

namespace TradeCore.UnitTests;

public sealed class EntryEligibilityTests
{
    internal static readonly DateTimeOffset Origin = new(2026, 11, 30, 0, 0, 0, TimeSpan.Zero);
    internal static ReservationIdentity Identity() => new(new(Guid.NewGuid(), Guid.NewGuid(), Guid.NewGuid()),
        Guid.NewGuid(), Guid.NewGuid(), Guid.NewGuid(), Guid.NewGuid(), new(Guid.NewGuid(), Guid.NewGuid()),
        ExposureDirection.Long, ReservationPositionMode.OneWay, null);
    internal static ValidatedEntryReceipt Receipt(ReservationIdentity? identity = null, EntryDeadlinePolicy? policy = null) =>
        ValidatedEntryReceipt.Create(identity ?? Identity(), Guid.NewGuid(), Guid.NewGuid(), Guid.NewGuid(), 1, Origin, policy ?? new());

    [Theory]
    [InlineData(30, -1, EntryEligibility.Eligible)] [InlineData(30, 0, EntryEligibility.Expired)]
    [InlineData(30, 1, EntryEligibility.Expired)] [InlineData(7, -1, EntryEligibility.Eligible)]
    [InlineData(7, 0, EntryEligibility.Expired)] [InlineData(7, 1, EntryEligibility.Expired)]
    public void T01_ExactTickBoundary(int minutes, int ticks, EntryEligibility expected)
    {
        var receipt = Receipt(policy: new(minutes));
        Assert.Equal(Origin.AddMinutes(minutes), receipt.DeadlineUtc);
        Assert.Equal(expected, EntryEligibilityEvaluator.Evaluate(receipt, receipt.DeadlineUtc.AddTicks(ticks)).Eligibility);
    }

    [Theory]
    [InlineData("duplicate")] [InlineData("approval")] [InlineData("edit")] [InlineData("activation")]
    [InlineData("copy")] [InlineData("retry")] [InlineData("play")]
    public void T02_ProcessingCannotReplaceOrigin(string reason)
    {
        Assert.NotEmpty(reason);
        var receipt = Receipt(); var state = EntryEligibilityEvaluator.Evaluate(receipt, Origin.AddMinutes(10));
        var copy = receipt with { };
        var next = EntryEligibilityEvaluator.Evaluate(copy, Origin.AddMinutes(31), state);
        Assert.Equal(Origin, next.Receipt.ReceivedUtc); Assert.Equal(Origin.AddMinutes(30), next.Receipt.DeadlineUtc);
        Assert.Equal(EntryEligibility.Expired, next.Eligibility);
        var replacement = ValidatedEntryReceipt.Create(receipt.Identity, receipt.OriginOperationId,
            receipt.ValidationEvidenceId, receipt.ConfigurationRevision, 1, Origin.AddMinutes(1), new());
        Assert.Throws<ArgumentException>(() => EntryEligibilityEvaluator.Evaluate(replacement, Origin.AddMinutes(32), next));
        Assert.Equal(Origin, state.Receipt.ReceivedUtc);
    }

    [Theory]
    [InlineData(10, 20, 10)] [InlineData(20, 10, 10)] [InlineData(40, 50, 30)] [InlineData(0, 20, 0)]
    public void T02_T17_EarliestMandatoryDeadline(int parent, int stage, int expected)
    {
        var receipt = Receipt(policy: new(30, Origin.AddMinutes(parent), Origin.AddMinutes(stage)));
        Assert.Equal(Origin.AddMinutes(expected), receipt.DeadlineUtc);
        var second = Receipt(receipt.Identity with { StageId = Guid.NewGuid(), ReservationId = Guid.NewGuid() },
            new(60, Origin.AddMinutes(parent), Origin.AddMinutes(90)));
        Assert.Equal(Origin.AddMinutes(parent), second.DeadlineUtc);
        Assert.NotEqual(receipt.Identity.StageId, second.Identity.StageId);
    }

    [Theory]
    [InlineData("zero")] [InlineData("negative")] [InlineData("overflow")] [InlineData("evidence")]
    [InlineData("config")] [InlineData("revision")] [InlineData("owner")] [InlineData("source")]
    [InlineData("parent")] [InlineData("stage")] [InlineData("offset")] [InlineData("pastDeadline")]
    public void T03_InvalidReceiptRejected(string field)
    {
        var id = Identity(); var evidence = Guid.NewGuid(); var config = Guid.NewGuid(); var revision = 1;
        var time = Origin; var policy = new EntryDeadlinePolicy();
        switch (field)
        {
            case "zero": policy = new(0); break; case "negative": policy = new(-1); break;
            case "overflow": time = DateTimeOffset.MaxValue; break;
            case "evidence": evidence = Guid.Empty; break; case "config": config = Guid.Empty; break;
            case "revision": revision = 0; break; case "owner": id = id with { Owner = id.Owner with { UserId = Guid.Empty } }; break;
            case "source": id = id with { Signal = id.Signal with { SourceId = Guid.Empty } }; break;
            case "parent": id = id with { ParentTradeId = Guid.Empty }; break;
            case "stage": id = id with { StageId = Guid.Empty }; break;
            case "offset": time = time.ToOffset(TimeSpan.FromHours(4)); break;
            case "pastDeadline": policy = new(30, Origin.AddTicks(-1)); break;
        }
        Assert.ThrowsAny<ArgumentException>(() => ValidatedEntryReceipt.Create(id, Guid.NewGuid(), evidence, config, revision, time, policy));
    }

    [Fact]
    public void T03_BackwardClockBlocksAndNeverUnlatchesExpiry()
    {
        var r = Receipt(); var first = EntryEligibilityEvaluator.Evaluate(r, Origin.AddMinutes(31));
        var backward = EntryEligibilityEvaluator.Evaluate(r, Origin.AddMinutes(5), first);
        Assert.True(backward.ExpirationLatched); Assert.Equal(EntryEligibility.HeldInvalidChronology, backward.Eligibility);
        Assert.Equal(first.LatestEvaluationUtc, backward.LatestEvaluationUtc);
        Assert.Equal(EntryEligibility.Expired, EntryEligibilityEvaluator.Evaluate(r, Origin.AddMinutes(32), backward).Eligibility);
        Assert.Equal(EntryEligibility.HeldInvalidChronology, EntryEligibilityEvaluator.Evaluate(r, Origin.AddTicks(-1)).Eligibility);
    }
}
