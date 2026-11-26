using System.Collections.ObjectModel;
using System.Numerics;

namespace TradeCore.Application.FinancialArithmetic.Capacity;

/// <summary>Value-free trace entry. Counts and upper sizes are charged BEFORE each primitive.</summary>
public sealed record ArithmeticTraceEntry(string Operation, int UpperBits, long Operations,
    long GcdSteps, long EstimatedBytes, long WorkUnits);

public sealed record MeteredAnchor(AllocationSide Side, QuantityUnits Quantity, Rational Cost, Rational Gross);
public sealed record MeteredAllocation(QuantityUnits Remaining, Rational Cost, Rational Gross);
public sealed record MeteredResidual(MoneyUnits Posted, Rational Residual);

/// <summary>Single-use bounded expression context. Each primitive fails before its modeled
/// allocation/work. The conservative arena estimate includes trace storage and scratch.
/// No clock-based cancellation or approximate arithmetic is used.</summary>
public sealed class BoundedArithmetic
{
    private readonly CapacityLimits limits;
    private readonly CapacityOperationBudget? operationBudget;
    private readonly List<ArithmeticTraceEntry> trace;
    private long operations, gcdSteps, estimatedBytes, workUnits;
    private int maximumIntermediateBits, maximumRationalBits;
    public ReadOnlyCollection<ArithmeticTraceEntry> Trace => trace.AsReadOnly();
    public ResourceRequirements Usage => new(maximumRationalBits, maximumIntermediateBits,
        operations, gcdSteps, estimatedBytes, workUnits, 0, 0);
    public BoundedArithmetic(CapacityProfile profile) : this(
        (profile ?? throw new ArgumentNullException(nameof(profile))).Limits) { }
    /// <summary>Standalone primitive-only context. Does not construct or authorize a profile.</summary>
    public BoundedArithmetic(CapacityLimits limits)
    {
        ArgumentNullException.ThrowIfNull(limits);
        limits.Validate();
        this.limits = limits;
        trace = [];
    }
    internal BoundedArithmetic(CapacityProfile profile, CapacityOperationBudget budget) : this(profile)
        => operationBudget = budget;
    internal int MeasureBits(BigInteger value) => Bits(value);

    private int Bits(BigInteger n)
    {
        // Negative magnitude can allocate a same-sized value; reject its signed bit bound first.
        var signedBits = n.GetBitLength();
        if (signedBits > limits.IntegerBits) throw new CapacityExceededException("integer-bits");
        var b = checked((int)signedBits);
        if (n.Sign < 0)
        {
            // GetByteCount gives a no-allocation upper bound, but power-of-two correction
            // needs one magnitude negation. Charge that work first.
            Charge("magnitude", checked(b + 1));
            b = checked((int)BigInteger.Abs(n).GetBitLength());
        }
        if (b > limits.IntegerBits) throw new CapacityExceededException("integer-bits");
        return b;
    }

    private void Charge(string operation, int upperBits, bool gcd = false)
    {
        if (upperBits > limits.IntegerBits) throw new CapacityExceededException("integer-bits");
        var nextOps = checked(operations + 1);
        var nextGcd = checked(gcdSteps + (gcd ? 1 : 0));
        var bytes = checked(estimatedBytes + ResourceProof.NodeBytes(upperBits, limits.AllocationSafetyFactor));
        var work = checked(workUnits + ResourceProof.NodeWork(upperBits, limits.WorkSafetyFactor));
        if (nextOps > limits.Operations) throw new CapacityExceededException("operations");
        if (nextGcd > limits.GcdSteps) throw new CapacityExceededException("gcd-steps");
        if (bytes > limits.EstimatedBytes) throw new CapacityExceededException("estimated-bytes");
        if (work > limits.WorkUnits) throw new CapacityExceededException("work-units");
        operationBudget?.Charge(new(0, upperBits, 1, gcd ? 1 : 0,
            bytes - estimatedBytes, work - workUnits, 0, 0));
        operations = nextOps; gcdSteps = nextGcd; estimatedBytes = bytes; workUnits = work;
        maximumIntermediateBits = Math.Max(maximumIntermediateBits, upperBits);
        trace.Add(new(operation, upperBits, operations, gcdSteps, estimatedBytes, workUnits));
    }

