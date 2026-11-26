namespace TradeCore.Domain;
public sealed class NotificationPreference
{
    public Guid UserId { get; set; }
    public string Channel { get; set; } = string.Empty;
    public bool Enabled { get; set; }
    public Guid Version { get; set; }
}
public sealed class NotificationDelivery : IUserOwned
{
    public Guid Id { get; set; }
    public Guid UserId { get; set; }
    public string Channel { get; set; } = string.Empty;
    public string IdempotencyKey { get; set; } = string.Empty;
    public string MessageJson { get; set; } = "{}";
    public string PayloadHash { get; set; } = string.Empty;
    public string Status { get; set; } = "Pending";
    public int Attempts { get; set; }
    public DateTime CreatedAtUtc { get; set; }
    public DateTime NextAttemptAtUtc { get; set; }
    public DateTime? LeaseUntilUtc { get; set; }
    public Guid Version { get; set; }
    public string? ErrorCode { get; set; }
}

