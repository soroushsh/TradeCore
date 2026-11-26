using System.Numerics;

namespace TradeCore.Application.FinancialArithmetic;

/// <summary>Exact signed price component at scale 28. Market positivity is validated separately.
/// ToString serializes units; ToNominalString formats price without rounding.</summary>
public readonly record struct PriceUnits(BigInteger Value)
{
    public const int Scale = 28;
    public static PriceUnits ParseUnits(string text, ExactInputLimits limits) => new(CanonicalInteger.Parse(text, limits));
    public static PriceUnits ParseNominal(string text, ExactInputLimits limits) => new(ExactDecimal.Parse(text, limits).ToUnitsExact(Scale));
    public string ToNominalString() => ExactDecimal.FormatUnits(Value, Scale);
    public override string ToString() => CanonicalInteger.Format(Value);
    public static PriceUnits operator +(PriceUnits a, PriceUnits b) => new(a.Value + b.Value);
    public static PriceUnits operator -(PriceUnits a, PriceUnits b) => new(a.Value - b.Value);
    public static PriceUnits operator -(PriceUnits a) => new(-a.Value);
    public PriceUnits RoundDown(PriceUnits tick) => new(ExactInteger.AlignDown(Value, tick.Value));
    public PriceUnits RoundUp(PriceUnits tick) => new(ExactInteger.AlignUp(Value, tick.Value));
    public bool IsAligned(PriceUnits tick) => ExactInteger.IsAligned(Value, tick.Value);
}

/// <summary>Exact signed quantity component at scale 28; no price/money compatibility cast.</summary>
public readonly record struct QuantityUnits(BigInteger Value)
{
    public const int Scale = 28;
    public static QuantityUnits ParseUnits(string text, ExactInputLimits limits) => new(CanonicalInteger.Parse(text, limits));
    public static QuantityUnits ParseNominal(string text, ExactInputLimits limits) => new(ExactDecimal.Parse(text, limits).ToUnitsExact(Scale));
    public string ToNominalString() => ExactDecimal.FormatUnits(Value, Scale);
    public override string ToString() => CanonicalInteger.Format(Value);
    public static QuantityUnits operator +(QuantityUnits a, QuantityUnits b) => new(a.Value + b.Value);
    public static QuantityUnits operator -(QuantityUnits a, QuantityUnits b) => new(a.Value - b.Value);
    public static QuantityUnits operator -(QuantityUnits a) => new(-a.Value);
    public QuantityUnits RoundDown(QuantityUnits step) => new(ExactInteger.AlignDown(Value, step.Value));
    public bool IsAligned(QuantityUnits step) => ExactInteger.IsAligned(Value, step.Value);
}

/// <summary>Exact signed USDT book-unit component at scale 112. One unit is 10^-112,
/// not an exchange tick or permission to quantize a rational entitlement.</summary>
public readonly record struct MoneyUnits(BigInteger Value)
{
    public const int Scale = 112;
    public static MoneyUnits ParseUnits(string text, ExactInputLimits limits) => new(CanonicalInteger.Parse(text, limits));
    public static MoneyUnits ParseNominal(string text, ExactInputLimits limits) => new(ExactDecimal.Parse(text, limits).ToUnitsExact(Scale));
    public string ToNominalString() => ExactDecimal.FormatUnits(Value, Scale);
    public override string ToString() => CanonicalInteger.Format(Value);
    public static MoneyUnits operator +(MoneyUnits a, MoneyUnits b) => new(a.Value + b.Value);
    public static MoneyUnits operator -(MoneyUnits a, MoneyUnits b) => new(a.Value - b.Value);
    public static MoneyUnits operator -(MoneyUnits a) => new(-a.Value);
    public static MoneyUnits operator *(MoneyUnits a, BigInteger count) => new(a.Value * count);
}
