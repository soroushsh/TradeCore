using System.Numerics;
using TradeCore.Application.FinancialArithmetic;
using TradeCore.Application.FinancialArithmetic.Capacity;

namespace TradeCore.UnitTests;

public class CloseReservationTests
{
    [Theory]
    [InlineData(AllocationSide.Long)]
    [InlineData(AllocationSide.Short)]
    public void EveryPartialAndFullCloseConservesCashResidualFeesAndMargin(AllocationSide side)
    {
        var state = CapacityTestData.Admit(envelope: CapacityTestData.Envelope(side));
        var original = state;
        BigInteger posted = 0, fees = 0, released = 0; Rational claims = default;
        var reversals = 0; var finalMarker = false;
        for (var i = 0; i < 12; i++)
        {
            var before = state; var result = state.Reduce(new(1), new(i % 3 + 1), 1);
            posted += result.PostedGrossChange.Value; claims += result.ResidualChange;
            fees += result.Fee.Value; released += result.ReleasedMargin.Value;
            if (result.ResidualChange.Numerator.Sign < 0) reversals++;
            Assert.Equal(result.Allocation.Gross, new Rational(posted) + claims);
            finalMarker = result.Trace.Any(t => t.Operation == "final-close");
            Assert.True(result.Next.RemainingSteps < before.RemainingSteps);
            Assert.True(result.Next.RemainingProtectedWork + result.Usage.WorkUnits <= before.RemainingProtectedWork);
            Assert.True(result.Usage.Operations <= state.Certificate.CloseRequirements.Operations);
            Assert.True(result.Next.Wallet.Value <= state.Certificate.Economic.Wallet);
            Assert.True(result.Next.Deficit.Value <= state.Certificate.Economic.Deficit);
            state = result.Next;
        }
        Assert.True(state.IsFlat); Assert.Equal(BigInteger.Zero, state.RemainingProtectedWork);
        Assert.Equal(BigInteger.Zero, state.RemainingSteps); Assert.Equal(default, claims);
        Assert.Equal(original.Certificate.Envelope.MarginUnits, released); Assert.Equal(state.Fees.Value, fees);
        var e = original.Certificate.Envelope;
        Assert.Equal(new Rational((state.ExitNotional.Value - e.Anchor.Cost.Numerator) * (int)side), new Rational(posted));
        Assert.Equal(e.WalletUnits + posted - fees, state.Wallet.Value - state.Deficit.Value);
        Assert.True(reversals > 0);
        Assert.False(original.IsFlat); Assert.Equal(0, original.OperationsUsed);
        Assert.True(finalMarker);
    }

    [Fact]
    public void ReservationsPinOldProfileAndSurviveRejectedGrowthAndNewerLimits()
    {
        var original = CapacityTestData.Admit();
        var restrictive = CapacityTestData.Profile(2, CapacityTestData.Limits with { AllocationSteps = 1 });
        var result = original.TryRebase(restrictive, new(1), new(3), new(10), 1);
        Assert.False(result.Accepted);
        var registry = new CapacityProfileRegistry([original.Profile, restrictive]);
        Assert.True(new CapacityCertificateVerifier(registry).Verify(original.Certificate, original.Certificate.Envelope).Valid);
        Assert.Equal(original.Profile.Hash, original.Reduce(new(12), new(1), 1).Next.Profile.Hash);
        Assert.False(new CapacityAdmissionEvaluator().Evaluate(restrictive, CapacityTestData.Envelope()).Accepted);
        Assert.True(original.Reduce(new(12), new(1), 1).Next.IsFlat);
        Assert.Equal(12, original.RemainingSteps); // failed prospective work consumed nothing
    }

    [Theory]
    [InlineData(AllocationSide.Long)]
    [InlineData(AllocationSide.Short)]
    public void SeededHistoriesRebaseWithoutResettingPnlAndAlwaysRetainFinalClose(AllocationSide side)
    {
        var random = new Random(12000 + (int)side);
        for (var run = 0; run < 80; run++)
        {
            var p = CapacityTestData.Profile();
            var e = CapacityTestData.Envelope(side, 24) with { WalletUnits = BigInteger.Pow(10, 90),
                WalletFundingCapUnits = BigInteger.Pow(10, 100), MarginUnits = 100 };
            var state = CapacityTestData.Admit(p, e);
            var oracle = new FixedAnchor(side, e.Anchor.Quantity, e.Anchor.Cost, e.Anchor.Gross);
            var c = BigInteger.Zero; var x = BigInteger.Zero;
            for (var j = 0; j < 7; j++)
            {
                var q = random.Next(1, 3); var price = random.Next(1, 6);
                var result = state.Reduce(new(q), new(price), 1);
                c += q; x += price * q * CapacityTestData.V;
                var expected = oracle.Evaluate(new(c), new(x));
                Assert.Equal(expected.GrossPnl, result.Allocation.Gross);
                Assert.Equal(expected.RemainingCost, result.Allocation.Cost);
                state = result.Next;
                if (j % 2 == 0)
                {
                    var added = new QuantityUnits(2); var cost = new MoneyUnits(random.Next(1, 19));
                    var rebase = state.TryRebase(p, added, cost, new(100), state.OperationsUsed + state.Certificate.Envelope.CounterHighWater + 1);
                    Assert.True(rebase.Accepted, rebase.Result);
                    oracle = oracle.Rebase(new(c), new(x), added, cost); c = 0; x = 0; state = rebase.Reservation!;
                    Assert.Equal(expected.GrossPnl, state.Certificate.Envelope.Anchor.Gross);
                }
            }
            var remaining = state.Certificate.Envelope.Anchor.Quantity.Value - state.ClosedQuantity.Value;
            var final = state.Reduce(new(remaining), new(1), 0);
            Assert.True(final.Next.IsFlat); Assert.Equal(default, final.Settlement.Residual);
            Assert.Equal(oracle.Evaluate(oracle.OriginalQuantity, new(x + remaining * CapacityTestData.V)).GrossPnl,
                final.Allocation.Gross);
        }
    }

