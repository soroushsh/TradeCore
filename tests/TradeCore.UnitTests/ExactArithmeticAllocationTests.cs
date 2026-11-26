using System.Diagnostics;
using System.Numerics;
using TradeCore.Application.FinancialArithmetic;
using Xunit.Abstractions;

namespace TradeCore.UnitTests;

public sealed class ExactArithmeticAllocationTests(ITestOutputHelper output)
{
    private static readonly BigInteger U = BigInteger.Pow(10, 112);
    private static readonly BigInteger V = BigInteger.Pow(10, 28);
    private static QuantityUnits Q(int nominal) => new(nominal * V);
    private static MoneyUnits M(int nominal) => new(nominal * U);
    private static Rational R(BigInteger numerator, BigInteger denominator) => new(numerator, denominator);

    [Theory]
    [InlineData(AllocationSide.Long, 2, 1)]
    [InlineData(AllocationSide.Short, 1, 2)]
    [InlineData(AllocationSide.Long, 1, -2)]
    [InlineData(AllocationSide.Short, 2, -1)]
    public void RepeatingWeightedAverageLongAndShortVectorsSettleExactly(AllocationSide side, int price, int finalPnl)
    {
        var anchor = new FixedAnchor(side, Q(3), new Rational(5 * U), default);
        var posted = BigInteger.Zero; var residual = default(Rational);
        for (var c = 1; c <= 3; c++)
        {
            var state = anchor.Evaluate(Q(c), M(price * c));
            Assert.Equal(R(finalPnl * U * c, 3), state.GrossPnl);
            Assert.Equal(R(5 * U * (3 - c), 3), state.RemainingCost);
            var next = state.Settlement;
            Assert.Equal(state.GrossPnl, new Rational(next.Posted.Value) + next.Residual);
            Assert.True(next.Residual >= new Rational(0) && next.Residual < new Rational(1));
            var deltaPosted = next.Posted.Value - posted;
            var deltaResidual = next.Residual - residual;
            Assert.Equal(R(finalPnl * U, 3), new Rational(deltaPosted) + deltaResidual);
            posted = next.Posted.Value; residual = next.Residual;
        }
        Assert.Equal(finalPnl * U, posted);
        Assert.Equal(default, residual);
    }

    [Fact]
    public void RebaseRetainsLifetimeGrossAndResidualWithoutRoundingTheAverage()
    {
        var original = new FixedAnchor(AllocationSide.Long, Q(3), new Rational(5 * U), default);
        var before = original.Evaluate(Q(1), M(2));
        var rebased = original.Rebase(Q(1), M(2), Q(1), M(4));
        Assert.Equal(R(22 * U, 3), rebased.EntryCost);
        Assert.Equal(R(U, 3), rebased.AccruedGross);
        Assert.Equal(Q(3), rebased.OriginalQuantity);
        Assert.Equal(before.GrossPnl, rebased.Evaluate(default, default).GrossPnl);
        Assert.Equal(before.Settlement, rebased.Evaluate(default, default).Settlement);
        var expected = new[] { R(8 * U, 9), R(13 * U, 9), R(2 * U, 1) };
        for (var c = 1; c <= 3; c++) Assert.Equal(expected[c - 1], rebased.Evaluate(Q(c), M(3 * c)).GrossPnl);
        Assert.Equal(default, rebased.Evaluate(Q(3), M(9)).Settlement.Residual);
    }

    [Fact]
    public void ResidualCanDecreaseBeforeFlatAndCannotBePaidTwice()
    {
        // Actual decimal-atom vector from the review: 1@0.4 + 6@0.1, then closes @0.5.
        var anchor = new FixedAnchor(AllocationSide.Long, Q(7), new Rational(U), default);
        var expected = new[] { R(3, 7), R(6, 7), R(2, 7) };
        var oldP = default(Rational); var oldResidual = default(Rational); var oldPosted = BigInteger.Zero;
        for (var c = 1; c <= 3; c++)
        {
            var state = anchor.Evaluate(Q(c), new MoneyUnits(c * U / 2));
            Assert.Equal(expected[c - 1], state.Settlement.Residual);
            var dr = state.Settlement.Residual - oldResidual;
            var du = state.Settlement.Posted.Value - oldPosted;
            Assert.Equal(state.GrossPnl - oldP, new Rational(du) + dr);
            if (c == 3) { Assert.Equal(R(-4, 7), dr); Assert.True(state.RemainingQuantity.Value > 0); }
            oldP = state.GrossPnl; oldResidual = state.Settlement.Residual; oldPosted = state.Settlement.Posted.Value;
        }
    }

