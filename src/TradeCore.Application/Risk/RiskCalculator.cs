namespace TradeCore.Application.Risk;

using System.Numerics;

/// <summary>Conservative linear USDT stop-loss estimate. This is a preview, not an execution authorization.</summary>
public sealed class RiskCalculator : IRiskCalculator
{
    public RiskDecision Preview(RiskRequest r)
    {
        if (r.Policy is null || r.Contract is null || r.Limits is null || r.Limits.System is null || r.Account is null)
            return new(false, ["invalid_input"], [], r.ChannelRisk, r.ChannelLeverage, r.UserRisk, r.CustomUserRisk, r.UserLeverage, r.Policy ?? new RiskPolicy(), null, null, null, null, null, null, null);
        var reasons = new List<string>(); var adjustments = new List<string>();
        decimal? risk = null, leverage = null, budget = null, quantity = null, loss = null, notional = null, margin = null;
        RiskDecision Result() => new(reasons.Count == 0, reasons.ToArray(), adjustments.ToArray(), r.ChannelRisk, r.ChannelLeverage, r.UserRisk, r.CustomUserRisk, r.UserLeverage, r.Policy, risk, leverage, budget, quantity, loss, notional, margin);
        try
        {
            if (r.Direction == TradeDirection.Unknown || r.Mode == RiskMode.Unknown || r.MarginMode == MarginMode.Unknown || !Enum.IsDefined(r.Direction) || !Enum.IsDefined(r.Mode) || !Enum.IsDefined(r.MarginMode) || !Enum.IsDefined(r.Contract.Kind) || r.Contract.Kind != ContractKind.LinearUsdt ||
                r.Policy.RiskSource == ValueSource.Unknown || r.Policy.LeverageSource == ValueSource.Unknown || r.Policy.MissingRisk == MissingValueBehavior.Unknown || r.Policy.MissingLeverage == MissingValueBehavior.Unknown || r.Policy.ExcessRisk == ExcessValueBehavior.Unknown || r.Policy.ExcessLeverage == ExcessValueBehavior.Unknown || r.Policy.Approval == ApprovalMode.Unknown || !Enum.IsDefined(r.Policy.RiskSource) || !Enum.IsDefined(r.Policy.LeverageSource) || !Enum.IsDefined(r.Policy.MissingRisk) || !Enum.IsDefined(r.Policy.MissingLeverage) || !Enum.IsDefined(r.Policy.ExcessRisk) || !Enum.IsDefined(r.Policy.ExcessLeverage) || !Enum.IsDefined(r.Policy.Approval)) reasons.Add("invalid_policy_or_contract");
            var c = r.Contract; var l = r.Limits; var system = l.System; var a = r.Account;
            if (c.Multiplier <= 0 || c.QuantityStep <= 0 || c.MinimumQuantity <= 0 || c.PriceTick <= 0 || c.MaintenanceMarginRate is < 0 or >= 1) reasons.Add("invalid_contract");
            if (r.EntryPrice <= 0 || r.StopPrice <= 0 || r.EntryFeeRate is < 0 or >= 1 || r.ExitFeeRate is < 0 or >= 1 || r.SlippageRate is < 0 or >= 1 || r.UserRisk <= 0 || r.CustomUserRisk is <= 0 || r.UserLeverage <= 0) reasons.Add("invalid_input");
            if (l.MaxRiskPercent <= 0 || l.MaxRiskPercent > 100 || l.MaxRiskUsdt <= 0 || l.MaxLeverage <= 0 || l.MaxDailyLoss <= 0 || l.MaxOpenRisk <= 0 || l.MaxPositions <= 0 || l.MaxExposure <= 0 || l.MinAvailableMargin < 0 || l.MaxPositionNotional <= 0) reasons.Add("invalid_limits");
            if (system.MaxRiskPercent <= 0 || system.MaxRiskPercent > 100 || system.MaxRiskUsdt <= 0 || system.MaxLeverage <= 0 || system.MaxDailyLoss <= 0 || system.MaxOpenRisk <= 0 || system.MaxPositions <= 0 || system.MaxExposure <= 0 || system.MinAvailableMargin < 0 || system.MaxPositionNotional <= 0) reasons.Add("invalid_system_limits");
            if (a.Balance < 0 || a.Equity < 0 || a.AvailableMargin < 0 || a.DailyLoss < 0 || a.OpenRisk < 0 || a.OpenPositions < 0 || a.Exposure < 0) reasons.Add("invalid_account");
            if (reasons.Count > 0) return Result();
            if ((r.MarginMode == MarginMode.Cross && !c.SupportsCross) || (r.MarginMode == MarginMode.Isolated && !c.SupportsIsolated)) reasons.Add("unsupported_margin_mode");
            if (r.Direction == TradeDirection.Long ? r.StopPrice >= r.EntryPrice : r.StopPrice <= r.EntryPrice) reasons.Add("invalid_stop");
            if (r.EntryPrice % c.PriceTick != 0 || r.StopPrice % c.PriceTick != 0) reasons.Add("invalid_price_tick");
            if (r.Mode != RiskMode.FixedUsdt && r.UserRisk > 100) reasons.Add("invalid_user_risk");
            if (a.DailyLoss >= l.MaxDailyLoss || a.DailyLoss >= system.MaxDailyLoss) reasons.Add("daily_loss_limit");
            if (a.OpenPositions >= l.MaxPositions || a.OpenPositions >= system.MaxPositions) reasons.Add("position_limit");
            if (a.AvailableMargin < Math.Max(l.MinAvailableMargin, system.MinAvailableMargin)) reasons.Add("minimum_margin");
            risk = Resolve(r.CustomUserRisk ?? r.UserRisk, r.ChannelRisk, r.Policy.RiskSource, r.Policy.MissingRisk, r.Policy.ExcessRisk, r.Mode == RiskMode.FixedUsdt ? l.MaxRiskUsdt : l.MaxRiskPercent, "risk", reasons, adjustments);
            leverage = Resolve(r.UserLeverage, r.ChannelLeverage, r.Policy.LeverageSource, r.Policy.MissingLeverage, r.Policy.ExcessLeverage, l.MaxLeverage, "leverage", reasons, adjustments);
            if (leverage > system.MaxLeverage) reasons.Add("system_leverage_limit");
            if (reasons.Count > 0 || risk is null || leverage is null) return Result();
            if (r.Mode != RiskMode.FixedUsdt && risk > system.MaxRiskPercent) reasons.Add("system_risk_percent_limit");
            if (reasons.Count > 0) return Result();
            budget = r.Mode switch { RiskMode.BalancePercent => Multiply(Multiply(a.Balance, risk.Value), .01m), RiskMode.EquityPercent => Multiply(Multiply(a.Equity, risk.Value), .01m), _ => risk.Value };
            if (r.Mode == RiskMode.FixedUsdt && (budget > Multiply(Multiply(a.Balance, l.MaxRiskPercent), .01m) || budget > Multiply(Multiply(a.Equity, l.MaxRiskPercent), .01m))) reasons.Add("risk_percent_limit");
            if (r.Mode == RiskMode.FixedUsdt && (budget > Multiply(Multiply(a.Balance, system.MaxRiskPercent), .01m) || budget > Multiply(Multiply(a.Equity, system.MaxRiskPercent), .01m))) reasons.Add("system_risk_percent_limit");
            if (budget <= 0 || budget > l.MaxRiskUsdt || budget > system.MaxRiskUsdt) { reasons.Add("risk_budget_limit"); return Result(); }
            if (reasons.Count > 0) return Result();
            var buy = r.Direction == TradeDirection.Long;
            var entry = Multiply(r.EntryPrice, Add(1m, buy ? r.SlippageRate : -r.SlippageRate));
            var exit = Multiply(r.StopPrice, Add(1m, buy ? -r.SlippageRate : r.SlippageRate));
            if (entry <= 0 || exit <= 0) { reasons.Add("invalid_slippage"); return Result(); }
            entry = RoundTick(entry, c.PriceTick, up: buy);
            exit = RoundTick(exit, c.PriceTick, up: !buy);
            if (entry <= 0 || exit <= 0) { reasons.Add("invalid_slippage"); return Result(); }
            // Slippage is already included in the two prices; each fee is charged once.
            var lossPerUnit = Multiply(Add(Add(Math.Abs(Add(entry, -exit)), Multiply(entry, r.EntryFeeRate)), Multiply(exit, r.ExitFeeRate)), c.Multiplier);
            if (lossPerUnit <= 0) { reasons.Add("invalid_unit_loss"); return Result(); }
            quantity = Multiply(decimal.Floor(budget.Value / lossPerUnit / c.QuantityStep), c.QuantityStep);
            if (quantity < c.MinimumQuantity || quantity <= 0) { reasons.Add("minimum_quantity"); return Result(); }
            loss = Multiply(quantity.Value, lossPerUnit);
            // Decimal division can round a quotient up to a step boundary.
            if (loss > budget)
            {
                quantity = Add(quantity.Value, -c.QuantityStep);
                if (quantity < c.MinimumQuantity || quantity <= 0) { reasons.Add("minimum_quantity"); return Result(); }
                loss = Multiply(quantity.Value, lossPerUnit);
            }
            notional = Multiply(Multiply(quantity.Value, c.Multiplier), entry);
            margin = notional / leverage.Value;
            if (loss > budget) reasons.Add("risk_budget_exceeded");
            if (Add(a.DailyLoss, loss.Value) > l.MaxDailyLoss || Add(a.DailyLoss, loss.Value) > system.MaxDailyLoss) reasons.Add("daily_loss_limit");
            if (Add(a.OpenRisk, loss.Value) > l.MaxOpenRisk || Add(a.OpenRisk, loss.Value) > system.MaxOpenRisk) reasons.Add("open_risk_limit");
            if (notional > l.MaxPositionNotional || notional > system.MaxPositionNotional) reasons.Add("position_notional_limit");
            if (Add(a.Exposure, notional.Value) > l.MaxExposure || Add(a.Exposure, notional.Value) > system.MaxExposure) reasons.Add("exposure_limit");
            if (Add(Add(margin.Value, Multiply(notional.Value, r.EntryFeeRate)), Math.Max(l.MinAvailableMargin, system.MinAvailableMargin)) > a.AvailableMargin) reasons.Add("insufficient_margin");
            if (margin > a.Balance) reasons.Add("insufficient_balance");
            return Result();
        }
        catch (OverflowException) { reasons.Add("arithmetic_overflow"); return Result(); }
        catch (DivideByZeroException) { reasons.Add("invalid_divisor"); return Result(); }
    }
    private static decimal RoundTick(decimal value, decimal tick, bool up)
    {
        var remainder = value % tick;
        return remainder == 0 ? value : up ? Add(value, Add(tick, -remainder)) : Add(value, -remainder);
    }

