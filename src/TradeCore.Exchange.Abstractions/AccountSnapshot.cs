using System.Collections.Immutable;

namespace TradeCore.Exchange.Abstractions;

/// <summary>Backend-established owned binding, not a client assertion or credential.</summary>
public sealed record AccountBinding(ExchangeAccountContext Owner, string ExchangeId,
    string ExternalAccountId, string SettlementAsset);

[Flags]
public enum AccountDataCompleteness
{
    None = 0, Balances = 1, Positions = 2, OpenOrders = 4, PaginationComplete = 8, Coherent = 16,
    Complete = Balances | Positions | OpenOrders | PaginationComplete | Coherent
}

public enum AvailableBalanceSemantics { Unknown, ExcludesPositionAndOpenOrderMargin }
public enum AccountReadError { None, Timeout, AuthenticationFailed, RateLimited, Disconnected, InvalidResponse }
public enum ObservedOrderStatus { Unknown, Open, PartiallyFilled }

/// <summary>Null means unavailable. Amounts share the binding's settlement asset. No locally
/// derived balance is substituted for a source value; no equity/margin identity is assumed.</summary>
public sealed record AccountBalances(decimal? WalletBalance, decimal? TotalEquity, decimal? AvailableBalance,
    decimal? UsedMargin, decimal? MaintenanceMargin, decimal? UnrealizedPnl,
    AvailableBalanceSemantics AvailableSemantics, string? SemanticsVersion);

public sealed record AccountPosition(string ExternalPositionId, string InstrumentId, PositionSide Side,
    decimal? Quantity, decimal? EntryPrice, decimal? MarkPrice, decimal? LiquidationPrice,
    decimal? InitialMargin, decimal? MaintenanceMargin, decimal? UnrealizedPnl, MarginMode MarginMode);

/// <summary>Only open-order observations; disappearance is never cancellation/finality proof.
/// PositionId, when supplied, must reference a position in the same coherent snapshot.</summary>
public sealed record AccountOpenOrder(string ExternalOrderId, string InstrumentId, PositionSide Side,
    ObservedOrderStatus Status, decimal? Quantity, decimal? FilledQuantity, decimal? RemainingQuantity,
    decimal? ReservedMargin, string? ExternalPositionId);

public sealed record AccountSnapshotMetadata(string ObservationId, DateTimeOffset? ExchangeTime,
    DateTimeOffset ReceivedAt, AccountDataCompleteness Completeness, long? Sequence,
    string? SequenceEpoch, string? SourceVersion);

/// <summary>Immutable external observation, never admission, release or posting authority.
/// Unsupported/mixed collateral products must be reported incomplete, not converted implicitly.</summary>
public sealed record AccountSnapshot(AccountBinding Binding, AccountBalances Balances,
    ImmutableArray<AccountPosition> Positions, ImmutableArray<AccountOpenOrder> OpenOrders,
    AccountSnapshotMetadata Metadata);

/// <summary>Safe typed failure only: no raw API errors, credentials or response payloads.</summary>
public sealed record AccountReadResult(AccountSnapshot? Snapshot, AccountReadError Error)
{
    public static AccountReadResult Success(AccountSnapshot snapshot) => new(snapshot, AccountReadError.None);
    public static AccountReadResult Failure(AccountReadError error) => error == AccountReadError.None
        ? throw new ArgumentOutOfRangeException(nameof(error)) : new(null, error);
}

/// <summary>Read balances, positions and ALL open-order pages as one coherent owned observation.
/// An implementation must enforce the binding, bound transport/parsing and classify failures.
/// It must mark partial/paginated/inconsistent data incomplete. No mutation or credential API.</summary>
public interface IReadOnlyAccountProvider
{
    Task<AccountReadResult> ReadSnapshotAsync(AccountBinding binding, CancellationToken cancellationToken);
}
