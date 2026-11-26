using TradeCore.Application.Precision;

namespace TradeCore.Application.Paper;

/// <summary>Compatibility with the existing draft ledger only, not a calculation/price policy.</summary>
public static class PaperDecimal
{
    public static NumericStoragePolicy LegacyStorage { get; } = new(28, 10);
    public const decimal MaximumMagnitude = 999999999999999999m;
    public static bool IsSupported(decimal value) =>
        value >= -MaximumMagnitude && value <= MaximumMagnitude &&
        LegacyStorage.CanStoreExactly(value);
}