    public BigInteger Add(BigInteger a, BigInteger b)
    {
        var bits = Math.Max(Bits(a), Bits(b));
        if (a.Sign != 0 && a.Sign == b.Sign) bits = checked(bits + 1);
        Charge("add", bits); return a + b;
    }
    public BigInteger Subtract(BigInteger a, BigInteger b)
    {
        var bits = Math.Max(Bits(a), Bits(b));
        if (a.Sign != 0 && b.Sign != 0 && a.Sign != b.Sign) bits = checked(bits + 1);
        Charge("subtract", bits); return a - b;
    }
    public BigInteger Multiply(BigInteger a, BigInteger b)
    {
        var aBits = Bits(a); var bBits = Bits(b);
        var bits = a.IsZero || b.IsZero ? 0 : a.IsOne || a == -BigInteger.One ? bBits :
            b.IsOne || b == -BigInteger.One ? aBits : checked(aBits + bBits);
        if (bits > limits.ProductBits) throw new CapacityExceededException("product-bits");
        Charge("multiply", bits); return a * b;
    }
    public (BigInteger Quotient, BigInteger Remainder) Divide(BigInteger a, BigInteger b)
    {
        if (b.IsZero) throw new DivideByZeroException();
        Charge("divide-remainder", Math.Max(Bits(a), Bits(b)));
        var q = BigInteger.DivRem(a, b, out var r); return (q, r);
    }
    public BigInteger Floor(BigInteger n, BigInteger d)
    {
        if (d.Sign < 0) { n = Subtract(0, n); d = Subtract(0, d); }
        var (q, r) = Divide(n, d);
        return r.Sign < 0 ? Subtract(q, 1) : q;
    }
    public BigInteger Ceiling(BigInteger n, BigInteger d)
    {
        if (d.Sign < 0) { n = Subtract(0, n); d = Subtract(0, d); }
        var (q, r) = Divide(n, d);
        return r.Sign > 0 ? Add(q, 1) : q;
    }
    public BigInteger Gcd(BigInteger a, BigInteger b)
    {
        if (a.Sign < 0) a = Subtract(0, a);
        if (b.Sign < 0) b = Subtract(0, b);
        _ = Bits(a); _ = Bits(b);
        while (!b.IsZero)
        {
            Charge("gcd-remainder", Math.Max(Bits(a), Bits(b)), gcd: true);
            (a, b) = (b, a % b);
        }
        return a;
    }
    public Rational Normalize(BigInteger n, BigInteger d)
    {
        if (d.IsZero) throw new DivideByZeroException();
        Charge("normalize", Math.Max(Bits(n), Bits(d)));
        if (d.Sign < 0) { n = Subtract(0, n); d = Subtract(0, d); }
        if (n.IsZero) { maximumRationalBits = Math.Max(maximumRationalBits, 1); return default; }
        var g = Gcd(n, d);
        var nn = Divide(n, g).Quotient; var dd = Divide(d, g).Quotient;
        var nBits = Bits(nn); var dBits = Bits(dd);
        if (nBits > limits.NumeratorBits) throw new CapacityExceededException("numerator-bits");
        if (dBits > limits.DenominatorBits) throw new CapacityExceededException("denominator-bits");
        maximumRationalBits = Math.Max(maximumRationalBits, Math.Max(nBits, dBits));
        return Rational.FromMeteredNormalization(nn, dd);
    }
    public Rational Add(Rational a, Rational b) => Normalize(
        Add(Multiply(a.Numerator, b.Denominator), Multiply(b.Numerator, a.Denominator)),
        Multiply(a.Denominator, b.Denominator));
    public Rational Subtract(Rational a, Rational b) => Normalize(
        Subtract(Multiply(a.Numerator, b.Denominator), Multiply(b.Numerator, a.Denominator)),
        Multiply(a.Denominator, b.Denominator));
    public Rational Multiply(Rational a, Rational b) => Normalize(
        Multiply(a.Numerator, b.Numerator), Multiply(a.Denominator, b.Denominator));