    [Fact]
    public void DeficitsNeverBlockReductionButBlockGrowthAndCannotBeSilentlyRepaid()
    {
        var state = CapacityTestData.Admit(envelope: CapacityTestData.Envelope(AllocationSide.Short));
        state = state.Reduce(new(1), new(1), 0).Next;
        Assert.True(state.Deficit.Value.Sign > 0);
        Assert.False(state.TryRebase(state.Profile, new(1), new(1), new(0), 2).Accepted);
        var liability = state.Deficit.Value;
        var final = state.Reduce(new(11), new(1), 0);
        Assert.True(final.Next.IsFlat); Assert.True(final.Next.Deficit.Value >= liability);
    }

    [Fact]
    public void InvalidFramesStepsFeesAndCounterRegressionRejectWithoutConsumingReservation()
    {
        var e = CapacityTestData.Envelope() with { TickUnits = 2, QuantityStepUnits = 2 };
        var r = CapacityTestData.Admit(envelope: e);
        Assert.Throws<ArgumentException>(() => r.Reduce(new(1), new(2), 0));
        Assert.Throws<ArgumentException>(() => r.Reduce(new(2), new(1), 0));
        Assert.Throws<ArgumentException>(() => r.Reduce(new(14), new(2), 0));
        Assert.Throws<ArgumentException>(() => r.Reduce(new(2), new(2), e.MaximumFeeRateUnits + 1));
        Assert.Throws<ArgumentException>(() => r.Reduce(new(2), new(e.MaximumPriceUnits + 2), 0));
        Assert.False(r.TryRebase(r.Profile, new(2), new(5), new(10), 0).Accepted);
        Assert.Equal(0, r.OperationsUsed); Assert.Equal(6, r.RemainingSteps);
        Assert.True(r.Reduce(new(12), new(2), 0).Next.IsFlat);
    }

    [Fact]
    public void MaximumAnchorComponentsAndSubQuantumResiduesFitTheirAnalyticalCertificate()
    {
        foreach (var side in new[] { AllocationSide.Long, AllocationSide.Short })
        {
            var n = (BigInteger.One << 254) - 1; var d = n - 2;
            var cost = new Rational(n, d);
            var e = CapacityTestData.Envelope(side, 3) with {
                Anchor = new(side, new(3), cost, cost * (int)side) };
            var state = CapacityTestData.Admit(envelope: e);
            for (var i = 0; i < 3; i++) state = state.Reduce(new(1), new(1), 1).Next;
            Assert.True(state.IsFlat);
        }
    }

    [Fact]
    public void IndependentConcurrentSimulationsAreDeterministicAndDoNotShareBudgets()
    {
        var r = CapacityTestData.Admit();
        Parallel.For(0, 100, _ => {
            var result = r.Reduce(new(12), new(1), 1);
            Assert.True(result.Next.IsFlat); Assert.Equal(1, result.Next.OperationsUsed);
        });
        Assert.Equal(0, r.OperationsUsed);
        // Deliberately no claim of concurrent persisted settlement/idempotency.
    }

    [Theory]
    [InlineData(AllocationSide.Long)]
    [InlineData(AllocationSide.Short)]
    public void GlobalAtomEnvelopeSupportsMaximumProductsAndMinimumBookFees(AllocationSide side)
    {
        var v = CapacityTestData.V; var max = ((BigInteger.One << 96) - 1) * v;
        var envelope = CapacityTestData.Envelope(side) with {
            Anchor = new(side, new(max), new Rational(17), default), QuantityStepUnits = max,
            MaximumPriceUnits = 3 * max, MultiplierUnits = max, MaximumFeeRateUnits = v - 1 };
        var reservation = CapacityTestData.Admit(envelope: envelope);
        var result = reservation.Reduce(new(max), new(3 * max), v - 1);
        Assert.True(result.Next.IsFlat);
        Assert.Equal(3 * max * max * max * v, result.Next.ExitNotional.Value);
        Assert.Equal(3 * max * max * max * (v - 1), result.Fee.Value);
        var tiny = CapacityTestData.Admit(envelope: CapacityTestData.Envelope(side, 1));
        Assert.Equal(BigInteger.One, tiny.Reduce(new(1), new(1), 1).Fee.Value);
    }
}
