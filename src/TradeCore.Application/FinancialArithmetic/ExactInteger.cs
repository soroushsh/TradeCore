using System.Numerics;

namespace TradeCore.Application.FinancialArithmetic;

/// <summary>Exact integer quotient, alignment and optional explicit work-budget primitives.
/// BigInteger operators are otherwise unbounded; these checks are not admission policy.</summary>
public static class ExactInteger
{
    public static BigInteger FloorDivide(BigInteger numerator, BigInteger denominator)
    {
        if (denominator.IsZero) throw new DivideByZeroException();
        if (denominator.Sign < 0) { numerator = -numerator; denominator = -denominator; }
        var quotient = BigInteger.DivRem(numerator, denominator, out var remainder);
        return remainder.Sign < 0 ? quotient - 1 : quotient;
    }

    public static BigInteger CeilingDivide(BigInteger numerator, BigInteger denominator)
    {
        if (denominator.IsZero) throw new DivideByZeroException();
        if (denominator.Sign < 0) { numerator = -numerator; denominator = -denominator; }
        var quotient = BigInteger.DivRem(numerator, denominator, out var remainder);
        return remainder.Sign > 0 ? quotient + 1 : quotient;
    }

    public static BigInteger AlignDown(BigInteger value, BigInteger positiveStep)
    {
        if (positiveStep.Sign <= 0) throw new ArgumentOutOfRangeException(nameof(positiveStep));
        return FloorDivide(value, positiveStep) * positiveStep;
    }

    public static BigInteger AlignUp(BigInteger value, BigInteger positiveStep)
    {
        if (positiveStep.Sign <= 0) throw new ArgumentOutOfRangeException(nameof(positiveStep));
        return CeilingDivide(value, positiveStep) * positiveStep;
    }

    public static bool IsAligned(BigInteger value, BigInteger positiveStep)
    {
        if (positiveStep.Sign <= 0) throw new ArgumentOutOfRangeException(nameof(positiveStep));
        return (value % positiveStep).IsZero;
    }

    public static void RequireBitLength(BigInteger value, int maxBits)
    {
        ArgumentOutOfRangeException.ThrowIfNegativeOrZero(maxBits);
        if (BigInteger.Abs(value).GetBitLength() > maxBits)
            throw new ExactArithmeticLimitException("Integer exceeds the explicit bit budget.");
    }

    public static BigInteger AddWithinBudget(BigInteger left, BigInteger right, int maxBits)
    {
        RequireBitLength(left, maxBits); RequireBitLength(right, maxBits);
        var result = left + right; // At most one extra bit, then reject exactly.
        RequireBitLength(result, maxBits);
        return result;
    }

    public static BigInteger MultiplyWithinBudget(BigInteger left, BigInteger right, int maxBits)
    {
        RequireBitLength(left, maxBits); RequireBitLength(right, maxBits);
        if (!left.IsZero && !right.IsZero &&
            BigInteger.Abs(left).GetBitLength() + BigInteger.Abs(right).GetBitLength() - 1 > maxBits)
            throw new ExactArithmeticLimitException("Product exceeds the explicit bit budget.");
        var result = left * right; // Ambiguous boundary requires at most one extra bit.
        RequireBitLength(result, maxBits);
        return result;
    }
}
