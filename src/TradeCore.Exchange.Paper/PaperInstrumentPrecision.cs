using TradeCore.Exchange.Abstractions;

namespace TradeCore.Exchange.Paper;

/// <summary>
/// Backend-only versioned metadata: obtain from a trusted instrument source or explicit
/// deterministic fixture, never a client payload. MinimumNotional has no default.
/// PriceTick (tick size) and QuantityStep are independent instrument values.
/// </summary>
public sealed record PaperInstrumentSnapshot(string MetadataVersion, ContractSpecifications Contract, decimal MinimumNotional);

public sealed record PaperEntryPrecisionDecision(bool Accepted, string Reason, decimal? Notional);

/// <summary>
/// Pure entry checks, not risk approval, provenance verification or persistence authorization.
/// Use the trusted entry reference price (and recheck the actual execution price).
/// Entry minimums do not apply automatically to partial fills or reduce-only exits.
/// </summary>
public static class PaperInstrumentPrecision
{
    public static PaperEntryPrecisionDecision ValidateEntry(PaperInstrumentSnapshot instrument, decimal quantity,
        decimal entryPrice, decimal stopPrice, IReadOnlyList<decimal> takeProfits)
    {
        static PaperEntryPrecisionDecision Reject(string reason) => new(false, reason, null);
        if (instrument is null || string.IsNullOrWhiteSpace(instrument.MetadataVersion) || instrument.Contract is not { } c ||
            string.IsNullOrWhiteSpace(c.Symbol) || c.SettlementAsset != "USDT" || !c.Linear ||
            c.PriceTick <= 0m || c.QuantityStep <= 0m || c.MinimumQuantity <= 0m || c.Multiplier <= 0m ||
            instrument.MinimumNotional <= 0m || c.EntryFeeRate is < 0m or >= 1m ||
            c.ExitFeeRate is < 0m or >= 1m || c.SlippageRate is < 0m or >= 1m ||
            c.MaintenanceMarginRate is < 0m or >= 1m)
            return Reject("invalid_instrument_metadata");
        if (quantity <= 0m || quantity % c.QuantityStep != 0m) return Reject("invalid_quantity_step");
        if (quantity < c.MinimumQuantity) return Reject("minimum_quantity");
        if (entryPrice <= 0m || stopPrice <= 0m || entryPrice % c.PriceTick != 0m || stopPrice % c.PriceTick != 0m ||
            takeProfits is null || takeProfits.Any(p => p <= 0m || p % c.PriceTick != 0m))
            return Reject("invalid_price_tick");
        try
        {
            var notional = PaperExactDecimal.Multiply(PaperExactDecimal.Multiply(quantity, c.Multiplier), entryPrice);
            return notional < instrument.MinimumNotional ? Reject("minimum_notional") : new(true, "", notional);
        }
        catch (ArithmeticException) { return Reject("unsupported_decimal_precision"); }
    }
}
