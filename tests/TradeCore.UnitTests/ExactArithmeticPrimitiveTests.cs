using System.Numerics;
using TradeCore.Application.FinancialArithmetic;

namespace TradeCore.UnitTests;

public sealed class ExactArithmeticPrimitiveTests
{
    private static readonly ExactInputLimits Limits = new(1024, 512);
    private static readonly BigInteger U = BigInteger.Pow(10, 112);
    private static ExactDecimal D(string x) => ExactDecimal.Parse(x, Limits);
    private static PriceUnits P(string x) => PriceUnits.ParseNominal(x, Limits);
    private static QuantityUnits Q(string x) => QuantityUnits.ParseNominal(x, Limits);
    private static MoneyUnits M(string x) => MoneyUnits.ParseNominal(x, Limits);

    [Theory]
    [InlineData(1, 3, 0, 1)][InlineData(-1, 3, -1, 0)]
    [InlineData(1, -3, -1, 0)][InlineData(-1, -3, 0, 1)]
    [InlineData(-6, 3, -2, -2)][InlineData(6, -3, -2, -2)]
    [InlineData(0, 3, 0, 0)][InlineData(7, 3, 2, 3)][InlineData(-7, 3, -3, -2)]
    public void SignedFloorAndCeilingAreMathematical(int n, int d, int floor, int ceiling)
    {
        Assert.Equal(new BigInteger(floor), ExactInteger.FloorDivide(n, d));
        Assert.Equal(new BigInteger(ceiling), ExactInteger.CeilingDivide(n, d));
    }

    [Fact]
    public void LargeDivisionNeverUsesARoundedIntermediate()
    {
        var power = BigInteger.Pow(10, 1000); var n = 3 * power - 1;
        Assert.Equal(power - 1, ExactInteger.FloorDivide(n, 3));
        Assert.Equal(power, ExactInteger.CeilingDivide(n, 3));
        Assert.Equal(-power, ExactInteger.FloorDivide(-n, 3));
        Assert.Equal(-power + 1, ExactInteger.CeilingDivide(-n, 3));
        Assert.Throws<DivideByZeroException>(() => ExactInteger.FloorDivide(1, 0));
        Assert.Throws<DivideByZeroException>(() => ExactInteger.CeilingDivide(1, 0));
    }

    [Fact]
    public void RationalNormalizationAndDefaultZeroAgreeIncludingHashing()
    {
        Assert.Equal(new Rational(-1, 3), new Rational(2, -6));
        Assert.Equal(new Rational(1, 3), new Rational(-2, -6));
        Assert.Equal(new Rational(0, 1), new Rational(0, -7));
        Assert.Equal(new Rational(0), default(Rational));
        Assert.Equal(new Rational(0).GetHashCode(), default(Rational).GetHashCode());
        Assert.Equal("0/1", default(Rational).ToString());
        Assert.Throws<DivideByZeroException>(() => new Rational(0, 0));
        Assert.Equal(new Rational(1, 3), Rational.Parse("1/3", Limits));
        foreach (var bad in new[] { "2/6", "0/2", "1/-3", "1/0", "1//3", "1", "01/3", "-0/1", "+1/3" })
            Assert.Throws<FormatException>(() => Rational.Parse(bad, Limits));
        Assert.Throws<ExactArithmeticLimitException>(() => Rational.Parse(new string('9', 1025) + "/1", Limits));
    }

    [Fact]
    public void RationalOperatorsAndSubQuantumEntitlementsAreExact()
    {
        var a = new Rational(1, 3); var b = new Rational(1, 2);
        Assert.Equal(new Rational(5, 6), a + b);
        Assert.Equal(new Rational(-1, 6), a - b);
        Assert.Equal(new Rational(1, 6), a * b);
        Assert.Equal(new Rational(2, 3), a / b);
        Assert.Equal(new Rational(1), a * 3);
        Assert.Equal(new Rational(1, 9), a / new BigInteger(3));
        var equivalent = new Rational(2, 6);
        Assert.True(a < b); Assert.True(b >= a); Assert.True(a <= equivalent); Assert.True(a == equivalent);
        Assert.Throws<DivideByZeroException>(() => a / default(Rational));
        foreach (var fraction in new[] { new Rational(1, 2), new Rational(1, 3), new Rational(1, BigInteger.One << 1000), new Rational(-1, 3) })
        {
            var s = ResidualDecomposition.FromBookUnits(fraction);
            Assert.Equal(fraction, new Rational(s.Posted.Value) + s.Residual);
            Assert.True(s.Residual >= new Rational(0) && s.Residual < new Rational(1));
        }
        Assert.Equal(new MoneyUnits(-1), ResidualDecomposition.FromBookUnits(new Rational(-1, 3)).Posted);
        Assert.Equal(new Rational(2, 3), ResidualDecomposition.FromBookUnits(new Rational(-1, 3)).Residual);
        // Nominal delta/2 and delta/3 are exactly represented as ratios, not MoneyUnits.
        Assert.Equal(new Rational(1, U * 2), b / U);
        Assert.Equal(new Rational(1, U * 3), a / U);
        var halfQuantumText = "0." + new string('0', 112) + "5";
        Assert.Equal(new Rational(1, 2), D(halfQuantumText).ToRational() * U);
    }

