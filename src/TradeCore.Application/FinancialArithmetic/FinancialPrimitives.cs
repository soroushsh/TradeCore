using System.Numerics;

namespace TradeCore.Application.FinancialArithmetic;

/// <summary>Pure linear-USDT products. Inputs are exact values, not trusted market metadata
/// or risk authorization. Multiplier/rate/leverage atoms have at most 28 places.</summary>
public static class FinancialProducts
{
    private static readonly BigInteger V = BigInteger.Pow(10, 28);

    private static (BigInteger P, BigInteger Q, BigInteger K) Factors(PriceUnits price, QuantityUnits quantity, ExactDecimal multiplier)
    {
        if (price.Value.Sign <= 0) throw new ArgumentOutOfRangeException(nameof(price));
        if (quantity.Value.Sign <= 0) throw new ArgumentOutOfRangeException(nameof(quantity));
        if (multiplier.Coefficient.Sign <= 0) throw new ArgumentOutOfRangeException(nameof(multiplier));
        return (price.Value, quantity.Value, multiplier.ToUnitsExact(28));
    }

    public static MoneyUnits Notional(PriceUnits price, QuantityUnits quantity, ExactDecimal multiplier)
    {
        var (p, q, k) = Factors(price, quantity, multiplier);
        return new(p * q * k * V);
    }

    public static MoneyUnits Fee(PriceUnits price, QuantityUnits quantity, ExactDecimal multiplier, ExactDecimal rate)
    {
        var (p, q, k) = Factors(price, quantity, multiplier);
        var r = rate.ToUnitsExact(28);
        if (r.Sign < 0 || r >= V) throw new ArgumentOutOfRangeException(nameof(rate));
        return new(p * q * k * r);
    }

    /// <summary>Returns exact theoretical margin in book units. Reserving its ceiling is
    /// an explicit collateral policy, not an expense or an implicit rounding conversion.</summary>
    public static Rational TheoreticalMargin(MoneyUnits notional, ExactDecimal leverage)
    {
        if (notional.Value.Sign < 0) throw new ArgumentOutOfRangeException(nameof(notional));
        var l = leverage.ToUnitsExact(28);
        if (l.Sign <= 0) throw new ArgumentOutOfRangeException(nameof(leverage));
        return new(notional.Value * V, l);
    }
}

/// <summary>Pure deterministic cumulative allocation. Callers supply the committed order
/// of weights; these methods do not sort targets or implement OCO/execution.</summary>
public static class PrefixAllocation
{
    public static BigInteger Cumulative(BigInteger total, BigInteger consumedWeight, BigInteger totalWeight)
    {
        if (total.Sign < 0) throw new ArgumentOutOfRangeException(nameof(total));
        if (totalWeight.Sign <= 0) throw new ArgumentOutOfRangeException(nameof(totalWeight));
        if (consumedWeight.Sign < 0 || consumedWeight > totalWeight) throw new ArgumentOutOfRangeException(nameof(consumedWeight));
        return ExactInteger.FloorDivide(total * consumedWeight, totalWeight);
    }

    public static BigInteger Delta(BigInteger total, BigInteger previousWeight, BigInteger nextWeight, BigInteger totalWeight)
    {
        if (previousWeight > nextWeight) throw new ArgumentOutOfRangeException(nameof(previousWeight));
        return Cumulative(total, nextWeight, totalWeight) - Cumulative(total, previousWeight, totalWeight);
    }
}

/// <summary>Exact decomposition in book units: economic = posted + residual,
/// where posted is mathematical floor and 0 &lt;= residual &lt; 1.</summary>
public readonly record struct ResidualDecomposition
{
    public MoneyUnits Posted { get; }
    public Rational Residual { get; }
    private ResidualDecomposition(MoneyUnits posted, Rational residual) { Posted = posted; Residual = residual; }
    public static ResidualDecomposition FromBookUnits(Rational economic)
    {
        var floor = economic.Floor();
        return new(new(floor), economic - new Rational(floor));
    }
}

