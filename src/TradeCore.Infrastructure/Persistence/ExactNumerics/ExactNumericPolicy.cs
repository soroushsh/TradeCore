using System.Numerics;
using TradeCore.Application.FinancialArithmetic;
using TradeCore.Application.FinancialArithmetic.Capacity;

namespace TradeCore.Infrastructure.Persistence.ExactNumerics;

/// <summary>Profile-pinned exact component boundary. Every conversion requires an explicit
/// caller-owned operation budget; model caching never captures a mutable per-context meter.</summary>
public sealed class ExactNumericPolicy
{
    public const string Format = "bigint-numeric-components-v4";
    public const int VerifiedMaximumBits = 65_536;
    public CapacityProfile Profile { get; }
    public int MaximumBits => Profile.Limits.IntegerBits;
    public int MaximumDigits { get; }
    /// <summary>Explicit provider count cap, additionally bounded by the retained profile.
    /// Zero disables collection conversion; no permissive default is supplied.</summary>
    public int MaximumArrayElements { get; }
    private readonly CapacityLimits normalizationLimits;

    public ExactNumericPolicy(CapacityProfile profile) : this(profile, 0) { }

    public ExactNumericPolicy(CapacityProfile profile, int maximumArrayElements)
    {
        ArgumentNullException.ThrowIfNull(profile);
        if (profile.Limits.IntegerBits > VerifiedMaximumBits)
            throw new ExactArithmeticLimitException("Capacity profile exceeds the verified numeric provider range.");
        Profile = profile;
        if (maximumArrayElements < 0 || maximumArrayElements > Array.MaxLength || maximumArrayElements > profile.Limits.AllocationSteps)
            throw new ArgumentOutOfRangeException(nameof(maximumArrayElements));
        MaximumArrayElements = maximumArrayElements;
        MaximumDigits = BoundedCanonical.DecimalDigitsUpperBound(MaximumBits);
        normalizationLimits = profile.Limits with { IntegerBits = checked(MaximumBits + 1) };
    }

    public ExactProviderOperation BeginOperation(CapacityOperationBudget budget) => ExactProviderOperation.Begin(this, budget);

    private int CheckBits(BigInteger value, int limit)
    {
        var bits = value.GetBitLength();
        if (bits > limit || (value.Sign < 0 && BigInteger.Abs(value).GetBitLength() > limit))
            throw new ExactArithmeticLimitException("Integral numeric component exceeds its pinned bit limit.");
        return checked((int)(value.Sign < 0 ? BigInteger.Abs(value).GetBitLength() : bits));
    }

    /// <summary>Validate/charge immutable component inspection. The operation's profile must
    /// match even when an EF model reuses another policy instance with the same profile hash.</summary>
    public BigInteger Validate(BigInteger value)
    {
        var operation = ExactProviderOperation.Require(this);
        var bits = CheckBits(value, MaximumBits);
        operation.Reserve(ExactProviderCosts.Component(bits, Profile.Limits));
        return value;
    }

    public BigInteger ValidateNumerator(BigInteger value)
    {
        Validate(value); _ = CheckBits(value, Profile.Limits.NumeratorBits); return value;
    }

    public BigInteger ValidateDenominator(BigInteger value)
    {
        Validate(value);
        if (value.Sign <= 0) throw new ArgumentException("Rational denominator must be positive.");
        _ = CheckBits(value, Profile.Limits.DenominatorBits); return value;
    }

    /// <summary>Check cheap lower bounds before any formatting/power allocation. Reserve a
    /// conservative codec envelope, then determine exact decimal length without formatting.</summary>
    public string FormatComponent(BigInteger value)
    {
        var length = PrepareFormat(value);
        ExactProviderOperation.Require(this).Reserve(new(0, 0, 1, 0, 0, 0, 0, length));
        return CanonicalInteger.Format(value);
    }

