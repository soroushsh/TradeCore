using TradeCore.Application.Risk;
namespace TradeCore.UnitTests;

public sealed class RiskCalculatorTests
{
    private readonly RiskCalculator calculator = new();
    private static RiskRequest Request() => new(TradeDirection.Long, RiskMode.BalancePercent, 1m, null, 10m, null, 100m, 90m, 0m, 0m, 0m, MarginMode.Isolated, new(), new(ContractKind.LinearUsdt, 1m, 0.1m, 0.1m, 0.1m, 0.005m, true, true), new(5m, 500m, 20m, 1000m, 2000m, 5, 100000m, 0m, 100000m, new(10m,1000m,50m,2000m,4000m,10,200000m,0m,200000m)), new(10000m, 9000m, 10000m, 0m, 0m, 0, 0m));
    [Fact] public void BalancePercentageAndLeverage() { var x=calculator.Preview(Request()); Assert.True(x.Accepted); Assert.Equal(100m,x.RiskBudget); Assert.Equal(10m,x.Quantity); Assert.Equal(100m,x.EstimatedLoss); Assert.Equal(100m,x.InitialMargin); var y=calculator.Preview(Request() with { UserLeverage=5m }); Assert.Equal(x.Quantity,y.Quantity); Assert.Equal(200m,y.InitialMargin); }
    [Fact] public void EquityPercentageAndFixedRisk() { Assert.Equal(90m,calculator.Preview(Request() with { Mode=RiskMode.EquityPercent }).RiskBudget); Assert.Equal(75m,calculator.Preview(Request() with { Mode=RiskMode.FixedUsdt,UserRisk=75m }).RiskBudget); }
    [Fact] public void ShortAndMultiplier() { var r=Request() with { Direction=TradeDirection.Short,StopPrice=110m,Contract=Request().Contract with { Multiplier=2m } }; var x=calculator.Preview(r); Assert.True(x.Accepted); Assert.Equal(5m,x.Quantity); Assert.Equal(100m,x.EstimatedLoss); }
    [Theory]
    [InlineData(TradeDirection.Long, 90)]
    [InlineData(TradeDirection.Short, 110)]
    public void AdverseTickRoundingPreventsReportedBudgetOverrun(TradeDirection direction, int stop)
    {
        var r = Request() with { Direction=direction, StopPrice=stop, SlippageRate=.01m, Contract=Request().Contract with { PriceTick=10m } };
        var x = calculator.Preview(r);
        Assert.True(x.Accepted);
        // The former quantity of 8.4 loses $252 at adverse tick-aligned prices.
        Assert.Equal(252m, 8.4m * 30m);
        Assert.Equal(100m, x.RiskBudget); Assert.Equal(3.3m, x.Quantity); Assert.Equal(99m, x.EstimatedLoss);
        Assert.True(x.EstimatedLoss <= x.RiskBudget);
    }
    [Theory]
    [InlineData(TradeDirection.Long, 90, "96.864", "352")]
    [InlineData(TradeDirection.Short, 110, "97.056", "288")]
    public void TickRoundingIncludesMultiplierAndFeesExactlyOnce(TradeDirection direction, int stop, string expectedLoss, string expectedNotional)
    {
        var r=Request() with { Direction=direction, StopPrice=stop, SlippageRate=.01m, EntryFeeRate=.001m, ExitFeeRate=.002m, Contract=Request().Contract with { PriceTick=10m, Multiplier=2m } };
        var x=calculator.Preview(r); Assert.True(x.Accepted); Assert.Equal(1.6m,x.Quantity);
        Assert.Equal(decimal.Parse(expectedLoss, System.Globalization.CultureInfo.InvariantCulture),x.EstimatedLoss);
        Assert.Equal(decimal.Parse(expectedNotional, System.Globalization.CultureInfo.InvariantCulture),x.PositionNotional);
        Assert.True(x.EstimatedLoss<=x.RiskBudget);
    }
    [Theory]
    [InlineData(TradeDirection.Long, 90, "0", "10")]
    [InlineData(TradeDirection.Short, 110, "0", "10")]
    [InlineData(TradeDirection.Long, 90, "0.01", "3.3")]
    [InlineData(TradeDirection.Short, 110, "0.01", "3.3")]
    public void ExactTickAndQuantityBoundaries(TradeDirection direction, int stop, string slippage, string expectedQuantity)
    {
        var r=Request() with { Direction=direction, StopPrice=stop, SlippageRate=decimal.Parse(slippage,System.Globalization.CultureInfo.InvariantCulture), Contract=Request().Contract with { PriceTick=10m } };
        var x=calculator.Preview(r); Assert.True(x.Accepted); Assert.Equal(decimal.Parse(expectedQuantity,System.Globalization.CultureInfo.InvariantCulture),x.Quantity);
        Assert.Equal(0m,x.Quantity % r.Contract.QuantityStep); Assert.True(x.EstimatedLoss<=x.RiskBudget);
    }
    [Theory]
    [InlineData(TradeDirection.Long, 90)] [InlineData(TradeDirection.Short, 110)]
    public void QuantityStepAndMinimumNeverExceedBudget(TradeDirection direction, int stop)
    {
        var r=Request() with { Direction=direction, StopPrice=stop, SlippageRate=.01m, Contract=Request().Contract with { PriceTick=10m, QuantityStep=.2m, MinimumQuantity=.2m } };
        var x=calculator.Preview(r); Assert.True(x.Accepted); Assert.Equal(3.2m,x.Quantity); Assert.Equal(96m,x.EstimatedLoss);
        Assert.Contains("minimum_quantity",calculator.Preview(r with { Contract=r.Contract with { MinimumQuantity=3.4m } }).Reasons);
    }
    [Theory]
    [InlineData(TradeDirection.Long, 1, 0.1)] [InlineData(TradeDirection.Short, 0.1, 1)]
    public void RoundedPriceMustRemainPositive(TradeDirection direction, decimal entry, decimal stop)
    {
        var r=Request() with { Direction=direction, EntryPrice=entry, StopPrice=stop, SlippageRate=.01m, Contract=Request().Contract with { PriceTick=.1m } };
        Assert.Contains("invalid_slippage",calculator.Preview(r).Reasons);
    }
    [Fact] public void PrecisionLossIsRejectedInsteadOfUnderstatingRisk()
    {
        var r=Request() with { SlippageRate=.0000000000000000000000000001m };
        Assert.Contains("arithmetic_overflow",calculator.Preview(r).Reasons);
    }
    [Theory]
    [InlineData(TradeDirection.Long, 90)] [InlineData(TradeDirection.Short, 110)]
    public void FractionalTicksAndStepsStayWithinBudget(TradeDirection direction, int stop)
    {
        foreach (var tick in new[] { .1m, .25m, 1m, 10m })
        foreach (var slip in new[] { 0m, .0001m, .01m, .025m })
        foreach (var step in new[] { .1m, .2m, .3m, 1m })
        {
            var r=Request() with { Direction=direction, StopPrice=stop, SlippageRate=slip, EntryFeeRate=.001m, ExitFeeRate=.002m, Contract=Request().Contract with { PriceTick=tick, QuantityStep=step, MinimumQuantity=step, Multiplier=2m } };
            var x=calculator.Preview(r);
            Assert.True(x.Accepted, string.Join(",",x.Reasons));
            var rawEntry=r.EntryPrice*(direction==TradeDirection.Long ? 1+slip : 1-slip);
            var rawExit=r.StopPrice*(direction==TradeDirection.Long ? 1-slip : 1+slip);
            var entry=(direction==TradeDirection.Long ? decimal.Ceiling(rawEntry/tick) : decimal.Floor(rawEntry/tick))*tick;
            var exit=(direction==TradeDirection.Long ? decimal.Floor(rawExit/tick) : decimal.Ceiling(rawExit/tick))*tick;
            var actualLoss=x.Quantity!.Value*r.Contract.Multiplier*(Math.Abs(entry-exit)+entry*r.EntryFeeRate+exit*r.ExitFeeRate);
            Assert.Equal(actualLoss,x.EstimatedLoss); Assert.True(actualLoss<=x.RiskBudget); Assert.Equal(0m,x.Quantity%step);
        }
    }
    [Fact] public void LongFeesSlippageAndMultiplierHaveExpectedValues()
    {
        var r=Request() with { EntryFeeRate=.001m, ExitFeeRate=.001m, SlippageRate=.01m, Contract=Request().Contract with { Multiplier=2m } };
        var x=calculator.Preview(r); Assert.True(x.Accepted); Assert.Equal(4.1m,x.Quantity); Assert.Equal(99.13882m,x.EstimatedLoss); Assert.Equal(828.2m,x.PositionNotional); Assert.Equal(82.82m,x.InitialMargin);
    }
    [Fact] public void ShortFeesSlippageAndMultiplierHaveExpectedValues()
    {
        var r=Request() with { Direction=TradeDirection.Short, StopPrice=110m, EntryFeeRate=.001m, ExitFeeRate=.001m, SlippageRate=.01m, Contract=Request().Contract with { Multiplier=2m } };
        var x=calculator.Preview(r); Assert.True(x.Accepted); Assert.Equal(4m,x.Quantity); Assert.Equal(98.4808m,x.EstimatedLoss); Assert.Equal(792m,x.PositionNotional); Assert.Equal(79.2m,x.InitialMargin);
    }
    [Fact] public void FeesSlippageAndStepNeverIncreaseRisk() { var r=Request() with { EntryFeeRate=.001m,ExitFeeRate=.001m,SlippageRate=.001m,Contract=Request().Contract with { QuantityStep=.3m,MinimumQuantity=.3m } }; var x=calculator.Preview(r); Assert.True(x.Accepted); Assert.True(x.EstimatedLoss<=x.RiskBudget); Assert.True(x.Quantity<10m); Assert.Equal(0m,x.Quantity%.3m); }
    [Theory] [InlineData(99, false)] [InlineData(90, true)] [InlineData(100, false)] [InlineData(110, false)] public void StopDistanceAndTick(int stop,bool expected) { var r=Request() with { StopPrice=stop, Contract=Request().Contract with { PriceTick=10m } }; Assert.Equal(expected,calculator.Preview(r).Accepted); }
    [Fact] public void RejectsMinimumAndInsufficientFunds() { var r=Request(); Assert.Contains("minimum_quantity",calculator.Preview(r with { Contract=r.Contract with { MinimumQuantity=11m } }).Reasons); Assert.Contains("insufficient_margin",calculator.Preview(r with { Account=r.Account with { AvailableMargin=99m } }).Reasons); Assert.Contains("insufficient_balance",calculator.Preview(r with { Mode=RiskMode.EquityPercent, Account=r.Account with { Balance=1m }, UserLeverage=1m }).Reasons); }
    [Fact] public void EnforcesSafetyLimits() { var r=Request(); Assert.Contains("system_leverage_limit",calculator.Preview(r with { UserLeverage=15m,Limits=r.Limits with { System=r.Limits.System with { MaxLeverage=10m } } }).Reasons); Assert.Contains("daily_loss_limit",calculator.Preview(r with { Account=r.Account with { DailyLoss=950m } }).Reasons); Assert.Contains("open_risk_limit",calculator.Preview(r with { Account=r.Account with { OpenRisk=1990m } }).Reasons); Assert.Contains("position_limit",calculator.Preview(r with { Account=r.Account with { OpenPositions=5 } }).Reasons); Assert.Contains("exposure_limit",calculator.Preview(r with { Account=r.Account with { Exposure=99999m } }).Reasons); Assert.Contains("position_notional_limit",calculator.Preview(r with { Limits=r.Limits with { MaxPositionNotional=500m } }).Reasons); }
    [Fact] public void PoliciesAreIndependentAndAuditAdjustments() { var r=Request() with { ChannelRisk=2m,ChannelLeverage=40m,Policy=new(RiskSource:ValueSource.ChannelSettings,LeverageSource:ValueSource.UserSettings) }; var x=calculator.Preview(r); Assert.True(x.Accepted); Assert.Equal(2m,x.AppliedRisk); Assert.Equal(10m,x.AppliedLeverage); Assert.Equal(40m,x.OriginalChannelLeverage); var y=calculator.Preview(r with { Policy=r.Policy with { LeverageSource=ValueSource.ChannelSettings,ExcessLeverage=ExcessValueBehavior.CapToUserMaximum } }); Assert.Equal(20m,y.AppliedLeverage); Assert.Contains("leverage_capped_to_user_maximum",y.Adjustments); }
    [Fact] public void MissingOrExcessChannelValuesAreExplicit() { var r=Request() with { Policy=new(RiskSource:ValueSource.ChannelSettings) }; Assert.Contains("risk_fallback_to_user",calculator.Preview(r).Adjustments); Assert.Contains("missing_channel_risk",calculator.Preview(r with { Policy=r.Policy with { MissingRisk=MissingValueBehavior.Reject } }).Reasons); Assert.Contains("risk_limit",calculator.Preview(r with { ChannelRisk=6m }).Reasons); Assert.Equal(5m,calculator.Preview(r with { ChannelRisk=6m,Policy=r.Policy with { ExcessRisk=ExcessValueBehavior.CapToUserMaximum } }).AppliedRisk); }
    [Fact] public void SystemLimitsAndCustomRiskCannotBeBypassed()
    {
        var r=Request();
        var custom=calculator.Preview(r with { CustomUserRisk=2m }); Assert.True(custom.Accepted); Assert.Equal(1m,custom.UserRisk); Assert.Equal(2m,custom.CustomUserRisk); Assert.Equal(200m,custom.RiskBudget);
        var sys=r.Limits.System with { MaxRiskPercent=1.5m }; Assert.Contains("system_risk_percent_limit",calculator.Preview(r with { CustomUserRisk=2m, Limits=r.Limits with { System=sys } }).Reasons);
        sys=r.Limits.System with { MaxOpenRisk=50m }; Assert.Contains("open_risk_limit",calculator.Preview(r with { Limits=r.Limits with { System=sys } }).Reasons);
        sys=r.Limits.System with { MaxDailyLoss=50m }; Assert.Contains("daily_loss_limit",calculator.Preview(r with { Limits=r.Limits with { System=sys } }).Reasons);
        sys=r.Limits.System with { MaxPositionNotional=500m }; Assert.Contains("position_notional_limit",calculator.Preview(r with { Limits=r.Limits with { System=sys } }).Reasons);
        sys=r.Limits.System with { MinAvailableMargin=9999m }; Assert.Contains("insufficient_margin",calculator.Preview(r with { Limits=r.Limits with { System=sys } }).Reasons);
    }
    [Fact] public void InvalidInputsAndOverflowFailClosed() { var r=Request(); Assert.Contains("unsupported_margin_mode",calculator.Preview(r with { Contract=r.Contract with { SupportsIsolated=false } }).Reasons); Assert.Contains("risk_percent_limit",calculator.Preview(r with { Mode=RiskMode.FixedUsdt, UserRisk=100m, Account=r.Account with { Equity=1000m } }).Reasons); Assert.False(calculator.Preview(r with { Direction=TradeDirection.Unknown }).Accepted); Assert.False(calculator.Preview(r with { Contract=r.Contract with { QuantityStep=0m } }).Accepted); Assert.False(calculator.Preview(r with { Contract=r.Contract with { Kind=(ContractKind)99 } }).Accepted); Assert.Contains("arithmetic_overflow",calculator.Preview(r with { Account=r.Account with { Balance=decimal.MaxValue }, UserRisk=5m }).Reasons); }
}