public enum AllocationSide { Long = 1, Short = -1 }

/// <summary>Immutable fixed weighted-cost anchor. Cost and PNL are rational book units,
/// quantity is scale-28 units. Pure mathematics only: no state mutation, risk decision,
/// capacity certificate, persistence or ledger posting is performed.</summary>
public sealed class FixedAnchor
{
    public AllocationSide Side { get; }
    public QuantityUnits OriginalQuantity { get; }
    public Rational EntryCost { get; }
    public Rational AccruedGross { get; }

    public FixedAnchor(AllocationSide side, QuantityUnits originalQuantity, Rational entryCost, Rational accruedGross)
    {
        if (side is not (AllocationSide.Long or AllocationSide.Short)) throw new ArgumentOutOfRangeException(nameof(side));
        if (originalQuantity.Value.Sign <= 0) throw new ArgumentOutOfRangeException(nameof(originalQuantity));
        if (entryCost.Numerator.Sign <= 0) throw new ArgumentOutOfRangeException(nameof(entryCost));
        // At flat, accrued + side*(integer exit - cost) must be integral book units.
        if ((accruedGross - entryCost * (int)side).Denominator != BigInteger.One)
            throw new ArgumentException("Anchor cannot fully settle to integer book units.", nameof(accruedGross));
        Side = side; OriginalQuantity = originalQuantity; EntryCost = entryCost; AccruedGross = accruedGross;
    }

    public WeightedAllocation Evaluate(QuantityUnits cumulativeClosed, MoneyUnits cumulativeExitNotional)
    {
        if (cumulativeClosed.Value.Sign < 0 || cumulativeClosed.Value > OriginalQuantity.Value)
            throw new ArgumentOutOfRangeException(nameof(cumulativeClosed));
        if (cumulativeExitNotional.Value.Sign < 0 || (cumulativeClosed.Value.IsZero && !cumulativeExitNotional.Value.IsZero))
            throw new ArgumentOutOfRangeException(nameof(cumulativeExitNotional));
        var ratio = new Rational(cumulativeClosed.Value, OriginalQuantity.Value);
        var allocated = EntryCost * ratio;
        var gross = AccruedGross + (new Rational(cumulativeExitNotional.Value) - allocated) * (int)Side;
        return new(OriginalQuantity - cumulativeClosed, EntryCost - allocated, gross);
    }

    /// <summary>Rebases remaining cost plus an exact new fill. Lifetime PNL/residual are
    /// preserved through AccruedGross; admission/capacity checks belong to a future layer.</summary>
    public FixedAnchor Rebase(QuantityUnits cumulativeClosed, MoneyUnits cumulativeExitNotional,
        QuantityUnits addedQuantity, MoneyUnits addedEntryNotional)
    {
        if (addedQuantity.Value.Sign <= 0) throw new ArgumentOutOfRangeException(nameof(addedQuantity));
        if (addedEntryNotional.Value.Sign <= 0) throw new ArgumentOutOfRangeException(nameof(addedEntryNotional));
        var current = Evaluate(cumulativeClosed, cumulativeExitNotional);
        if (current.RemainingQuantity.Value.IsZero)
            throw new InvalidOperationException("A flat position requires a new epoch, not a rebase.");
        return new(Side, current.RemainingQuantity + addedQuantity,
            current.RemainingCost + new Rational(addedEntryNotional.Value), current.GrossPnl);
    }
}

/// <summary>Immutable arithmetic result; no authority to post cash or execute a close.</summary>
public sealed class WeightedAllocation
{
    public QuantityUnits RemainingQuantity { get; }
    public Rational RemainingCost { get; }
    public Rational GrossPnl { get; }
    public ResidualDecomposition Settlement => ResidualDecomposition.FromBookUnits(GrossPnl);
    internal WeightedAllocation(QuantityUnits quantity, Rational cost, Rational gross)
    { RemainingQuantity = quantity; RemainingCost = cost; GrossPnl = gross; }
}
