namespace TradeCore.Domain;

// These records are for simulated accounts only. They are not exchange credentials
// or real orders, and must be changed together inside a serialized transaction.
public sealed class PaperAccount : IUserOwned
{
    public Guid Id { get; set; }
    public Guid UserId { get; set; }
    public decimal Balance { get; set; }
    public decimal ReservedMargin { get; set; }
    public decimal Available { get; set; }
    public decimal OrderReserved { get; set; }
    public decimal PositionMargin { get; set; }
    public decimal DeficitLiability { get; set; }
    public long JournalSequence { get; set; }
    public long Version { get; set; }
}
public sealed class PaperOrder : IUserOwned
{
    public Guid Id { get; set; }
    public Guid UserId { get; set; }
    public Guid AccountId { get; set; }
    public Guid? PositionId { get; set; }
    public string ClientOrderId { get; set; } = "";
    public string RequestHash { get; set; } = "";
    public string Symbol { get; set; } = "";
    public string Side { get; set; } = "";
    public string Kind { get; set; } = "";
    public string Status { get; set; } = "";
    public decimal Quantity { get; set; }
    public decimal FilledQuantity { get; set; }
    public decimal ReservedMargin { get; set; }
    public Guid RiskDecisionId { get; set; }
}
public sealed class PaperPosition : IUserOwned
{
    public Guid Id { get; set; }
    public Guid UserId { get; set; }
    public Guid AccountId { get; set; }
    public string Symbol { get; set; } = "";
    public string Side { get; set; } = "";
    public bool IsOpen { get; set; }
    public decimal Quantity { get; set; }
    public decimal QuantityStep { get; set; }
    public decimal PriceTick { get; set; }
    public decimal AverageEntryPrice { get; set; }
    public decimal Leverage { get; set; }
    public decimal Multiplier { get; set; }
    public decimal ReservedMargin { get; set; }
    public decimal RealizedPnl { get; set; }
    public long Version { get; set; }
}
public sealed class PaperFill : IUserOwned
{
    public Guid Id { get; set; }
    public Guid UserId { get; set; }
    public Guid AccountId { get; set; }
    public Guid OrderId { get; set; }
    public Guid PositionId { get; set; }
    public string FillKey { get; set; } = "";
    public decimal Quantity { get; set; }
    public decimal Price { get; set; }
    public decimal Fee { get; set; }
    public decimal RealizedPnl { get; set; }
    public DateTime CreatedAtUtc { get; set; }
}
public sealed class PaperProtection : IUserOwned
{
    public Guid Id { get; set; }
    public Guid UserId { get; set; }
    public Guid AccountId { get; set; }
    public Guid PositionId { get; set; }
    public string Kind { get; set; } = "";
    public string Side { get; set; } = "";
    public string Status { get; set; } = "";
    public decimal TriggerPrice { get; set; }
    public decimal Quantity { get; set; }
    public long Sequence { get; set; }
}
public sealed class PaperBalanceEntry : IUserOwned
{
    public Guid Id { get; set; }
    public Guid UserId { get; set; }
    public Guid AccountId { get; set; }
    public Guid? FillId { get; set; }
    public string OperationKey { get; set; } = "";
    public decimal BalanceChange { get; set; }
    public decimal MarginChange { get; set; }
    public DateTime CreatedAtUtc { get; set; }
}
public sealed class PaperReceipt : IUserOwned
{
    public Guid Id { get; set; }
    public Guid UserId { get; set; }
    public Guid AccountId { get; set; }
    public string IdempotencyKey { get; set; } = "";
    public string RequestHash { get; set; } = "";
    public string ResponseJson { get; set; } = "{}";
    public DateTime CreatedAtUtc { get; set; }
}

public sealed class PaperJournal : IUserOwned
{
    public Guid Id { get; set; }
    public Guid UserId { get; set; }
    public Guid AccountId { get; set; }
    public string OperationKey { get; set; } = "";
    public string Kind { get; set; } = "";
    public long Sequence { get; set; }
    public long TransactionId { get; set; }
    public DateTime CreatedAtUtc { get; set; }
}

public sealed class PaperJournalLine : IUserOwned
{
    public Guid Id { get; set; }
    public Guid UserId { get; set; }
    public Guid AccountId { get; set; }
    public Guid JournalId { get; set; }
    public int LineNumber { get; set; }
    public string LedgerAccount { get; set; } = "";
    public string Side { get; set; } = "";
    public decimal Amount { get; set; }
}

public sealed class PaperFundingAudit : IUserOwned
{
    public Guid Id { get; set; }
    public Guid UserId { get; set; }
    public Guid AccountId { get; set; }
    public Guid JournalId { get; set; }
    public Guid ActorId { get; set; }
    public string IdempotencyKey { get; set; } = "";
    public string Action { get; set; } = "";
    public string Reason { get; set; } = "";
    public decimal Amount { get; set; }
    public DateTime CreatedAtUtc { get; set; }
}
