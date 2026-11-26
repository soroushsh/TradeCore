namespace TradeCore.Domain;
public sealed class RiskDecisionRecord : IUserOwned
{
    public Guid Id { get; set; }
    public Guid UserId { get; set; }
    public Guid RiskProfileId { get; set; }
    public DateTime CreatedAtUtc { get; set; }
    public string DecisionJson { get; set; } = "{}";
}
