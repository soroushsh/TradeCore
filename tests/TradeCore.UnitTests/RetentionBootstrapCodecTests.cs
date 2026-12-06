using System.Numerics;
using TradeCore.Application.FinancialArithmetic.Reservations;
using TradeCore.Infrastructure.Persistence.G02;

namespace TradeCore.UnitTests;

public sealed class RetentionBootstrapCodecTests
{
    internal static RetentionBootstrapCodec.Artifacts Fixture(bool wide = false)
    {
        var profile = CapacityTestData.Profile();
        var identity = EntryEligibilityTests.Identity(); var receipt = EntryEligibilityTests.Receipt(identity);
        var epoch = new ReservationEpoch(Guid.NewGuid(), Guid.NewGuid(), profile.Version, profile.Hash);
        var n = wide ? BigInteger.Pow(10, 80) : BigInteger.One;
        var granted = new ReservationAmounts(new(101*n), new(79*n), 53*n, 37*n);
        var admission = new ReservationStageReceipt(new(receipt.OriginOperationId, identity, epoch, 0, Guid.Empty,
            ReservationChangeKind.Admit, granted), new(identity, epoch, 1, receipt.OriginOperationId,
                granted, granted, ReservationAmounts.Zero, ReservationAmounts.Zero));
        var order = new EntryOrderFacts(receipt, epoch, Guid.NewGuid(), Guid.NewGuid(), new(10));
        var command = new EntryLifecycleCommand(Guid.NewGuid(), Guid.NewGuid(), Guid.NewGuid(), order, 0, Guid.Empty, receipt.ReceivedUtc);
        var snapshot = new EntryLifecycleSnapshot(identity.Owner, 1, 1, 0, new(epoch.ProfileId, epoch.ProfileVersion, epoch.ProfileHash),
            admission.Next, admission, null, null, profile);
        var plan = Assert.IsType<EntryLifecyclePlan>(EntryLifecyclePlan.Prepare(snapshot, command).Plan);
        var dependencies = ProtectedDependencyFacts.Create(order, 1, Guid.NewGuid(), true, receipt.ReceivedUtc.AddMinutes(1),
            profile.Limits.IntegerBits, [new("entry", order.OrderId, order.OrderGeneration, Guid.Empty, "entry-bucket",
                ProtectedDependencyState.Pending, granted, 1, receipt.ReceivedUtc, ProtectedDependencyPurpose.EntryOrder)], [],
            [new("original", "", 1)], []);
        return new(profile, admission, command, plan.Next, dependencies);
    }

    [Theory]
    [InlineData(false)]
    [InlineData(true)]
    public void OriginalAdmissionAndInitialPlanRoundTripWithAllFourExactPartitions(bool wide)
    {
        var f = Fixture(wide); var bytes = RetentionBootstrapCodec.Encode(f);
        var copy = RetentionBootstrapCodec.Decode(bytes);
        Assert.Equal(bytes, RetentionBootstrapCodec.Encode(copy));
        Assert.Equal(f.Admission, copy.Admission);
        Assert.Equal(f.InitialState, copy.InitialState);
        Assert.Equal(ProtectedDependencyPersistenceCodec.Encode(f.Dependencies), ProtectedDependencyPersistenceCodec.Encode(copy.Dependencies));
        Assert.Equal(bytes, RetentionBootstrapCodec.Encode(f));
    }

    [Theory]
    [InlineData("grant")]
    [InlineData("consumed")]
    [InlineData("state")]
    [InlineData("origin")]
    [InlineData("mixed")]
    [InlineData("partition")]
    [InlineData("profile")]
    [InlineData("chronology")]
    public void ContradictoryOrInventedBootstrapCannotSupplyAnOriginalPlan(string variant)
    {
        var f = Fixture();
        f = variant switch
        {
            "grant" => f with { Admission = f.Admission with { Next = f.Admission.Next with { Granted = ReservationAmounts.Zero } } },
            "consumed" => f with { Admission = f.Admission with { Next = f.Admission.Next with { Consumed = f.Admission.Next.Granted } } },
            "state" => f with { InitialState = f.InitialState with { PermanentHold = true } },
            "origin" => f with { Admission = f.Admission with { Request = f.Admission.Request with { OperationId = Guid.NewGuid() } } },
            "mixed" => f with { InitialCommand = f.InitialCommand with { Dependency = new(f.Profile.Id, f.Dependencies) } },
            "profile" => f with { Profile = CapacityTestData.Profile(2) },
            "chronology" => f with { InitialCommand = f.InitialCommand with { EvaluationUtc = f.InitialCommand.EvaluationUtc.AddMinutes(2) } },
            _ => f with { Dependencies = ProtectedDependencyFacts.Create(f.InitialCommand.Order, 1, f.Dependencies.Head, true,
                f.Dependencies.BoundaryUtc, f.Profile.Limits.IntegerBits,
                f.Dependencies.Nodes.Select(n => n with { Retained = ReservationAmounts.Zero }), [], [new("original", "", 1)], []) }
        };
        Assert.Throws<ArgumentException>(() => RetentionBootstrapCodec.Encode(f));
    }

    [Fact]
    public void TrailingTruncatedAndOversizedOriginalCarriersAreRejected()
    {
        var bytes = RetentionBootstrapCodec.Encode(Fixture());
        Assert.Throws<ArgumentException>(() => RetentionBootstrapCodec.Decode([.. bytes, 0]));
        Assert.Throws<ArgumentException>(() => RetentionBootstrapCodec.Decode(bytes[..^1]));
        Assert.Throws<ArgumentException>(() => RetentionBootstrapCodec.Decode(new byte[65_537]));
        var forged = bytes.ToArray(); Array.Fill(forged, (byte)255, 7, 4);
        Assert.Throws<ArgumentException>(() => RetentionBootstrapCodec.Decode(forged));
    }
}
