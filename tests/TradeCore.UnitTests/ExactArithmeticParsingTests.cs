using System.Buffers;
using System.Globalization;
using System.Numerics;
using System.Text;
using System.Text.Json;
using TradeCore.Application.FinancialArithmetic;

namespace TradeCore.UnitTests;

public sealed class ExactArithmeticParsingTests
{
    private static readonly ExactInputLimits Limits = new(1024, 512);

    [Theory]
    [InlineData("0")]
    [InlineData("1")]
    [InlineData("-1")]
    [InlineData("79228162514264337593543950336")]
    [InlineData("-999999999999999999999999999999999999999999999999999")]
    public void CanonicalIntegersRoundTripExactly(string text) => Assert.Equal(text, CanonicalInteger.Format(CanonicalInteger.Parse(text, Limits)));

    [Theory]
    [InlineData("")][InlineData("-0")][InlineData("00")][InlineData("01")][InlineData("-01")]
    [InlineData("+1")][InlineData(" 1")][InlineData("1 ")][InlineData("1\n")][InlineData("1.0")]
    [InlineData("1e2")][InlineData("1,000")][InlineData("۱")][InlineData("١")][InlineData("−1")]
    [InlineData("NaN")][InlineData("Infinity")][InlineData("-")]
    public void AmbiguousIntegerInputsAreRejected(string text) => Assert.Throws<FormatException>(() => CanonicalInteger.Parse(text, Limits));

    [Theory]
    [InlineData("0")][InlineData("-1")][InlineData("1000")][InlineData("0.002")]
    [InlineData("0.00001")][InlineData("0.00000035")][InlineData("-0.0000000000000000000000000001")]
    [InlineData("79228162514264337593543950336.0000000000000000000000000001")]
    public void CanonicalFiniteValuesRoundTripWithoutDecimal(string text) => Assert.Equal(text, ExactDecimal.Parse(text, Limits).ToString());

    [Theory]
    [InlineData("")][InlineData("-0")][InlineData("0.0")][InlineData("1.20")][InlineData("01.2")]
    [InlineData("+1")][InlineData(".1")][InlineData("1.")][InlineData("1..2")][InlineData("1e-28")]
    [InlineData("1,2")][InlineData(" 1.2")][InlineData("1.2 ")][InlineData("NaN")][InlineData("-Infinity")]
    [InlineData("۱.۲")][InlineData("1\u0000")]
    public void NoncanonicalFiniteValuesAreRejected(string text) => Assert.Throws<FormatException>(() => ExactDecimal.Parse(text, Limits));

    [Fact]
    public void CoefficientConstructionNormalizesExactlyAndLimitsPrecedeAllocation()
    {
        Assert.Equal(ExactDecimal.Parse("-1.2", Limits), ExactDecimal.FromCoefficient(-1200, 3, Limits));
        Assert.Equal(default, ExactDecimal.FromCoefficient(0, 28, Limits));
        Assert.Throws<ArgumentOutOfRangeException>(() => ExactDecimal.FromCoefficient(1, -1, Limits));
        Assert.Throws<ExactArithmeticLimitException>(() => ExactDecimal.FromCoefficient(1, 513, Limits));
        Assert.Throws<ExactArithmeticLimitException>(() => ExactDecimal.FromCoefficient(BigInteger.One << 5000, 0, Limits));
        Assert.Throws<ExactArithmeticLimitException>(() => CanonicalInteger.Parse(new string('9', 1025), Limits));
        Assert.Throws<ExactArithmeticLimitException>(() => ExactDecimal.Parse("0." + new string('0', 512) + "1", Limits));
        Assert.Throws<ArgumentOutOfRangeException>(() => new ExactInputLimits(0, 0));
        Assert.Throws<ArgumentOutOfRangeException>(() => new ExactInputLimits(10, 11));
        Assert.Throws<ArgumentNullException>(() => CanonicalInteger.Parse(null!, Limits));
    }

    [Fact]
    public void FixedUnitsRetainTinyAndBeyondDecimalValuesWithoutCompatibilityCasts()
    {
        var smallest = "0." + new string('0', 27) + "1";
        Assert.Equal(BigInteger.One, PriceUnits.ParseNominal(smallest, Limits).Value);
        Assert.Equal(BigInteger.One, QuantityUnits.ParseNominal(smallest, Limits).Value);
        Assert.Equal(smallest, new PriceUnits(1).ToNominalString());
        var delta = "0." + new string('0', 111) + "1";
        Assert.Equal(BigInteger.One, MoneyUnits.ParseNominal(delta, Limits).Value);
        Assert.Equal(delta, new MoneyUnits(1).ToNominalString());
        Assert.Equal("-" + delta, new MoneyUnits(-1).ToNominalString());
        var q = QuantityUnits.ParseNominal("1000", Limits) - new QuantityUnits(1);
        Assert.Equal("999." + new string('9', 28), q.ToNominalString());
        Assert.Equal(q, QuantityUnits.ParseNominal(q.ToNominalString(), Limits));
        Assert.Throws<ExactArithmeticLimitException>(() => PriceUnits.ParseNominal("0." + new string('0', 28) + "1", Limits));
        Assert.Throws<ExactArithmeticLimitException>(() => MoneyUnits.ParseNominal("0." + new string('0', 112) + "1", Limits));
        Assert.Equal(new MoneyUnits(15), (new MoneyUnits(8) + new MoneyUnits(2)) * 3 - new MoneyUnits(15));
        Assert.Equal(new PriceUnits(-5), -(new PriceUnits(2) + new PriceUnits(3)));
    }

