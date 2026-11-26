using System.Numerics;
using TradeCore.Application.FinancialArithmetic;
using TradeCore.Application.FinancialArithmetic.Capacity;

namespace TradeCore.UnitTests;

internal static class CapacityTestData
{
    internal static readonly BigInteger V = BigInteger.Pow(10, 28);
    // Deliberately generous SYNTHETIC model budgets. Never registered in application DI/config.
    internal static CapacityLimits Limits => new(16384, 8192, 8192, 16384, 10_000_000,
        20_000_000, 1_000_000_000_000, 10_000_000, 10_000_000, long.MaxValue,
        1_000_000, BigInteger.One << 240, BigInteger.One << 200, 1_000_000, 2, 2, 128, 2_000_000);
    internal static CapacityProfile Profile(int version = 1, CapacityLimits? limits = null, int k = 256)
        => new("offline-fixture", version, k, "synthetic-tests-v1",
            "Single linear USDT epoch; synthetic budgets for proof tests only; no production calibration.", limits ?? Limits);
    internal static AdmissionEnvelope Envelope(AllocationSide side = AllocationSide.Long, int quantity = 12)
        => new("test-epoch", new(side, new(quantity), new Rational(17), default), 1, 1,
            V, 1, V / 1000, 10, 100, 1000, 0, 0, 0, 0, 0, (BigInteger.One << 256) - 1);
    internal static CloseReservation Admit(CapacityProfile? profile = null, AdmissionEnvelope? envelope = null)
    {
        profile ??= Profile(); envelope ??= Envelope();
        var result = new CapacityAdmissionEvaluator().Evaluate(profile, envelope);
        Assert.True(result.Accepted, result.Result);
        return CloseReservation.RestoreInitial(result.Certificate!, envelope, new CapacityProfileRegistry([profile]));
    }
}
