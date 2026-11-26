using TradeCore.Exchange.Abstractions;

namespace TradeCore.Exchange.Paper;

/// <summary>
/// Matches one order against one caller-supplied market frame. Liquidity belongs to
/// the frame, so the caller must persist its consumption atomically with each fill.
/// The simulator models no order book and makes no promise about real execution.
/// </summary>
public static class PaperMarketSimulator
{
    public sealed record Frame(decimal Price, decimal AvailableQuantity);
    public sealed record Match(decimal Quantity, decimal Price);

    public static Match? TryMatch(Frame frame, OrderKind kind, bool isBuy, decimal? limitPrice,
        decimal remainingQuantity, decimal quantityStep, decimal priceTick, decimal slippageRate)
    {
        if (frame.Price <= 0m || frame.AvailableQuantity < 0m || remainingQuantity <= 0m ||
            quantityStep <= 0m || priceTick <= 0m || slippageRate is < 0m or >= 1m ||
            frame.Price % priceTick != 0m || remainingQuantity % quantityStep != 0m ||
            kind is not (OrderKind.Market or OrderKind.Limit) ||
            (kind == OrderKind.Market && limitPrice is not null) ||
            (kind == OrderKind.Limit && (limitPrice is null || limitPrice <= 0m || limitPrice % priceTick != 0m)))
            throw new ArgumentException("Invalid simulated market inputs.");

        // Check that decimal multiplication did not silently round before tick alignment.
        var factor = PaperExactDecimal.Add(1m, isBuy ? slippageRate : -slippageRate);
        var raw = PaperExactDecimal.Multiply(frame.Price, factor);
        var remainder = raw % priceTick;
        var price = remainder == 0m ? raw : isBuy
            ? PaperExactDecimal.Add(raw, PaperExactDecimal.Add(priceTick, -remainder))
            : PaperExactDecimal.Add(raw, -remainder);
        if (price % priceTick != 0m || (remainder != 0m && (isBuy ? price <= raw : price >= raw)))
            throw new ArithmeticException("Tick rounding exceeds decimal precision.");
        if (price <= 0m) throw new ArithmeticException("Simulated execution price is not positive.");
        if (kind == OrderKind.Limit && (isBuy ? price > limitPrice : price < limitPrice)) return null;
        var available = Math.Min(remainingQuantity, frame.AvailableQuantity);
        var quantity = PaperExactDecimal.Add(available, -(available % quantityStep));
        if (quantity > available || quantity % quantityStep != 0m)
            throw new ArithmeticException("Quantity rounding exceeds decimal precision.");
        return quantity <= 0m ? null : new(quantity, price);
    }

}
