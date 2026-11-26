namespace TradeCore.Domain;
public sealed class User { public Guid Id { get; set; } public DateTime CreatedAtUtc { get; set; } }
public sealed class UserPreference { public Guid UserId { get; set; } public User User { get; set; } = null!; public string Language { get; set; } = "en-US"; }
public sealed class RiskProfile { public Guid Id { get; set; } public Guid UserId { get; set; } public User User { get; set; } = null!; public string Name { get; set; } = string.Empty; public decimal RiskPercent { get; set; } public DateTime CreatedAtUtc { get; set; } }