    // Container codecs preflight their complete framing before any component is formatted.
    internal int PrepareFormat(BigInteger value)
    {
        var operation = ExactProviderOperation.Require(this);
        var bits = CheckBits(value, MaximumBits);
        var sign = value.Sign < 0 ? 1 : 0;
        var minimum = bits == 0 ? 1 : checked((int)(((long)(bits - 1) * 30102) / 100000 + 1));
        CheckOutputLowerBound((long)minimum + sign);
        var upper = checked(BoundedCanonical.DecimalDigitsUpperBound(bits) + sign);
        // Cost first. Output quota is checked on the exact length below; no rounded value is returned.
        operation.Reserve(ExactProviderCosts.Codec(bits + 4, 0, 0, Profile.Limits) with
        { EstimatedBytes = checked(ExactProviderCosts.Codec(bits + 4, 0, 0, Profile.Limits).EstimatedBytes + 64L * upper * Profile.Limits.AllocationSafetyFactor) });
        var digits = BoundedCanonical.DecimalDigitsUpperBound(bits);
        if (digits > 1 && BigInteger.Abs(value) < BigInteger.Pow(10, digits - 1)) digits--;
        var length = checked(digits + sign);
        return length;
    }

    internal int MinimumComponentLength(BigInteger value)
    {
        _=ExactProviderOperation.Require(this);var bits=CheckBits(value,MaximumBits);
        return checked((bits==0?1:(int)(((long)(bits-1)*30102)/100000+1))+(value.Sign<0?1:0));
    }
    internal void CheckOutputLowerBound(long bytes)
    {
        var op=ExactProviderOperation.Require(this);
        if(bytes>Profile.Limits.OutputBytes-op.Budget.Usage.OutputBytes)throw new CapacityExceededException("output-bytes");
    }

    public BigInteger ParseComponent(string value)
        => ParseComponent(value, true);

    internal BigInteger ParseComponent(string value, bool chargeInput)
    {
        var operation = ExactProviderOperation.Require(this);
        ArgumentNullException.ThrowIfNull(value);
        if (value.Length > Profile.Limits.InputBytes) throw new CapacityExceededException("input-bytes");
        var digits = value.Length - (value.StartsWith('-') ? 1 : 0);
        if (digits > MaximumDigits) throw new ExactArithmeticLimitException("Integer input exceeds its digit budget.");
        // A maximum-length decimal can exceed the component cap by a few bits. Account for
        // that parse scratch before parsing, then reject the unsupported magnitude exactly.
        var parseBits = checked((int)Math.Min(MaximumBits + 4L, 4L * Math.Max(1, digits)));
        if(chargeInput)_=ExactProviderEncoding.Measure(value,this,false);
        operation.Reserve(ExactProviderCosts.Codec(parseBits, 0, 0, Profile.Limits));
        return Validate(CanonicalInteger.Parse(value, new ExactInputLimits(MaximumDigits, 0)));
    }

    /// <summary>Prepay the entire Euclidean upper envelope into the shared operation arena.
    /// The local primitive trace then cannot reset the operation's work/GCD/byte allowances.</summary>
    public Rational ReadRational(BigInteger numerator, BigInteger denominator)
    {
        var operation = ExactProviderOperation.Require(this);
        ValidateNumerator(numerator); ValidateDenominator(denominator);
        if (numerator.IsZero && denominator != BigInteger.One)
            throw new ArgumentException("Persisted rational components are not canonical.");
        var bits = checked(Math.Max(CheckBits(numerator, MaximumBits), CheckBits(denominator, MaximumBits)) + 1);
        operation.Reserve(ExactProviderCosts.Normalize(bits, Profile.Limits));
        var normalized = new BoundedArithmetic(normalizationLimits).Normalize(numerator, denominator);
        if (normalized.Numerator != numerator || normalized.Denominator != denominator)
            throw new ArgumentException("Persisted rational components are not canonical.");
        return normalized;
    }

    internal void BeforeNativeWrite(BigInteger value)
    {
        Validate(value);
        ExactProviderOperation.Require(this).Reserve(ExactProviderCosts.Native(CheckBits(value, MaximumBits), Profile.Limits));
    }

    internal void BeforeNativeRead()
        => ExactProviderOperation.Require(this).Reserve(ExactProviderCosts.Native(ExactProviderCosts.NativeReceiveBits, Profile.Limits));
}
