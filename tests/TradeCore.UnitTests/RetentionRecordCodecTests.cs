using System.Text;
using TradeCore.Application.FinancialArithmetic.Reservations;
using TradeCore.Infrastructure.Persistence.G02;

namespace TradeCore.UnitTests;

public sealed class RetentionRecordCodecTests
{
    private static EntryLifecycleState State()
    {
        var profile = CapacityTestData.Profile(2); var receipt = EntryEligibilityTests.Receipt();
        var order = new EntryOrderFacts(receipt, new(Guid.NewGuid(), Guid.NewGuid(), profile.Version, profile.Hash), Guid.NewGuid(), Guid.NewGuid(), new(10));
        var observation = new EntryUnusedAttribution(order, Guid.NewGuid(), Guid.NewGuid(), ReservationAmounts.Zero, ReservationAmounts.Zero);
        return new(order, 1, Guid.NewGuid(), EntryEligibilityEvaluator.Evaluate(receipt, receipt.DeadlineUtc),
            new([]), new([]), new([]), null, EntryCancellationKind.Unknown, true, true, ReservationAmounts.Zero, ReservationAmounts.Zero)
        {
            UnusedObservations = new([observation]),
            ValidatedUnusedHistory = new([observation]),
            UnusedSupersessions = new([new(observation, Guid.NewGuid())])
        };
    }

    [Fact]
    public void CompleteLifecycleAndAdditionalObservationHistoriesRoundTripExactly()
    {
        var state = State(); var bytes = RetentionRecordCodec.EncodeState(state); var restored = RetentionRecordCodec.DecodeState(bytes);
        Assert.Equal(state, restored); Assert.Equal(bytes, RetentionRecordCodec.EncodeState(restored));
        Assert.Equal(state.UnusedObservations, restored.UnusedObservations);
        Assert.Equal(state.ValidatedUnusedHistory, restored.ValidatedUnusedHistory);
        Assert.Equal(state.UnusedSupersessions, restored.UnusedSupersessions);
        Assert.True(restored.PermanentHold); Assert.True(restored.ReconciliationRequired);
    }

    [Theory]
    [InlineData(false)]
    [InlineData(true)]
    public void CompleteOriginalCommandCarriesIdsNullsDependencyAndOpaqueContext(bool withFacts)
    {
        var state = State(); var profile = CapacityTestData.Profile(2);
        var facts = ProtectedDependencyFacts.Create(state.Order, 1, Guid.NewGuid(), false, state.Order.Receipt.DeadlineUtc,
            profile.Limits.IntegerBits, [], [], [new("h", "", 1)], [0, 255, 0, 1]);
        var command = new EntryLifecycleCommand(Guid.NewGuid(), Guid.NewGuid(), Guid.NewGuid(), state.Order,
            state.Version, state.Head, state.Order.Receipt.DeadlineUtc.AddTicks(1),
            Dependency: new(profile.Id, withFacts ? facts : null));
        var bytes = RetentionRecordCodec.EncodeCommand(command); var restored = RetentionRecordCodec.DecodeCommand(bytes);
        Assert.Equal(command, restored); Assert.Equal(bytes, RetentionRecordCodec.EncodeCommand(restored));
        var otherId = Guid.NewGuid(); var changed = bytes.ToArray(); otherId.ToByteArray().CopyTo(changed, 7 + 16);
        var changedCommand = RetentionRecordCodec.DecodeCommand(changed);
        Assert.Equal(command with { ConsumeOperationId = otherId }, changedCommand);
        Assert.NotEqual(bytes, RetentionRecordCodec.EncodeCommand(changedCommand));
        if (withFacts) Assert.Equal(ProtectedDependencyPersistenceCodec.Encode(facts), ProtectedDependencyPersistenceCodec.Encode(restored.Dependency!.Facts!));
    }

    [Fact]
    public void OriginalProfileAndAdmissionRoundTripWithoutHashOrStateReconstruction()
    {
        var profile = CapacityTestData.Profile(2);
        var restored = RetentionRecordCodec.DecodeProfile(RetentionRecordCodec.EncodeProfile(profile));
        Assert.Equal(profile.Hash, restored.Hash); Assert.Equal(profile.Limits, restored.Limits);
        Assert.Equal(profile.Assumptions, restored.Assumptions);
        var state = State(); var resource = new ReservationAccountState(state.Order.Receipt.Identity, state.Order.Epoch,
            1, state.Head, ReservationAmounts.Zero, ReservationAmounts.Zero, ReservationAmounts.Zero, ReservationAmounts.Zero);
        var receipt = new ReservationStageReceipt(new(state.Order.Receipt.OriginOperationId, resource.Identity, resource.Epoch,
            0, Guid.Empty, ReservationChangeKind.Admit, ReservationAmounts.Zero), resource);
        Assert.Equal(receipt, RetentionRecordCodec.DecodeAdmission(RetentionRecordCodec.EncodeAdmission(receipt)));
    }

    [Fact]
    public void TrailingTruncatedWrongGrammarAndOversizeCarriersReject()
    {
        var bytes = RetentionRecordCodec.EncodeState(State());
        Assert.Throws<ArgumentException>(() => RetentionRecordCodec.DecodeState([.. bytes, 0]));
        Assert.Throws<ArgumentException>(() => RetentionRecordCodec.DecodeState(bytes[..^1]));
        var changed = bytes.ToArray(); changed[0] ^= 1;
        Assert.Throws<ArgumentException>(() => RetentionRecordCodec.DecodeState(changed));
        Assert.Throws<ArgumentException>(() => RetentionRecordCodec.DecodeState(new byte[RetentionRecordCodec.MaximumStateBytes + 1]));
    }
}
