using System.Numerics;

namespace TradeCore.Application.FinancialArithmetic;

/// <summary>Exact GCD-normalized ratio. Denominator is positive; zero, including default,
/// is 0/1. No finite-precision quotient or implicit compatibility conversion exists.</summary>
public readonly struct Rational : IEquatable<Rational>, IComparable<Rational>
{
    private readonly BigInteger denominator;
    public BigInteger Numerator { get; }
    public BigInteger Denominator => denominator.IsZero ? BigInteger.One : denominator;

    public Rational(BigInteger integer) : this(integer, BigInteger.One) { }

    public Rational(BigInteger numerator, BigInteger denominator)
    {
        if (denominator.IsZero) throw new DivideByZeroException();
        if (numerator.IsZero) { Numerator = BigInteger.Zero; this.denominator = BigInteger.One; return; }
        if (denominator.Sign < 0) { numerator = -numerator; denominator = -denominator; }
        var gcd = BigInteger.GreatestCommonDivisor(BigInteger.Abs(numerator), denominator);
        Numerator = numerator / gcd;
        this.denominator = denominator / gcd;
    }

    public BigInteger Floor() => ExactInteger.FloorDivide(Numerator, Denominator);
    public BigInteger Ceiling() => ExactInteger.CeilingDivide(Numerator, Denominator);

    public static Rational operator +(Rational a, Rational b)
    {
        var gcd = BigInteger.GreatestCommonDivisor(a.Denominator, b.Denominator);
        return new(a.Numerator * (b.Denominator / gcd) + b.Numerator * (a.Denominator / gcd),
            a.Denominator * (b.Denominator / gcd));
    }
    public static Rational operator -(Rational a) => new(-a.Numerator, a.Denominator);
    public static Rational operator -(Rational a, Rational b) => a + -b;
    public static Rational operator *(Rational a, Rational b)
    {
        var g1 = BigInteger.GreatestCommonDivisor(BigInteger.Abs(a.Numerator), b.Denominator);
        var g2 = BigInteger.GreatestCommonDivisor(BigInteger.Abs(b.Numerator), a.Denominator);
        return new((a.Numerator / g1) * (b.Numerator / g2), (a.Denominator / g2) * (b.Denominator / g1));
    }
    public static Rational operator /(Rational a, Rational b)
    {
        if (b.Numerator.IsZero) throw new DivideByZeroException();
        return a * new Rational(b.Denominator, b.Numerator);
    }
    public static Rational operator *(Rational a, BigInteger b) => a * new Rational(b);
    public static Rational operator /(Rational a, BigInteger b) => a / new Rational(b);

    public int CompareTo(Rational other)
    {
        var gcd = BigInteger.GreatestCommonDivisor(Denominator, other.Denominator);
        return (Numerator * (other.Denominator / gcd)).CompareTo(other.Numerator * (Denominator / gcd));
    }
    public bool Equals(Rational other) => Numerator == other.Numerator && Denominator == other.Denominator;
    public override bool Equals(object? obj) => obj is Rational other && Equals(other);
    public override int GetHashCode() => HashCode.Combine(Numerator, Denominator);
    public static bool operator ==(Rational a, Rational b) => a.Equals(b);
    public static bool operator !=(Rational a, Rational b) => !a.Equals(b);
    public static bool operator <(Rational a, Rational b) => a.CompareTo(b) < 0;
    public static bool operator >(Rational a, Rational b) => a.CompareTo(b) > 0;
    public static bool operator <=(Rational a, Rational b) => a.CompareTo(b) <= 0;
    public static bool operator >=(Rational a, Rational b) => a.CompareTo(b) >= 0;

    public override string ToString() => CanonicalInteger.Format(Numerator) + "/" + CanonicalInteger.Format(Denominator);

    /// <summary>Canonical n/d grammar; even mathematically equivalent unreduced pairs are rejected.</summary>
    public static Rational Parse(string text, ExactInputLimits limits)
    {
        ArgumentNullException.ThrowIfNull(text); ArgumentNullException.ThrowIfNull(limits);
        if ((long)text.Length > 2L * limits.MaxDigits + 2)
            throw new ExactArithmeticLimitException("Ratio exceeds its input budget.");
        var slash = text.IndexOf('/');
        if (slash <= 0 || slash != text.LastIndexOf('/')) throw new FormatException("A canonical n/d pair is required.");
        return FromCanonicalComponents(CanonicalInteger.Parse(text.AsSpan(0, slash), limits),
            CanonicalInteger.Parse(text.AsSpan(slash + 1), limits));
    }

    internal static Rational FromCanonicalComponents(BigInteger numerator, BigInteger denominator)
    {
        if (denominator.Sign <= 0 || BigInteger.GreatestCommonDivisor(BigInteger.Abs(numerator), denominator) != BigInteger.One)
            throw new FormatException("A positive, reduced denominator is required.");
        return new(numerator, denominator);
    }

    // Capacity engine only: its metered Euclid has already proved these invariants.
    // Avoid an additional, unmetered normalization. No public conversion is introduced.
    internal static Rational FromMeteredNormalization(BigInteger numerator, BigInteger denominator)
        => new(numerator, denominator, normalized: true);

    private Rational(BigInteger numerator, BigInteger denominator, bool normalized)
    { Numerator = numerator; this.denominator = denominator; }
}
