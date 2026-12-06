using System.Numerics;
using TradeCore.Application.FinancialArithmetic.Reservations;

namespace TradeCore.UnitTests;

public sealed class ProtectedDependencyPersistenceCodecTests
{
    private static ProtectedDependencyFacts Facts(bool wide = false)
    {
        var profile = CapacityTestData.Profile(2);
        var order = new EntryOrderFacts(EntryEligibilityTests.Receipt(),
            new(Guid.NewGuid(), Guid.NewGuid(), profile.Version, profile.Hash), Guid.NewGuid(), Guid.NewGuid(), new(10));
        var amount = wide ? BigInteger.One << 16000 : new BigInteger(7);
        return ProtectedDependencyFacts.Create(order, 1, Guid.NewGuid(), false,
            EntryEligibilityTests.Origin.AddMinutes(32).AddTicks(1), profile.Limits.IntegerBits,
            [new("a\0é", order.OrderId, order.OrderGeneration, Guid.Empty, "bucket",
                ProtectedDependencyState.Unknown, new(new(amount), new(3), 5, 11), 1,
                EntryEligibilityTests.Origin.AddMinutes(31), ProtectedDependencyPurpose.Protection)],
            [], [new("h", "", 1)], [0, 255, 1, 0]);
    }

    [Theory]
    [InlineData(false)]
    [InlineData(true)]
    public void OriginalBytesOpaqueContextTicksAndCaptureWorkSurvivePersistence(bool wide)
    {
        var original = Facts(wide); var bytes = ProtectedDependencyPersistenceCodec.Encode(original);
        var restored = ProtectedDependencyPersistenceCodec.Decode(bytes, original.Order);
        Assert.Equal(original, restored);
        Assert.Equal(original.CaptureWork, restored.CaptureWork);
        Assert.Equal(original.BoundaryUtc, restored.BoundaryUtc);
        Assert.Equal(original.Nodes[0].Retained, restored.Nodes[0].Retained);
        Assert.Equal(bytes, ProtectedDependencyPersistenceCodec.Encode(restored));
        bytes[0] ^= 1;
        Assert.NotEqual(bytes, ProtectedDependencyPersistenceCodec.Encode(original));
    }

    [Theory]
    [InlineData("generation")]
    [InlineData("owner")]
    [InlineData("epoch")]
    public void CompleteOriginalOrderBindingCannotBeSubstituted(string field)
    {
        var facts = Facts(); var order = facts.Order;
        var changed = field switch
        {
            "generation" => order with { OrderGeneration = Guid.NewGuid() },
            "epoch" => order with { Epoch = order.Epoch with { EpochId = Guid.NewGuid() } },
            _ => order with { Receipt = EntryEligibilityTests.Receipt() }
        };
        Assert.Throws<ArgumentException>(() => ProtectedDependencyPersistenceCodec.Decode(
            ProtectedDependencyPersistenceCodec.Encode(facts), changed));
    }

    [Theory]
    [InlineData(0)]
    [InlineData(7)]
    [InlineData(65537)]
    public void InvalidLengthRejectedBeforeParsing(int size) =>
        Assert.Throws<ArgumentException>(() => ProtectedDependencyPersistenceCodec.Decode(new byte[size], Facts().Order));

    [Fact]
    public void TrailingTruncatedAndChangedOriginalPrefixReject()
    {
        var facts = Facts(); var bytes = ProtectedDependencyPersistenceCodec.Encode(facts);
        Assert.Throws<ArgumentException>(() => ProtectedDependencyPersistenceCodec.Decode([.. bytes, 0], facts.Order));
        Assert.Throws<ArgumentException>(() => ProtectedDependencyPersistenceCodec.Decode(bytes.AsSpan(0, bytes.Length - 1), facts.Order));
        bytes[8] ^= 1;
        Assert.Throws<ArgumentException>(() => ProtectedDependencyPersistenceCodec.Decode(bytes, facts.Order));
    }
}
