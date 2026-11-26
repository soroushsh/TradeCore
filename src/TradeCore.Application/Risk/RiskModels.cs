using System.Text.Json.Serialization;
namespace TradeCore.Application.Risk;

public enum TradeDirection { Unknown, Long, Short }
public enum RiskMode { Unknown, BalancePercent, EquityPercent, FixedUsdt }
public enum ValueSource { Unknown, UserSettings, ChannelSettings }
public enum MissingValueBehavior { Unknown, UseUserValue, Reject }
public enum ExcessValueBehavior { Unknown, Reject, CapToUserMaximum }
public enum ApprovalMode { Unknown, Automatic, ManualConfirmation }
public enum MarginMode { Unknown, Cross, Isolated }
public enum ContractKind { Unknown, LinearUsdt }

public sealed record RiskPolicy(
    [property: JsonRequired] ValueSource RiskSource = ValueSource.UserSettings,
    [property: JsonRequired] ValueSource LeverageSource = ValueSource.UserSettings,
    [property: JsonRequired] MissingValueBehavior MissingRisk = MissingValueBehavior.UseUserValue,
    [property: JsonRequired] MissingValueBehavior MissingLeverage = MissingValueBehavior.UseUserValue,
    [property: JsonRequired] ExcessValueBehavior ExcessRisk = ExcessValueBehavior.Reject,
    [property: JsonRequired] ExcessValueBehavior ExcessLeverage = ExcessValueBehavior.Reject,
    [property: JsonRequired] ApprovalMode Approval = ApprovalMode.Automatic);

public sealed record ContractSpec([property: JsonRequired] ContractKind Kind, [property: JsonRequired] decimal Multiplier, [property: JsonRequired] decimal QuantityStep, [property: JsonRequired] decimal MinimumQuantity, [property: JsonRequired] decimal PriceTick, decimal? MaintenanceMarginRate, [property: JsonRequired] bool SupportsCross = false, [property: JsonRequired] bool SupportsIsolated = false);
public sealed record SystemRiskLimits(decimal MaxRiskPercent, decimal MaxRiskUsdt, decimal MaxLeverage, decimal MaxDailyLoss, decimal MaxOpenRisk, int MaxPositions, decimal MaxExposure, decimal MinAvailableMargin, decimal MaxPositionNotional);
public sealed record RiskLimits(decimal MaxRiskPercent, decimal MaxRiskUsdt, decimal MaxLeverage, decimal MaxDailyLoss, decimal MaxOpenRisk, int MaxPositions, decimal MaxExposure, decimal MinAvailableMargin, decimal MaxPositionNotional, SystemRiskLimits System);
public sealed record AccountState([property: JsonRequired] decimal Balance, [property: JsonRequired] decimal Equity, [property: JsonRequired] decimal AvailableMargin, [property: JsonRequired] decimal DailyLoss, [property: JsonRequired] decimal OpenRisk, [property: JsonRequired] int OpenPositions, [property: JsonRequired] decimal Exposure);
public sealed record RiskRequest(TradeDirection Direction, RiskMode Mode, decimal UserRisk, decimal? ChannelRisk, decimal UserLeverage, decimal? ChannelLeverage, decimal EntryPrice, decimal StopPrice, decimal EntryFeeRate, decimal ExitFeeRate, decimal SlippageRate, MarginMode MarginMode, RiskPolicy Policy, ContractSpec Contract, RiskLimits Limits, AccountState Account, decimal? CustomUserRisk = null);
public sealed record RiskDecision(bool Accepted, IReadOnlyList<string> Reasons, IReadOnlyList<string> Adjustments, decimal? OriginalChannelRisk, decimal? OriginalChannelLeverage, decimal UserRisk, decimal? CustomUserRisk, decimal UserLeverage, RiskPolicy Policy, decimal? AppliedRisk, decimal? AppliedLeverage, decimal? RiskBudget, decimal? Quantity, decimal? EstimatedLoss, decimal? PositionNotional, decimal? InitialMargin);
public interface IRiskCalculator { RiskDecision Preview(RiskRequest request); }