    // BigInteger verifies exact representation only; financial results remain decimals.
    // Reject silent decimal precision loss instead of understating prices, fees or loss.
    private static (BigInteger coefficient, int scale) Parts(decimal value)
    {
        var bits = decimal.GetBits(value);
        var coefficient = (BigInteger)(uint)bits[0] | ((BigInteger)(uint)bits[1] << 32) | ((BigInteger)(uint)bits[2] << 64);
        return ((bits[3] & int.MinValue) != 0 ? -coefficient : coefficient, (bits[3] >> 16) & 0xff);
    }
    private static void RequireExact(BigInteger coefficient, int scale, decimal result)
    {
        var (actual, actualScale) = Parts(result);
        if (coefficient * BigInteger.Pow(10, actualScale) != actual * BigInteger.Pow(10, scale)) throw new OverflowException();
    }
    private static decimal Multiply(decimal left, decimal right)
    {
        var result = left * right;
        var (l, ls) = Parts(left); var (r, rs) = Parts(right);
        RequireExact(l * r, ls + rs, result);
        return result;
    }
    private static decimal Add(decimal left, decimal right)
    {
        var result = left + right;
        var (l, ls) = Parts(left); var (r, rs) = Parts(right);
        var scale = Math.Max(ls, rs);
        RequireExact(l * BigInteger.Pow(10, scale - ls) + r * BigInteger.Pow(10, scale - rs), scale, result);
        return result;
    }
    private static decimal? Resolve(decimal user, decimal? channel, ValueSource source, MissingValueBehavior missing, ExcessValueBehavior excess, decimal maximum, string name, List<string> reasons, List<string> adjustments)
    {
        var value = user;
        if (source == ValueSource.ChannelSettings)
        {
            if (channel is null) { if (missing == MissingValueBehavior.Reject) { reasons.Add($"missing_channel_{name}"); return null; } adjustments.Add($"{name}_fallback_to_user"); }
            else value = channel.Value;
        }
        if (value <= 0) { reasons.Add($"invalid_{name}"); return null; }
        if (value > maximum)
        {
            if (source == ValueSource.ChannelSettings && channel.HasValue && excess == ExcessValueBehavior.CapToUserMaximum) { value = maximum; adjustments.Add($"{name}_capped_to_user_maximum"); }
            else { reasons.Add($"{name}_limit"); return null; }
        }
        return value;
    }
}





