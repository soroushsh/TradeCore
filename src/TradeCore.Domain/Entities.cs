namespace TradeCore.Domain;

public interface IUserOwned { Guid Id { get; set; } Guid UserId { get; set; } }
public sealed class User { public Guid Id { get; set; } public DateTime CreatedAtUtc { get; set; } }
public sealed class Role { public Guid Id { get; set; } public string Name { get; set; } = string.Empty; }
public sealed class UserPreference { public Guid UserId { get; set; } public User User { get; set; } = null!; public string Language { get; set; } = "en-US"; public string TimeZone { get; set; } = "UTC"; }
public sealed class ExchangeAccount : IUserOwned { public Guid Id { get; set; } public Guid UserId { get; set; } public string Name { get; set; } = string.Empty; public string Exchange { get; set; } = string.Empty; public byte[] EncryptedCredentials { get; set; } = []; public DateTime CreatedAtUtc { get; set; } }
public sealed class RiskProfile : IUserOwned
{
    public Guid Id { get; set; }
    public Guid UserId { get; set; }
    public User User { get; set; } = null!;
    public string Name { get; set; } = string.Empty;
    public string Mode { get; set; } = string.Empty;
    public Guid Version { get; set; }
    public Guid? ExchangeAccountId { get; set; }
    public decimal RiskPercent { get; set; }
    public decimal FixedRiskUsdt { get; set; }
    public decimal Leverage { get; set; }
    public decimal MaxRiskPercent { get; set; }
    public decimal MaxRiskUsdt { get; set; }
    public decimal MaxLeverage { get; set; }
    public decimal MaxDailyLoss { get; set; }
    public decimal MaxOpenRisk { get; set; }
    public int MaxPositions { get; set; }
    public decimal MaxExposure { get; set; }
    public decimal MinAvailableMargin { get; set; }
    public decimal MaxPositionNotional { get; set; }
    public DateTime CreatedAtUtc { get; set; }
}
public sealed class SignalSource : IUserOwned { public Guid Id { get; set; } public Guid UserId { get; set; } public string Name { get; set; } = string.Empty; public string SourceType { get; set; } = string.Empty; public DateTime CreatedAtUtc { get; set; } }
public sealed class SignalSubscription : IUserOwned { public Guid Id { get; set; } public Guid UserId { get; set; } public Guid SignalSourceId { get; set; } }
public sealed class SignalMessage : IUserOwned { public Guid Id { get; set; } public Guid UserId { get; set; } public Guid SignalSourceId { get; set; } public string ExternalId { get; set; } = string.Empty; public string OriginalContent { get; set; } = string.Empty; public DateTime ReceivedAtUtc { get; set; } }
public sealed class Signal : IUserOwned { public Guid Id { get; set; } public Guid UserId { get; set; } public Guid SignalMessageId { get; set; } public string Symbol { get; set; } = string.Empty; public string Direction { get; set; } = string.Empty; public DateTime CreatedAtUtc { get; set; } }
public sealed class SignalExecutionPolicy : IUserOwned { public Guid Id { get; set; } public Guid UserId { get; set; } public Guid Version { get; set; } public Guid SignalSourceId { get; set; } public string RiskPolicy { get; set; } = "USER_SETTINGS"; public string LeveragePolicy { get; set; } = "USER_SETTINGS"; public string Approval { get; set; } = "AUTOMATIC"; public string MissingRisk { get; set; } = "USER_SETTINGS"; public string MissingLeverage { get; set; } = "USER_SETTINGS"; public string ExcessRisk { get; set; } = "REJECT"; public string ExcessLeverage { get; set; } = "REJECT"; }
public sealed class TradeExecution : IUserOwned { public Guid Id { get; set; } public Guid UserId { get; set; } public Guid SignalId { get; set; } public string IdempotencyKey { get; set; } = string.Empty; public string Status { get; set; } = string.Empty; public DateTime CreatedAtUtc { get; set; } }
public sealed class Order : IUserOwned { public Guid Id { get; set; } public Guid UserId { get; set; } public Guid TradeExecutionId { get; set; } public string ClientOrderId { get; set; } = string.Empty; public string Status { get; set; } = string.Empty; public decimal Quantity { get; set; } public decimal? Price { get; set; } }
public sealed class Fill : IUserOwned { public Guid Id { get; set; } public Guid UserId { get; set; } public Guid OrderId { get; set; } public string ExternalId { get; set; } = string.Empty; public decimal Quantity { get; set; } public decimal Price { get; set; } public DateTime FilledAtUtc { get; set; } }
public sealed class Position : IUserOwned { public Guid Id { get; set; } public Guid UserId { get; set; } public Guid TradeExecutionId { get; set; } public string Status { get; set; } = string.Empty; public decimal Quantity { get; set; } public decimal EntryPrice { get; set; } }
public sealed class RiskSnapshot : IUserOwned { public Guid Id { get; set; } public Guid UserId { get; set; } public Guid TradeExecutionId { get; set; } public decimal AppliedRisk { get; set; } public decimal AppliedLeverage { get; set; } public DateTime CreatedAtUtc { get; set; } }
public sealed class Notification : IUserOwned { public Guid Id { get; set; } public Guid UserId { get; set; } public string Status { get; set; } = string.Empty; public string Content { get; set; } = string.Empty; public string Locale { get; set; } = "en-US"; public string Direction { get; set; } = "LeftToRight"; public string ActionsJson { get; set; } = "[]"; public DateTime CreatedAtUtc { get; set; } }
public sealed class MessageTemplate { public Guid Id { get; set; } public string Name { get; set; } = string.Empty; public string Language { get; set; } = string.Empty; public string Content { get; set; } = string.Empty; }
public sealed class AuditLog : IUserOwned { public Guid Id { get; set; } public Guid UserId { get; set; } public string Action { get; set; } = string.Empty; public DateTime CreatedAtUtc { get; set; } }
public sealed class InboxMessage { public Guid Id { get; set; } public string Source { get; set; } = string.Empty; public string IdempotencyKey { get; set; } = string.Empty; public string Payload { get; set; } = "{}"; public DateTime ReceivedAtUtc { get; set; } }
public sealed class OutboxMessage { public Guid Id { get; set; } public string IdempotencyKey { get; set; } = string.Empty; public string Payload { get; set; } = "{}"; public DateTime CreatedAtUtc { get; set; } }






