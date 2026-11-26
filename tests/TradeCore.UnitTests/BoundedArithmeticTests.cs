using System.Numerics;
using TradeCore.Application.FinancialArithmetic;
using TradeCore.Application.FinancialArithmetic.Capacity;

namespace TradeCore.UnitTests;

public class BoundedArithmeticTests
{
    private static BoundedArithmetic Engine(CapacityLimits? limits = null)
        => new(limits ?? CapacityTestData.Limits);

    [Theory]
    [InlineData(-8, 3, -3, -2)]
    [InlineData(8, -3, -3, -2)]
    [InlineData(-8, -3, 2, 3)]
    [InlineData(0, 3, 0, 0)]
    public void SignedArithmeticPreservesStageOneSemantics(int n, int d, int floor, int ceil)
    {
        var m = Engine();
        Assert.Equal(new BigInteger(floor), m.Floor(n, d)); Assert.Equal(new BigInteger(ceil), m.Ceiling(n, d));
        var r = m.Normalize(n, d);
        Assert.Equal(new Rational(n, d), r);
        var split = m.Decompose(r);
        Assert.Equal(r, new Rational(split.Posted.Value) + split.Residual);
        Assert.True(split.Residual >= default(Rational) && split.Residual < new Rational(1));
        Assert.Throws<DivideByZeroException>(() => m.Divide(1, 0));
        Assert.Throws<DivideByZeroException>(() => m.Normalize(1, 0));
    }

    [Fact]
    public void PrimitiveBoundariesRejectBeforeProductAndTraceMutation()
    {
        var l = CapacityTestData.Limits with { ProductBits = 512 };
        var m = Engine(l); var a = (BigInteger.One << 256) - 1;
        Assert.Equal(a * a, m.Multiply(a, a));
        var count = m.Trace.Count;
        Assert.Throws<CapacityExceededException>(() => m.Multiply(a + 1, a));
        Assert.Equal(count, m.Trace.Count);
        Assert.Equal((BigInteger.One << 511), m.Multiply(BigInteger.One << 511, 1));
        Assert.Throws<CapacityExceededException>(() => m.Add(BigInteger.One << 20000, 0));
        var negative = m.Subtract(-a, a);
        Assert.Equal(-2 * a, negative);
    }

    [Theory]
    [InlineData("operations")]
    [InlineData("memory")]
    [InlineData("work")]
    public void LogicalBudgetExhaustionHappensBeforeTheNextNode(string budget)
    {
        var first = Engine(); first.Add(5, 6); var u = first.Usage;
        var l = budget switch {
            "operations" => CapacityTestData.Limits with { Operations = 1 },
            "memory" => CapacityTestData.Limits with { EstimatedBytes = u.EstimatedBytes },
            _ => CapacityTestData.Limits with { WorkUnits = u.WorkUnits }
        };
        var m = Engine(l); Assert.Equal(11, m.Add(5, 6));
        Assert.Throws<CapacityExceededException>(() => m.Add(5, 6));
        Assert.Single(m.Trace);
        Assert.Equal(u, m.Usage);
    }

    [Fact]
    public void MaximumNormalizedComponentsAndOneAboveAreCheckedExactly()
    {
        var m = Engine(CapacityTestData.Limits with { NumeratorBits = 256, DenominatorBits = 256 });
        var n = (BigInteger.One << 256) - 1;
        Assert.Equal(new Rational(n, n - 1), m.Normalize(n, n - 1));
        Assert.Equal(new Rational(-n, n - 1), m.Normalize(-n, n - 1));
        Assert.Throws<CapacityExceededException>(() => m.Normalize(n + 1, 1));
        Assert.Throws<CapacityExceededException>(() => m.Normalize(1, n + 1));
        Assert.Equal(default, m.Normalize(0, n + 1)); // exact zero canonicalizes to 0/1
    }

    [Theory]
    [InlineData(256)]
    [InlineData(512)]
    [InlineData(1024)]
    [InlineData(2048)]
    [InlineData(4096)]
    public void AdversarialFibonacciGcdIsBoundedBeforeEveryRemainder(int bits)
    {
        BigInteger a = 1, b = 1;
        while (b.GetBitLength() < bits) (a, b) = (b, a + b);
        var m = Engine(); Assert.Equal(BigInteger.One, m.Gcd(a, b));
        var steps = m.Usage.GcdSteps;
        Assert.InRange(steps, 2, 2L * bits + 1);
        foreach (var delta in new[] { -1, 0, 1 })
        {
            var bounded = Engine(CapacityTestData.Limits with { GcdSteps = steps + delta });
            if (delta < 0) Assert.Throws<CapacityExceededException>(() => bounded.Gcd(a, b));
            else Assert.Equal(BigInteger.One, bounded.Gcd(a, b));
        }
    }

    [Fact]
    public void MeteredRationalPrefixProductsAndRebaseAgreeWithStageOne()
    {
        var m = Engine();
        var a = new Rational(-3, 7); var b = new Rational(5, 11);
        Assert.Equal(a + b, m.Add(a, b)); Assert.Equal(a - b, m.Subtract(a, b)); Assert.Equal(a * b, m.Multiply(a, b));
        Assert.Equal(PrefixAllocation.Cumulative(7, 2, 3), m.Prefix(7, 2, 3));
        var anchor = new FixedAnchor(AllocationSide.Short, new(3), new Rational(5), default);
        var metered = new MeteredAnchor(anchor.Side, anchor.OriginalQuantity, anchor.EntryCost, anchor.AccruedGross);
        m.Validate(metered);
        var expected = anchor.Rebase(new(1), new(7), new(2), new(11));
        var actual = m.Rebase(metered, new(1), new(7), new(2), new(11));
        Assert.Equal(expected.EntryCost, actual.Cost); Assert.Equal(expected.AccruedGross, actual.Gross);
        Assert.Equal(expected.OriginalQuantity, actual.Quantity);
        Assert.Equal(BigInteger.Pow(10, 28), m.Notional(1, 1, 1).Value);
        Assert.Equal(BigInteger.One, m.Fee(1, 1, 1, 1).Value);
        Assert.Throws<ArgumentException>(() => m.Validate(metered with { Gross = new Rational(1, 3) }));
    }
}