    [Fact]
    public void TickAndStepRoundingAreSideSelectableAndNeverUseDisplayPrecision()
    {
        var tick = P("0.00000005"); var value = P("0.00000037");
        Assert.Equal(P("0.00000035"), value.RoundDown(tick));
        Assert.Equal(P("0.0000004"), value.RoundUp(tick));
        Assert.Equal(-P("0.0000004"), (-value).RoundDown(tick));
        Assert.Equal(-P("0.00000035"), (-value).RoundUp(tick));
        Assert.Equal(value.RoundUp(tick), value.RoundUp(tick).RoundDown(tick));
        Assert.True(value.RoundDown(tick).IsAligned(tick));
        Assert.Equal(Q("0.00000003"), Q("0.00000005").RoundDown(Q("0.00000003")));
        Assert.True(Q("0.00000006").IsAligned(Q("0.00000003")));
        Assert.Throws<ArgumentOutOfRangeException>(() => value.RoundUp(default));
        Assert.Throws<ArgumentOutOfRangeException>(() => ExactInteger.AlignDown(10, -1));
    }

    [Fact]
    public void FourScale28FactorsProduceOneExactBookUnit()
    {
        var tiny = "0." + new string('0', 27) + "1";
        Assert.Equal(new MoneyUnits(BigInteger.Pow(10, 28)), FinancialProducts.Notional(P(tiny), Q(tiny), D(tiny)));
        Assert.Equal(new MoneyUnits(1), FinancialProducts.Fee(P(tiny), Q(tiny), D(tiny), D(tiny)));
        Assert.Equal(M("0.00000000000035"), FinancialProducts.Notional(P("0.00000035"), Q("0.000001"), D("1")));
        var fee = FinancialProducts.Fee(P("0.00000035"), Q("0.000001"), D("1"), D("0.00000001"));
        Assert.Equal(new MoneyUnits(35 * BigInteger.Pow(10, 90)), fee);
        Assert.Equal(new MoneyUnits(1500), Enumerable.Repeat(new MoneyUnits(1), 1500).Aggregate(default(MoneyUnits), (x, y) => x + y));
        var max = (BigInteger.One << 96) - 1;
        Assert.Equal(new MoneyUnits(max * max * U), FinancialProducts.Notional(P(max.ToString()), Q(max.ToString()), D("1")));
    }

    [Fact]
    public void InvalidProductsAndFinerAtomsRejectRatherThanRound()
    {
        Assert.Throws<ArgumentOutOfRangeException>(() => FinancialProducts.Notional(P("-1"), Q("1"), D("1")));
        Assert.Throws<ArgumentOutOfRangeException>(() => FinancialProducts.Notional(P("1"), default, D("1")));
        Assert.Throws<ArgumentOutOfRangeException>(() => FinancialProducts.Notional(P("1"), Q("1"), D("0")));
        Assert.Throws<ArgumentOutOfRangeException>(() => FinancialProducts.Fee(P("1"), Q("1"), D("1"), D("1")));
        Assert.Throws<ArgumentOutOfRangeException>(() => FinancialProducts.Fee(P("1"), Q("1"), D("1"), D("-0.1")));
        var finer = D("0." + new string('0', 28) + "1");
        Assert.Throws<ExactArithmeticLimitException>(() => FinancialProducts.Notional(P("1"), Q("1"), finer));
        Assert.Throws<ExactArithmeticLimitException>(() => FinancialProducts.Fee(P("1"), Q("1"), D("1"), finer));
    }

    [Fact]
    public void RationalMarginCeilingDoesNotLoseOrDoubleChargeExcessCollateral()
    {
        var theoretical = FinancialProducts.TheoreticalMargin(new MoneyUnits(1), D("3"));
        Assert.Equal(new Rational(1, 3), theoretical);
        Assert.Equal(BigInteger.One, theoretical.Ceiling());
        Assert.Equal(new Rational(2, 3), new Rational(theoretical.Ceiling()) - theoretical);
        Assert.Throws<ArgumentOutOfRangeException>(() => FinancialProducts.TheoreticalMargin(new MoneyUnits(1), D("0")));
    }

