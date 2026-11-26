using System.Globalization;
using System.Numerics;

namespace TradeCore.Application.Precision;

/// <summary>Exact representation checks; no database, display or instrument scale is assumed.</summary>
public static class DecimalPrecision
{
    internal static (BigInteger Coefficient, int Scale) Parts(decimal value)
    {
        var bits = decimal.GetBits(value);
        var coefficient = (BigInteger)(uint)bits[0] | ((BigInteger)(uint)bits[1] << 32) | ((BigInteger)(uint)bits[2] << 64);
        return ((bits[3] & int.MinValue) != 0 ? -coefficient : coefficient, (bits[3] >> 16) & 0xff);
    }

    public static decimal AddExact(decimal left, decimal right)
    {
        var result = left + right;
        var (a, sa) = Parts(left); var (b, sb) = Parts(right);
        var scale = Math.Max(sa, sb);
        if (!EqualsValue(a * BigInteger.Pow(10, scale - sa) + b * BigInteger.Pow(10, scale - sb), scale, result))
            throw new OverflowException("Financial addition is not exactly representable.");
        return result;
    }

    private static bool EqualsValue(BigInteger coefficient, int scale, decimal value)
    {
        var (actual, actualScale) = Parts(value);
        var common = Math.Max(scale, actualScale);
        return coefficient * BigInteger.Pow(10, common - scale) == actual * BigInteger.Pow(10, common - actualScale);
    }

    // Bound lexical work, not numeric precision. Strings use canonical invariant syntax;
    // JSON numeric tokens may additionally use exponent notation. Never parse through double.
    public static bool TryParseExact(string? text, out decimal value, bool allowExponent = false)
    {
        value = 0m;
        if (string.IsNullOrEmpty(text) || text.Length > 256) return false;
        var span = text.AsSpan();
        var i = span[0] is '+' or '-' ? 1 : 0;
        var negative = span[0] == '-';
        var coefficient = BigInteger.Zero; var fractional = 0; var digits = 0; var point = false;
        while (i < span.Length && span[i] is not ('e' or 'E'))
        {
            if (span[i] == '.' && !point) { point = true; i++; continue; }
            if (span[i] is < '0' or > '9') return false;
            coefficient = coefficient * 10 + (span[i++] - '0');
            digits++; if (point) fractional++;
        }
        if (digits == 0) return false;
        var exponent = 0;
        if (i < span.Length && (!allowExponent || !int.TryParse(span[(i + 1)..], NumberStyles.AllowLeadingSign,
                CultureInfo.InvariantCulture, out exponent) || exponent is < -1000 or > 1000)) return false;
        var style = NumberStyles.AllowLeadingSign | NumberStyles.AllowDecimalPoint |
            (allowExponent ? NumberStyles.AllowExponent : NumberStyles.None);
        if (!decimal.TryParse(text, style, CultureInfo.InvariantCulture, out var parsed) ||
            !EqualsValue(negative ? -coefficient : coefficient, fractional - exponent, parsed)) return false;
        value = parsed;
        return true;
    }
}

/// <summary>Explicit PostgreSQL numeric typmod, independent of calculation/display/tick policies.</summary>
public sealed record NumericStoragePolicy
{
    public int? Precision { get; }
    public int? Scale { get; }

    public NumericStoragePolicy(int? precision, int? scale)
    {
        if (precision is null ? scale is not null : precision is < 1 or > 1000 || scale is null or < -1000 or > 1000)
            throw new ArgumentException("Unsupported numeric column definition.");
        Precision = precision; Scale = scale;
    }

    public bool CanStoreExactly(decimal value)
    {
        if (Precision is null) return true; // Unconstrained numeric stores every finite .NET decimal exactly.
        var (coefficient, sourceScale) = DecimalPrecision.Parts(value);
        var shift = Scale!.Value - sourceScale;
        if (shift >= 0) coefficient *= BigInteger.Pow(10, shift);
        else
        {
            coefficient = BigInteger.DivRem(coefficient, BigInteger.Pow(10, -shift), out var remainder);
            if (!remainder.IsZero) return false;
        }
        return BigInteger.Abs(coefficient) < BigInteger.Pow(10, Precision.Value);
    }
}
