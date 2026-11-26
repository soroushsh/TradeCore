using System.Numerics;

namespace TradeCore.Exchange.Paper;

// Financial results stay decimal. Integer coefficients only detect silent precision loss.
internal static class PaperExactDecimal
{
    public static decimal Multiply(decimal left, decimal right)
    {
        var result = left * right;
        var (a, sa) = Parts(left);
        var (b, sb) = Parts(right);
        RequireExact(a * b, sa + sb, result);
        return result;
    }

    public static decimal Add(decimal left, decimal right)
    {
        var result = left + right;
        var (a, sa) = Parts(left);
        var (b, sb) = Parts(right);
        var scale = Math.Max(sa, sb);
        RequireExact(a * BigInteger.Pow(10, scale - sa) + b * BigInteger.Pow(10, scale - sb), scale, result);
        return result;
    }

    private static (BigInteger Coefficient, int Scale) Parts(decimal value)
    {
        var bits = decimal.GetBits(value);
        var coefficient = (BigInteger)(uint)bits[0] | ((BigInteger)(uint)bits[1] << 32) | ((BigInteger)(uint)bits[2] << 64);
        return ((bits[3] & int.MinValue) != 0 ? -coefficient : coefficient, (bits[3] >> 16) & 0xff);
    }

    private static void RequireExact(BigInteger coefficient, int scale, decimal result)
    {
        var (actual, actualScale) = Parts(result);
        if (coefficient * BigInteger.Pow(10, actualScale) != actual * BigInteger.Pow(10, scale))
            throw new ArithmeticException("Paper calculation exceeds exact decimal precision.");
    }
}