    [Fact]
    public void ExplicitWorkBudgetRejectsOverflowButDoesNotRoundBoundaryValues()
    {
        Assert.Equal(new BigInteger(4), ExactInteger.MultiplyWithinBudget(2, 2, 3));
        Assert.Equal(new BigInteger(-127), ExactInteger.MultiplyWithinBudget(-127, 1, 7));
        Assert.Equal(BigInteger.Zero, ExactInteger.AddWithinBudget(127, -127, 7));
        Assert.Throws<ExactArithmeticLimitException>(() => ExactInteger.MultiplyWithinBudget(2, 2, 2));
        Assert.Throws<ExactArithmeticLimitException>(() => ExactInteger.MultiplyWithinBudget(127, 127, 7));
        Assert.Throws<ExactArithmeticLimitException>(() => ExactInteger.AddWithinBudget(127, 1, 7));
        Assert.Throws<ExactArithmeticLimitException>(() => ExactInteger.RequireBitLength(-128, 7));
        Assert.Throws<ArgumentOutOfRangeException>(() => ExactInteger.RequireBitLength(0, 0));
    }

    [Fact]
    public void SeededRationalPropertiesUseIndependentCrossProductIdentities()
    {
        var random = new Random(1457);
        for (var i = 0; i < 2000; i++)
        {
            BigInteger n = random.NextInt64(-10000000000, 10000000000), m = random.NextInt64(-10000000000, 10000000000);
            BigInteger d = random.Next(1, 100000), e = random.Next(1, 100000);
            var a = new Rational(n, d); var b = new Rational(m, e);
            var sum = a + b; var product = a * b;
            Assert.Equal((n * e + m * d) * sum.Denominator, sum.Numerator * d * e);
            Assert.Equal(n * m * product.Denominator, product.Numerator * d * e);
            Assert.Equal((n * e).CompareTo(m * d), a.CompareTo(b));
            Assert.Equal(a, (a + b) - b);
            if (!m.IsZero) Assert.Equal(a, (a / b) * b);
            Assert.True(a.Floor() * d <= n && (a.Floor() + 1) * d > n);
            Assert.True(a.Ceiling() * d >= n && (a.Ceiling() - 1) * d < n);
            Assert.Equal(BigInteger.One, BigInteger.GreatestCommonDivisor(BigInteger.Abs(sum.Numerator), sum.Denominator));
        }
    }

    [Fact]
    public void LargeCrossCancellationAndImmutableParallelUseRemainExact()
    {
        var large = BigInteger.One << 4096;
        var a = new Rational(large, large + 1); var b = new Rational(large + 1, large);
        Parallel.For(0, 200, _ => Assert.Equal(new Rational(1), a * b));
        Assert.Equal(large, a.Numerator);
        Assert.Equal(large + 1, a.Denominator);
    }

    [Fact]
    public void BeyondClrBoundaryComponentsAndWideRatiosHaveNoOverflowOrLostUnits()
    {
        var max = (BigInteger.One << 96) - 1;
        foreach (var value in new[] { max - 1, max, max + 1, -max, -max - 1, BigInteger.Zero })
        {
            var money = new MoneyUnits(value * U + 1);
            Assert.Equal(money, MoneyUnits.ParseNominal(money.ToNominalString(), Limits));
            Assert.Equal(new MoneyUnits(1), money - new MoneyUnits(value * U));
        }
        var random = new Random(987);
        for (var i = 0; i < 200; i++)
        {
            var bytes = new byte[64]; random.NextBytes(bytes); var n = new BigInteger(bytes);
            random.NextBytes(bytes); var m = new BigInteger(bytes);
            random.NextBytes(bytes); var d = BigInteger.Abs(new BigInteger(bytes)) + 1;
            random.NextBytes(bytes); var e = BigInteger.Abs(new BigInteger(bytes)) + 1;
            var a = new Rational(n, d); var b = new Rational(m, e);
            var sum = a + b;
            Assert.Equal((n * e + m * d) * sum.Denominator, sum.Numerator * d * e);
            Assert.Equal(a, (a + b) - b);
            Assert.Equal(a, Rational.Parse(a.ToString(), Limits));
            if (m != 0) Assert.Equal(a, a * b / b);
        }
    }
}
