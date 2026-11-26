using System.Globalization;
using System.Numerics;

namespace TradeCore.Application.FinancialArithmetic;

/// <summary>Explicit ingress limits, not a settlement capacity certificate or production default.
/// MaxDigits counts all ASCII digits, including fractional zero padding.</summary>
public sealed class ExactInputLimits
{
    public int MaxDigits { get; }
    public int MaxScale { get; }

    public ExactInputLimits(int maxDigits, int maxScale)
    {
        ArgumentOutOfRangeException.ThrowIfNegativeOrZero(maxDigits);
        ArgumentOutOfRangeException.ThrowIfNegative(maxScale);
        if (maxScale > maxDigits) throw new ArgumentOutOfRangeException(nameof(maxScale));
        MaxDigits = maxDigits;
        MaxScale = maxScale;
    }
}

/// <summary>An explicit input/work limit was exceeded. No rounded result is returned.</summary>
public sealed class ExactArithmeticLimitException(string message) : ArithmeticException(message);

/// <summary>Canonical ASCII base-ten components. No whitespace, exponent, plus sign,
/// leading zeroes, negative zero, culture-specific digits or implicit numeric conversion.</summary>
public static class CanonicalInteger
{
    public static string Format(BigInteger value) => value.ToString(CultureInfo.InvariantCulture);

    public static BigInteger Parse(string text, ExactInputLimits limits)
    {
        ArgumentNullException.ThrowIfNull(text);
        return Parse(text.AsSpan(), limits);
    }

    public static BigInteger Parse(ReadOnlySpan<char> text, ExactInputLimits limits)
    {
        ArgumentNullException.ThrowIfNull(limits);
        if (text.IsEmpty) throw new FormatException("An integer component is required.");
        var negative = text[0] == '-';
        var digits = negative ? text[1..] : text;
        if (digits.Length > limits.MaxDigits) throw new ExactArithmeticLimitException("Integer input exceeds its digit budget.");
        if (digits.IsEmpty || (digits.Length > 1 && digits[0] == '0') || (negative && digits.SequenceEqual("0")))
            throw new FormatException("Noncanonical integer component.");
        foreach (var c in digits)
            if (c is < '0' or > '9') throw new FormatException("Only ASCII integer digits are accepted.");
        return BigInteger.Parse(text, NumberStyles.AllowLeadingSign, CultureInfo.InvariantCulture);
    }
}

/// <summary>Normalized finite base-ten value coefficient*10^-scale. This is an exact
/// parsing/formatting boundary, not a replacement for rational division.</summary>
public readonly record struct ExactDecimal
{
    public BigInteger Coefficient { get; }
    public int Scale { get; }

    private ExactDecimal(BigInteger coefficient, int scale)
    {
        if (coefficient.IsZero) { Coefficient = BigInteger.Zero; Scale = 0; return; }
        while (scale > 0)
        {
            var quotient = BigInteger.DivRem(coefficient, 10, out var remainder);
            if (!remainder.IsZero) break;
            coefficient = quotient;
            scale--;
        }
        Coefficient = coefficient;
        Scale = scale;
    }

    /// <summary>Accepts explicit coefficient/scale after checking the caller's resource limits.
    /// Redundant zeroes normalize exactly; no nonzero digits are discarded.</summary>
    public static ExactDecimal FromCoefficient(BigInteger coefficient, int scale, ExactInputLimits limits)
    {
        ArgumentNullException.ThrowIfNull(limits);
        ArgumentOutOfRangeException.ThrowIfNegative(scale);
        if (scale > limits.MaxScale) throw new ExactArithmeticLimitException("Scale exceeds its input budget.");
        // Bound before formatting a potentially large integer.
        if (BigInteger.Abs(coefficient).GetBitLength() > (long)limits.MaxDigits * 4)
            throw new ExactArithmeticLimitException("Coefficient exceeds its input budget.");
        if (CanonicalInteger.Format(BigInteger.Abs(coefficient)).Length > limits.MaxDigits)
            throw new ExactArithmeticLimitException("Coefficient exceeds its input budget.");
        return new(coefficient, scale);
    }

    /// <summary>Parses a canonical plain decimal. Exponents and redundant trailing fractional
    /// zeroes are rejected rather than normalized silently at the wire boundary.</summary>
    public static ExactDecimal Parse(string text, ExactInputLimits limits)
    {
        ArgumentNullException.ThrowIfNull(text);
        ArgumentNullException.ThrowIfNull(limits);
        if ((long)text.Length > (long)limits.MaxDigits + 2)
            throw new ExactArithmeticLimitException("Decimal input exceeds its digit budget.");
        var body = text.AsSpan();
        var negative = !body.IsEmpty && body[0] == '-';
        if (negative) body = body[1..];
        var point = body.IndexOf('.');
        var whole = point < 0 ? body : body[..point];
        var fraction = point < 0 ? ReadOnlySpan<char>.Empty : body[(point + 1)..];
        if (whole.IsEmpty || (whole.Length > 1 && whole[0] == '0') ||
            (point >= 0 && (fraction.IsEmpty || fraction[^1] == '0')))
            throw new FormatException("Noncanonical decimal input.");
        if ((long)whole.Length + fraction.Length > limits.MaxDigits || fraction.Length > limits.MaxScale)
            throw new ExactArithmeticLimitException("Decimal input exceeds its digit/scale budget.");
        foreach (var c in whole) if (c is < '0' or > '9') throw new FormatException("Only ASCII decimal digits are accepted.");
        foreach (var c in fraction) if (c is < '0' or > '9') throw new FormatException("Only ASCII decimal digits are accepted.");
        var coefficient = BigInteger.Parse(whole, NumberStyles.None, CultureInfo.InvariantCulture);
        if (!fraction.IsEmpty)
            coefficient = coefficient * BigInteger.Pow(10, fraction.Length) + BigInteger.Parse(fraction, NumberStyles.None, CultureInfo.InvariantCulture);
        if (negative)
        {
            if (coefficient.IsZero) throw new FormatException("Negative zero is noncanonical.");
            coefficient = -coefficient;
        }
        return new(coefficient, fraction.Length);
    }

    /// <summary>Scales exactly to fixed units; unsupported finer precision is rejected.</summary>
    internal BigInteger ToUnitsExact(int targetScale)
    {
        ArgumentOutOfRangeException.ThrowIfNegative(targetScale);
        if (Scale > targetScale) throw new ExactArithmeticLimitException("Value is finer than the target unit.");
        return Coefficient * BigInteger.Pow(10, targetScale - Scale);
    }

    /// <summary>Exact nominal ratio, including finite values finer than a book unit.</summary>
    public Rational ToRational() => new(Coefficient, BigInteger.Pow(10, Scale));

    /// <summary>Formats a fixed component without decimal/floating-point conversions.</summary>
    internal static string FormatUnits(BigInteger units, int scale)
    {
        if (units.IsZero) return "0";
        var digits = CanonicalInteger.Format(BigInteger.Abs(units));
        string body;
        if (scale == 0) body = digits;
        else
        {
            body = digits.Length > scale ? digits.Insert(digits.Length - scale, ".")
                : "0." + new string('0', scale - digits.Length) + digits;
            body = body.TrimEnd('0').TrimEnd('.');
        }
        return units.Sign < 0 ? "-" + body : body;
    }

    public override string ToString() => FormatUnits(Coefficient, Scale);
}