    [Fact]
    public void PrefixAndMarginVectorsReleaseEveryUnit()
    {
        var releases = Enumerable.Range(1, 3).Select(c => PrefixAllocation.Delta(5, c - 1, c, 3)).ToArray();
        Assert.Equal(new BigInteger[] { 1, 2, 2 }, releases);
        foreach (var total in new[] { BigInteger.One, new BigInteger(5), U + 1 })
        foreach (var weights in new[] { new[] { 1, 1, 1 }, new[] { 1, 2 }, new[] { 2, 1 }, new[] { 3 } })
        {
            BigInteger prefix = 0, sum = 0;
            foreach (var w in weights)
            {
                var delta = PrefixAllocation.Delta(total, prefix, prefix + w, weights.Sum());
                Assert.True(delta >= 0); sum += delta; prefix += w;
            }
            Assert.Equal(total, sum);
        }
        Assert.Equal(BigInteger.Zero, PrefixAllocation.Delta(5, 1, 1, 3));
        Assert.Throws<ArgumentOutOfRangeException>(() => PrefixAllocation.Delta(1, 2, 1, 3));
        Assert.Throws<ArgumentOutOfRangeException>(() => PrefixAllocation.Cumulative(-1, 1, 3));
        Assert.Throws<ArgumentOutOfRangeException>(() => PrefixAllocation.Cumulative(1, -1, 3));
        Assert.Throws<ArgumentOutOfRangeException>(() => PrefixAllocation.Cumulative(1, 4, 3));
        Assert.Throws<ArgumentOutOfRangeException>(() => PrefixAllocation.Cumulative(1, 0, 0));
    }

    [Fact]
    public void InvalidAnchorsAndOutOfRangeAllocationsFailWithoutMutation()
    {
        Assert.Throws<ArgumentOutOfRangeException>(() => new FixedAnchor((AllocationSide)0, Q(1), new Rational(1), default));
        Assert.Throws<ArgumentOutOfRangeException>(() => new FixedAnchor(AllocationSide.Long, default, new Rational(1), default));
        Assert.Throws<ArgumentOutOfRangeException>(() => new FixedAnchor(AllocationSide.Long, Q(1), default, default));
        Assert.Throws<ArgumentException>(() => new FixedAnchor(AllocationSide.Long, Q(1), new Rational(1), new Rational(1, 3)));
        var anchor = new FixedAnchor(AllocationSide.Long, Q(3), new Rational(5 * U), default);
        Assert.Throws<ArgumentOutOfRangeException>(() => anchor.Evaluate(Q(4), M(1)));
        Assert.Throws<ArgumentOutOfRangeException>(() => anchor.Evaluate(Q(-1), M(1)));
        Assert.Throws<ArgumentOutOfRangeException>(() => anchor.Evaluate(Q(1), M(-1)));
        Assert.Throws<ArgumentOutOfRangeException>(() => anchor.Evaluate(default, M(1)));
        Assert.Throws<ArgumentOutOfRangeException>(() => anchor.Rebase(Q(1), M(2), default, M(1)));
        Assert.Throws<ArgumentOutOfRangeException>(() => anchor.Rebase(Q(1), M(2), Q(1), default));
        Assert.Throws<InvalidOperationException>(() => anchor.Rebase(Q(3), M(6), Q(1), M(1)));
        Assert.Equal(new Rational(5 * U), anchor.EntryCost);
    }

    [Fact]
    public void SeededPrefixAllocationConservesWideTotalsForEveryPartition()
    {
        var random = new Random(3245);
        for (var run = 0; run < 1000; run++)
        {
            var weights = Enumerable.Range(0, random.Next(1, 30)).Select(_ => random.Next(1, 100)).ToArray();
            var total = (BigInteger.One << random.Next(1, 512)) + random.Next(100);
            BigInteger prefix = 0, allocated = 0;
            foreach (var w in weights)
            {
                allocated += PrefixAllocation.Delta(total, prefix, prefix + w, weights.Sum()); prefix += w;
                Assert.Equal(PrefixAllocation.Cumulative(total, prefix, weights.Sum()), allocated);
            }
            Assert.Equal(total, allocated);
        }
    }