    [Theory]
    [InlineData("en-US")][InlineData("fa-IR")]
    public void CanonicalCodecIsCultureIndependent(string culture)
    {
        var old = CultureInfo.CurrentCulture; var oldUi = CultureInfo.CurrentUICulture;
        try
        {
            CultureInfo.CurrentCulture = CultureInfo.CurrentUICulture = CultureInfo.GetCultureInfo(culture);
            var options = ExactJson.CreateOptions(Limits);
            var huge = -(BigInteger.One << 700) + 1;
            CheckRoundTrip(huge, options);
            CheckRoundTrip(new PriceUnits(huge), options);
            CheckRoundTrip(new QuantityUnits(huge), options);
            CheckRoundTrip(new MoneyUnits(huge), options);
            var rational = new Rational(-1, 3);
            const string json = "{\"numerator\":\"-1\",\"denominator\":\"3\"}";
            Assert.Equal(json, JsonSerializer.Serialize(rational, options));
            Assert.Equal(rational, JsonSerializer.Deserialize<Rational>(json, options));
            Assert.Equal("-1/3", rational.ToString());
            Assert.Equal("-0.00000035", PriceUnits.ParseNominal("-0.00000035", Limits).ToNominalString());
            Assert.Equal("{\"numerator\":\"0\",\"denominator\":\"1\"}", JsonSerializer.Serialize(default(Rational), options));
        }
        finally { CultureInfo.CurrentCulture = old; CultureInfo.CurrentUICulture = oldUi; }
    }

    private static void CheckRoundTrip<T>(T value, JsonSerializerOptions options)
    {
        var text = JsonSerializer.Serialize(value, options);
        Assert.StartsWith("\"-", text);
        Assert.Equal(value, JsonSerializer.Deserialize<T>(text, options));
    }

    [Theory]
    [InlineData("1")][InlineData("null")][InlineData("\"01\"")][InlineData("\"-0\"")]
    [InlineData("\"1.0\"")][InlineData("\"1e2\"")][InlineData("\"+1\"")]
    [InlineData("\"\\u0031\"")][InlineData("\"۱\"")]
    public void JsonComponentsRejectNoncanonicalStringsAndNumericTokens(string json)
    {
        var options = ExactJson.CreateOptions(Limits);
        Assert.Throws<JsonException>(() => JsonSerializer.Deserialize<MoneyUnits>(json, options));
        Assert.Throws<JsonException>(() => JsonSerializer.Deserialize<PriceUnits>(json, options));
        Assert.Throws<JsonException>(() => JsonSerializer.Deserialize<QuantityUnits>(json, options));
        Assert.Throws<JsonException>(() => JsonSerializer.Deserialize<BigInteger>(json, options));
    }

    [Theory]
    [InlineData("{\"numerator\":\"2\",\"denominator\":\"6\"}")]
    [InlineData("{\"numerator\":\"0\",\"denominator\":\"2\"}")]
    [InlineData("{\"numerator\":\"1\",\"denominator\":\"0\"}")]
    [InlineData("{\"numerator\":\"1\",\"denominator\":\"-3\"}")]
    [InlineData("{\"numerator\":1,\"denominator\":\"3\"}")]
    [InlineData("{\"denominator\":\"3\",\"numerator\":\"1\"}")]
    [InlineData("{\"numerator\":\"1\",\"denominator\":\"3\",\"denominator\":\"3\"}")]
    [InlineData("{\"numerator\":\"1\"}")]
    [InlineData("null")][InlineData("\"1/3\"")]
    public void JsonRatiosRejectUnreducedMalformedOrAmbiguousPairs(string json) =>
        Assert.Throws<JsonException>(() => JsonSerializer.Deserialize<Rational>(json, ExactJson.CreateOptions(Limits)));

    [Fact]
    public void CodecBoundsBothReadAndWriteAndSupportsSegmentedInput()
    {
        var options = ExactJson.CreateOptions(new(3, 3));
        Assert.Throws<JsonException>(() => JsonSerializer.Deserialize<MoneyUnits>("\"1234\"", options));
        Assert.Throws<JsonException>(() => JsonSerializer.Serialize(new MoneyUnits(1234), options));
        Assert.Throws<JsonException>(() => JsonSerializer.Serialize(new Rational(1, 1234), options));
        var first = new Segment(Encoding.UTF8.GetBytes("\"-1"));
        var second = first.Append(Encoding.UTF8.GetBytes("23\""));
        var reader = new Utf8JsonReader(new ReadOnlySequence<byte>(first, 0, second, second.Memory.Length));
        Assert.Equal(new MoneyUnits(-123), JsonSerializer.Deserialize<MoneyUnits>(ref reader, options));
    }

    private sealed class Segment : ReadOnlySequenceSegment<byte>
    {
        public Segment(ReadOnlyMemory<byte> memory) { Memory = memory; }
        public Segment Append(ReadOnlyMemory<byte> next)
        {
            var segment = new Segment(next) { RunningIndex = RunningIndex + Memory.Length };
            Next = segment; return segment;
        }
    }

    [Fact]
    public void SeededComponentAndNominalRoundTripsPreserveEveryUnit()
    {
        var random = new Random(27112026);
        for (var i = 0; i < 400; i++)
        {
            var bytes = new byte[80]; random.NextBytes(bytes);
            var units = new BigInteger(bytes);
            var money = new MoneyUnits(units);
            Assert.Equal(money, MoneyUnits.ParseUnits(money.ToString(), Limits));
            Assert.Equal(money, MoneyUnits.ParseNominal(money.ToNominalString(), Limits));
            var price = new PriceUnits(units);
            Assert.Equal(price, PriceUnits.ParseNominal(price.ToNominalString(), Limits));
            var quantity = new QuantityUnits(units);
            Assert.Equal(quantity, QuantityUnits.ParseNominal(quantity.ToNominalString(), Limits));
        }
    }
}
