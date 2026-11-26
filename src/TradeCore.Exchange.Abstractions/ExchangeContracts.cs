namespace TradeCore.Exchange.Abstractions;

public enum PositionSide { Unknown, Long, Short }
public enum OrderKind { Unknown, Market, Limit }
public enum OrderState { Pending, New, PartiallyFilled, Filled, Cancelled, Rejected, Expired }
public enum PositionState { Open, Closed }
public enum MarginMode { Unknown, Cross, Isolated }
public enum ExchangeError { None, NotFound, Unauthorized, InvalidRequest, Unsupported, RiskRejected, InsufficientBalance, Conflict, Unavailable }

/// <summary>UserId is supplied by authenticated backend code, never trusted from a client request.</summary>
public sealed record ExchangeAccountContext(Guid UserId, Guid AccountId);
public sealed record ExchangeCapabilities(bool Futures, bool MarketOrders, bool LimitOrders, bool PartialFills, bool StopLoss, bool TakeProfit, bool LiveTrading);
public sealed record ContractSpecifications(string Symbol, string SettlementAsset, bool Linear, decimal Multiplier, decimal QuantityStep, decimal MinimumQuantity, decimal PriceTick, decimal EntryFeeRate, decimal ExitFeeRate, decimal SlippageRate, decimal? MaintenanceMarginRate, bool SupportsCross, bool SupportsIsolated);
public sealed record BalanceInfo(decimal Balance, decimal AvailableMargin, decimal Equity, decimal ReservedMargin);
public sealed record MarketPrice(string Symbol, decimal Price, DateTime AsOfUtc);
public sealed record OrderRequest(string IdempotencyKey, string Symbol, PositionSide Side, OrderKind Kind, Guid RiskProfileId, decimal StopPrice, decimal? LimitPrice, decimal? RequestedQuantity, decimal? CustomRisk);
public sealed record OrderInfo(Guid Id, string IdempotencyKey, string Symbol, PositionSide Side, OrderKind Kind, OrderState State, decimal Quantity, decimal FilledQuantity, decimal? LimitPrice, decimal StopPrice, decimal ReservedMargin, DateTime CreatedAtUtc);
public sealed record FillInfo(Guid Id, Guid OrderId, decimal Quantity, decimal Price, decimal Fee, DateTime FilledAtUtc);
public sealed record PositionInfo(Guid Id, string Symbol, PositionSide Side, PositionState State, decimal Quantity, decimal AverageEntryPrice, decimal Leverage, decimal ReservedMargin, decimal RealizedPnl, decimal UnrealizedPnl, decimal StopPrice);
public sealed record ProtectiveOrderRequest(string IdempotencyKey, Guid PositionId, decimal TriggerPrice, decimal Quantity);
public sealed record ClosePositionRequest(string IdempotencyKey, Guid PositionId, decimal Quantity);
public sealed record ExchangeResult<T>(T? Value, ExchangeError Error, IReadOnlyList<string> Reasons)
{
    public bool Succeeded => Error == ExchangeError.None;
    public static ExchangeResult<T> Success(T value) => new(value,ExchangeError.None,[]);
    public static ExchangeResult<T> Failure(ExchangeError error, params string[] reasons) => new(default,error,reasons);
}

public interface IExchangeAdapter
{
    ExchangeCapabilities Capabilities { get; }
    Task<ExchangeResult<BalanceInfo>> GetBalanceAsync(ExchangeAccountContext account, CancellationToken cancellationToken);
    Task<ExchangeResult<MarketPrice>> GetMarketPriceAsync(ExchangeAccountContext account, string symbol, CancellationToken cancellationToken);
    Task<ExchangeResult<ContractSpecifications>> GetContractSpecificationsAsync(ExchangeAccountContext account, string symbol, CancellationToken cancellationToken);
    Task<ExchangeResult<bool>> SetLeverageAsync(ExchangeAccountContext account, string symbol, decimal leverage, CancellationToken cancellationToken);
    Task<ExchangeResult<bool>> SetMarginModeAsync(ExchangeAccountContext account, string symbol, MarginMode marginMode, CancellationToken cancellationToken);
    Task<ExchangeResult<OrderInfo>> PlaceOrderAsync(ExchangeAccountContext account, OrderRequest request, CancellationToken cancellationToken);
    Task<ExchangeResult<OrderInfo>> GetOrderAsync(ExchangeAccountContext account, Guid orderId, CancellationToken cancellationToken);
    Task<ExchangeResult<OrderInfo>> CancelOrderAsync(ExchangeAccountContext account, Guid orderId, string idempotencyKey, CancellationToken cancellationToken);
    Task<ExchangeResult<IReadOnlyList<PositionInfo>>> GetPositionsAsync(ExchangeAccountContext account, CancellationToken cancellationToken);
    Task<ExchangeResult<OrderInfo>> PlaceStopLossAsync(ExchangeAccountContext account, ProtectiveOrderRequest request, CancellationToken cancellationToken);
    Task<ExchangeResult<OrderInfo>> PlaceTakeProfitAsync(ExchangeAccountContext account, ProtectiveOrderRequest request, CancellationToken cancellationToken);
    Task<ExchangeResult<PositionInfo>> ClosePositionAsync(ExchangeAccountContext account, ClosePositionRequest request, CancellationToken cancellationToken);
}