    [Fact]
    public void SeededReduceAddHistoriesPreserveGlobalEconomicsAndFlatResidual()
    {
        var random = new Random(20261127); var histories = 0; var reductions = 0; var decreasingClaims = 0;
        foreach (var side in new[] { AllocationSide.Long, AllocationSide.Short })
        for (var run = 0; run < 500; run++)
        {
            var qty = random.Next(2, 20);
            BigInteger entries = qty * random.Next(1, 100), exits = 0;
            var anchor = new FixedAnchor(side, new(qty), new Rational(entries), default);
            BigInteger closed = 0, anchorExit = 0;
            var previous = anchor.Evaluate(default, default);
            for (var step = 0; step < 60 && previous.RemainingQuantity.Value > 0; step++)
            {
                if (random.Next(4) == 0)
                {
                    var added = random.Next(1, 10); var cost = added * random.Next(1, 100);
                    var next = anchor.Rebase(new(closed), new(anchorExit), new(added), new(cost));
                    Assert.Equal(previous.GrossPnl, next.Evaluate(default, default).GrossPnl);
                    Assert.Equal(previous.Settlement, next.Evaluate(default, default).Settlement);
                    Assert.Equal(previous.RemainingCost + new Rational(cost), next.EntryCost);
                    entries += cost; anchor = next; closed = anchorExit = 0;
                    previous = anchor.Evaluate(default, default);
                }
                else
                {
                    var reduce = random.Next(1, (int)previous.RemainingQuantity.Value + 1);
                    var value = reduce * random.Next(1, 100); closed += reduce; anchorExit += value; exits += value;
                    var next = anchor.Evaluate(new(closed), new(anchorExit));
                    Assert.Equal((new Rational(exits - entries) + next.RemainingCost) * (int)side, next.GrossPnl);
                    var dr = next.Settlement.Residual - previous.Settlement.Residual;
                    var du = next.Settlement.Posted.Value - previous.Settlement.Posted.Value;
                    Assert.Equal(next.GrossPnl - previous.GrossPnl, new Rational(du) + dr);
                    if (dr.Numerator.Sign < 0) decreasingClaims++;
                    Assert.Equal(previous.RemainingQuantity.Value - reduce, next.RemainingQuantity.Value);
                    Assert.True(next.RemainingCost.Numerator.Sign >= 0);
                    previous = next; reductions++;
                }
            }
            if (previous.RemainingQuantity.Value > 0)
            {
                var value = previous.RemainingQuantity.Value * random.Next(1, 100);
                exits += value; anchorExit += value; closed += previous.RemainingQuantity.Value;
                previous = anchor.Evaluate(new(closed), new(anchorExit));
            }
            Assert.Equal(new Rational((int)side * (exits - entries)), previous.GrossPnl);
            Assert.Equal(default, previous.RemainingCost);
            Assert.Equal(default, previous.Settlement.Residual);
            Assert.Equal(new QuantityUnits(0), previous.RemainingQuantity);
            histories++;
        }
        Assert.True(decreasingClaims > 0);
        output.WriteLine("Seeded properties: {0} histories; {1} reductions; {2} decreasing residuals.", histories, reductions, decreasingClaims);
    }

    [Fact]
    public void WideAnchorAndTinyQuantityNeverRequireClrDecimal()
    {
        var quantity = new QuantityUnits(1000 * V - 1);
        var wide = (BigInteger.One << 700) + 123;
        var cost = new Rational(3 * wide + 1, 3);
        var anchor = new FixedAnchor(AllocationSide.Short, quantity, cost, new Rational(-1, 3));
        var partial = anchor.Evaluate(new QuantityUnits(1), new MoneyUnits(1));
        Assert.Equal(new QuantityUnits(quantity.Value - 1), partial.RemainingQuantity);
        Assert.Equal(new Rational(-1, 3) - (new Rational(1) - cost / quantity.Value), partial.GrossPnl);
        Assert.Equal(new Rational(wide - 7), anchor.Evaluate(quantity, new MoneyUnits(7)).GrossPnl);
        Assert.Equal(default, anchor.Evaluate(quantity, new MoneyUnits(7)).Settlement.Residual);
    }

    [Fact]
    public void DiagnosticMicrobenchmarkOfCriticalExactOperations()
    {
        // No pass/fail latency threshold: host noise is not a correctness assertion.
        var n = (BigInteger.One << 2048) - 1;
        var cost = new Rational(n, n - 2);
        var anchor = new FixedAnchor(AllocationSide.Long, new(10000), cost, cost - new Rational(1));
        var watch = Stopwatch.StartNew(); Rational last = default;
        for (var i = 1; i <= 5000; i++)
            last = anchor.Evaluate(new(i), new(i * 2)).GrossPnl;
        watch.Stop();
        Assert.Equal(new Rational(9999) + cost / new BigInteger(2), last);
        output.WriteLine("Diagnostic only: 5000 fixed-anchor evaluations, 2048-bit input, {0} ms; runtime {1}.", watch.ElapsedMilliseconds, Environment.Version);
    }
}