    public BigInteger Prefix(BigInteger total, BigInteger consumed, BigInteger weight)
    {
        if (total.Sign < 0 || weight.Sign <= 0 || consumed.Sign < 0 || consumed > weight)
            throw new ArgumentException("Invalid cumulative prefix domain.");
        Charge("prefix", Math.Max(Bits(total), Bits(weight)));
        return Floor(Multiply(total, consumed), weight);
    }
    public void Validate(MeteredAnchor anchor)
    {
        if (anchor.Side is not (AllocationSide.Long or AllocationSide.Short) ||
            anchor.Quantity.Value.Sign <= 0 || anchor.Cost.Numerator.Sign <= 0)
            throw new ArgumentException("Invalid fixed anchor.");
        var flatConstant = Subtract(anchor.Gross, Multiply(anchor.Cost, new Rational((int)anchor.Side)));
        if (flatConstant.Denominator != BigInteger.One)
            throw new ArgumentException("Anchor cannot settle to integral book units.");
    }
    public MeteredAllocation Evaluate(MeteredAnchor a, QuantityUnits c, MoneyUnits x)
    {
        if (c.Value.Sign < 0 || c.Value > a.Quantity.Value || x.Value.Sign < 0 || (c.Value.IsZero && !x.Value.IsZero))
            throw new ArgumentException("Invalid cumulative reduction.");
        Charge("fixed-anchor", Bits(a.Quantity.Value));
        // Direct common-denominator graph: no recursive rounded basis and no fill-count growth.
        var t = Multiply(Multiply(a.Gross.Denominator, a.Cost.Denominator), a.Quantity.Value);
        var first = Multiply(Multiply(a.Gross.Numerator, a.Cost.Denominator), a.Quantity.Value);
        var allocated = Multiply(Multiply(a.Cost.Numerator, c.Value), a.Gross.Denominator);
        var n = Add(first, Multiply(Subtract(Multiply(x.Value, t), allocated), (int)a.Side));
        var gross = Normalize(n, t);
        var remaining = Subtract(a.Quantity.Value, c.Value);
        var cost = Normalize(Multiply(a.Cost.Numerator, remaining), Multiply(a.Cost.Denominator, a.Quantity.Value));
        return new(new(remaining), cost, gross);
    }
    public MeteredAnchor Rebase(MeteredAnchor anchor, QuantityUnits c, MoneyUnits x, QuantityUnits added, MoneyUnits cost)
    {
        if (added.Value.Sign <= 0 || cost.Value.Sign <= 0) throw new ArgumentException("Positive growth required.");
        // Guard caller operands before any GCD/division in rational construction.
        Charge("rebase-input", Math.Max(Bits(added.Value), Bits(cost.Value)));
        var exactCost = Normalize(cost.Value, BigInteger.One);
        var state = Evaluate(anchor, c, x);
        if (state.Remaining.Value.IsZero) throw new ArgumentException("Flat positions require a new epoch.");
        Charge("rebase", Bits(added.Value));
        var next = new MeteredAnchor(anchor.Side, new(Add(state.Remaining.Value, added.Value)),
            Add(state.Cost, exactCost), state.Gross);
        Validate(next); return next;
    }
    public MeteredResidual Decompose(Rational r)
    {
        Charge("residual", Math.Max(Bits(r.Numerator), Bits(r.Denominator)));
        var posted = Floor(r.Numerator, r.Denominator);
        return new(new(posted), Normalize(Subtract(r.Numerator, Multiply(posted, r.Denominator)), r.Denominator));
    }
    public MoneyUnits Notional(BigInteger p, BigInteger q, BigInteger k)
    {
        if (p.Sign <= 0 || q.Sign <= 0 || k.Sign <= 0) throw new ArgumentException("Positive product factors required.");
        return new(Multiply(Multiply(Multiply(p, q), k), BigInteger.Pow(10, 28)));
    }
    public MoneyUnits Fee(BigInteger p, BigInteger q, BigInteger k, BigInteger r)
    {
        if (p.Sign <= 0 || q.Sign <= 0 || k.Sign <= 0 || r.Sign < 0 || r >= BigInteger.Pow(10, 28))
            throw new ArgumentException("Invalid fee factors.");
        return new(Multiply(Multiply(Multiply(p, q), k), r));
    }
    internal void MarkFinalClose() => Charge("final-close", 1);
}
