using System.Numerics;
using TradeCore.Application.FinancialArithmetic;
using TradeCore.Application.FinancialArithmetic.Capacity;

namespace TradeCore.Infrastructure.Persistence.ExactNumerics;

/// <summary>Explicit, profile-pinned integral NUMERIC transport bounds. Component counts are
/// stored unchanged; scale 28/112 belongs to the unit type, never to a numeric typmod.</summary>
public sealed class ExactNumericPolicy
{
    public const string Format = "bigint-numeric-components-v1";
    // V1's verified provider ceiling, NOT a market precision or production admission default.
    // Larger profiles require separate provider verification before this limit can increase.
    public const int VerifiedMaximumBits = 65_536;
    public CapacityProfile Profile { get; }
    public int MaximumBits => Profile.Limits.IntegerBits;
    public int MaximumDigits { get; }
    private readonly CapacityLimits normalizationLimits;

    public ExactNumericPolicy(CapacityProfile profile)
    {
        ArgumentNullException.ThrowIfNull(profile);
        if (profile.Limits.IntegerBits > VerifiedMaximumBits)
            throw new ExactArithmeticLimitException("Capacity profile exceeds the verified numeric provider range.");
        Profile = profile;
        MaximumDigits = BoundedCanonical.DecimalDigitsUpperBound(MaximumBits);
        // The metered negative-magnitude marker conservatively charges signedBits+1.
        // Reserve that one scratch bit; stored operands remain capped at MaximumBits.
        // All GCD/operation/byte/work limits and rational component bounds stay pinned.
        normalizationLimits = profile.Limits with { IntegerBits = checked(MaximumBits + 1) };
    }

    /// <summary>Validate before provider formatting/binding; bounded negative magnitude is
    /// inspected only after the no-allocation signed-bit check. Returns the unchanged value.</summary>
    public BigInteger Validate(BigInteger value)
    {
        if (value.GetBitLength() > MaximumBits ||
            (value.Sign < 0 && BigInteger.Abs(value).GetBitLength() > MaximumBits))
            throw new ExactArithmeticLimitException("Integral numeric component exceeds its pinned bit limit.");
        return value;
    }

    public BigInteger ValidateNumerator(BigInteger value)
    {
        Validate(value);
        if (BigInteger.Abs(value).GetBitLength() > Profile.Limits.NumeratorBits)
            throw new ExactArithmeticLimitException("Rational numerator exceeds its pinned bit limit.");
        return value;
    }

    public BigInteger ValidateDenominator(BigInteger value)
    {
        Validate(value);
        if (value.Sign <= 0) throw new ArgumentException("Rational denominator must be positive.");
        if (value.GetBitLength() > Profile.Limits.DenominatorBits)
            throw new ExactArithmeticLimitException("Rational denominator exceeds its pinned bit limit.");
        return value;
    }

    public string FormatComponent(BigInteger value) => CanonicalInteger.Format(Validate(value));

    /// <summary>Strict canonical integral text only. Length is bounded before parsing.
    /// SQL integral values may have redundant fractional zeros on disk; the native reader
    /// verifies integrality. This textual API intentionally accepts only canonical components.</summary>
    public BigInteger ParseComponent(string value)
        => Validate(CanonicalInteger.Parse(value, new ExactInputLimits(MaximumDigits, 0)));

    /// <summary>Require the stored pair to already be normalized; never repair or approximate
    /// corrupt persisted ratios. GCD/division uses the retained profile's metered engine.</summary>
    public Rational ReadRational(BigInteger numerator, BigInteger denominator)
    {
        ValidateNumerator(numerator); ValidateDenominator(denominator);
        var normalized = new BoundedArithmetic(normalizationLimits).Normalize(numerator, denominator);
        if (normalized.Numerator != numerator || normalized.Denominator != denominator)
            throw new ArgumentException("Persisted rational components are not canonical.");
        return normalized;
    }
}
