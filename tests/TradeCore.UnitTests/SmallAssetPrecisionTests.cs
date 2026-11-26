using System.Globalization;
using TradeCore.Application.Paper;
using TradeCore.Application.Risk;
using TradeCore.Exchange.Abstractions;
using TradeCore.Exchange.Paper;
using RiskMarginMode = TradeCore.Application.Risk.MarginMode;

namespace TradeCore.UnitTests;

public sealed class SmallAssetPrecisionTests
{
    private static decimal D(string value) => decimal.Parse(value, CultureInfo.InvariantCulture);

    // Synthetic server-side fixtures, not metadata for any real exchange instrument.
    private static PaperInstrumentSnapshot Instrument(decimal tick, decimal step, decimal minimumQuantity, decimal minimumNotional) =>
        new("deterministic-precision-fixture-v1", new("TEST-SMALL", "USDT", true, 1m, step, minimumQuantity,
            tick, .001m, .002m, .01m, null, false, true), minimumNotional);

    [Theory]
    [InlineData("0.002", "0.0018", "0.0022", "0.000001")]
    [InlineData("0.00001", "0.000009", "0.000011", "0.00000001")]
    [InlineData("0.00000035", "0.00000030", "0.00000040", "0.00000001")]
    [InlineData("0.00000000000035", "0.00000000000030", "0.00000000000040", "0.00000000000001")]
    public void EntryStopAndTargetsUseInstrumentTickIndependentlyOfQuantityStep(string entry, string stop, string target, string tick)
    {
        var snapshot = Instrument(D(tick), .000002m, .000004m, .0000000000000000000000000001m);
        var result = PaperInstrumentPrecision.ValidateEntry(snapshot, .000006m, D(entry), D(stop), [D(target)]);
        Assert.True(result.Accepted, result.Reason);
        Assert.Equal(.000006m * D(entry), result.Notional);
        Assert.NotEqual(snapshot.Contract.PriceTick, snapshot.Contract.QuantityStep);
    }

    [Fact]
    public void LowestDecimalPricesRemainPositiveWithoutTwoDecimalRounding()
    {
        const decimal tick = .0000000000000000000000000001m;
        var result = PaperInstrumentPrecision.ValidateEntry(Instrument(tick, 1m, 1m, tick), 1m, 2m * tick, tick, [3m * tick]);
        Assert.True(result.Accepted, result.Reason);
        Assert.Equal(2m * tick, result.Notional);
    }

    [Fact]
    public void EntryMinimumsAndQuantityStepAreEnforcedSeparately()
    {
        var snapshot = Instrument(.00000001m, .000002m, .000004m, .0000000000014m);
        Assert.Equal("invalid_quantity_step", PaperInstrumentPrecision.ValidateEntry(snapshot, .000003m, .00000035m, .00000030m, []).Reason);
        Assert.Equal("minimum_quantity", PaperInstrumentPrecision.ValidateEntry(snapshot, .000002m, .00000035m, .00000030m, []).Reason);
        Assert.True(PaperInstrumentPrecision.ValidateEntry(snapshot, .000004m, .00000035m, .00000030m, []).Accepted);
        Assert.Equal("minimum_notional", PaperInstrumentPrecision.ValidateEntry(snapshot with { MinimumNotional = .00000000000140000001m },
            .000004m, .00000035m, .00000030m, []).Reason);
    }

    [Fact]
    public void MinimumNotionalIncludesContractMultiplierExactlyOnce()
    {
        var snapshot = Instrument(.00000001m, 1m, 1m, .70m);
        snapshot = snapshot with { Contract = snapshot.Contract with { Multiplier = 2m } };
        var result = PaperInstrumentPrecision.ValidateEntry(snapshot, 1000000m, .00000035m, .00000030m, []);
        Assert.True(result.Accepted, result.Reason);
        Assert.Equal(.70m, result.Notional);
        Assert.Equal("minimum_notional", PaperInstrumentPrecision.ValidateEntry(snapshot, 999999m, .00000035m, .00000030m, []).Reason);
    }

    [Fact]
    public void MinimumNotionalIsRecheckedAtTheAdverseEntryPrice()
    {
        var snapshot = Instrument(.00000001m, 1m, 1m, .35m);
        Assert.True(PaperInstrumentPrecision.ValidateEntry(snapshot, 1000000m, .00000035m, .00000040m, []).Accepted);
        var match = PaperMarketSimulator.TryMatch(new(.00000035m, 1000000m), OrderKind.Market, false,
            null, 1000000m, 1m, .00000001m, .01m);
        Assert.NotNull(match);
        Assert.Equal(.00000034m, match.Price);
        Assert.Equal("minimum_notional", PaperInstrumentPrecision.ValidateEntry(snapshot, match.Quantity, match.Price, .00000040m, []).Reason);
    }

    [Fact]
    public void NonPowerOfTenTicksAndStepsRequireActualMultiples()
    {
        var snapshot = Instrument(.00000003m, .000003m, .000006m, .000000000000001m);
        Assert.True(PaperInstrumentPrecision.ValidateEntry(snapshot, .000009m, .00000036m, .00000030m, [.00000042m]).Accepted);
        Assert.Equal("invalid_price_tick", PaperInstrumentPrecision.ValidateEntry(snapshot, .000009m, .00000035m, .00000030m, []).Reason);
        Assert.Equal("invalid_quantity_step", PaperInstrumentPrecision.ValidateEntry(snapshot, .000008m, .00000036m, .00000030m, []).Reason);
    }

    [Fact]
    public void UnalignedEntryStopOrTargetIsRejectedWithoutRoundingTheInput()
    {
        var snapshot = Instrument(.00000001m, .000001m, .000001m, .00000000000001m);
        Assert.Equal("invalid_price_tick", PaperInstrumentPrecision.ValidateEntry(snapshot, .000001m, .000000351m, .00000030m, []).Reason);
        Assert.Equal("invalid_price_tick", PaperInstrumentPrecision.ValidateEntry(snapshot, .000001m, .00000035m, .000000301m, []).Reason);
        Assert.Equal("invalid_price_tick", PaperInstrumentPrecision.ValidateEntry(snapshot, .000001m, .00000035m, .00000030m, [.000000401m]).Reason);
    }

    [Fact]
    public void MissingOrInvalidMetadataNeverUsesGuessedMinimums()
    {
        var snapshot = Instrument(.00000001m, .000001m, .000001m, .00000000000001m);
        foreach (var invalid in new[] { snapshot with { MetadataVersion = "" }, snapshot with { MinimumNotional = 0m },
            snapshot with { Contract = snapshot.Contract with { PriceTick = 0m } },
            snapshot with { Contract = snapshot.Contract with { QuantityStep = 0m } },
            snapshot with { Contract = snapshot.Contract with { MinimumQuantity = 0m } },
            snapshot with { Contract = snapshot.Contract with { Multiplier = 0m } },
            snapshot with { Contract = snapshot.Contract with { EntryFeeRate = 1m } } })
            Assert.Equal("invalid_instrument_metadata", PaperInstrumentPrecision.ValidateEntry(invalid, .000001m, .00000035m, .00000030m, []).Reason);
    }

    [Fact]
    public void UnrepresentableNotionalFailsInsteadOfBecomingZeroOrRoundingUpToTheMinimum()
    {
        const decimal tiny = .000000000000000001m;
        var snapshot = Instrument(tiny, tiny, tiny, .0000000000000000000000000001m);
        Assert.Equal("unsupported_decimal_precision", PaperInstrumentPrecision.ValidateEntry(snapshot, tiny, tiny, tiny, []).Reason);
        snapshot = Instrument(1m, 1m, 1m, 1m) with { Contract = Instrument(1m, 1m, 1m, 1m).Contract with { Multiplier = 2m } };
        Assert.Equal("unsupported_decimal_precision", PaperInstrumentPrecision.ValidateEntry(snapshot, decimal.MaxValue, 1m, 1m, []).Reason);
    }

    [Fact]
    public void ExactCalculationDoesNotAuthorizeUnsupportedPersistence()
    {
        var result = PaperInstrumentPrecision.ValidateEntry(Instrument(.00000001m, .000001m, .000001m, .00000000000001m),
            .000001m, .00000035m, .00000030m, [.00000040m]);
        Assert.True(result.Accepted);
        Assert.Equal(.00000000000035m, result.Notional);
        Assert.False(PaperDecimal.IsSupported(result.Notional!.Value));
        Assert.False(PaperDecimal.IsSupported(.00000000000035m));
    }

    [Theory]
    [InlineData(true, "0.00000036")]
    [InlineData(false, "0.00000034")]
    public void MatcherPreservesTinyPricesSlippageAndPartialQuantitySteps(bool buy, string expected)
    {
        var frame = new PaperMarketSimulator.Frame(.00000035m, .0000055m);
        var match = PaperMarketSimulator.TryMatch(frame, OrderKind.Market, buy, null, .000008m, .000002m, .00000001m, .01m);
        Assert.NotNull(match);
        Assert.Equal(D(expected), match.Price);
        Assert.Equal(.000004m, match.Quantity);
        Assert.True(match.Quantity <= frame.AvailableQuantity);
        Assert.Equal(match, PaperMarketSimulator.TryMatch(frame, OrderKind.Market, buy, null, .000008m, .000002m, .00000001m, .01m));
        Assert.Null(PaperMarketSimulator.TryMatch(frame, OrderKind.Limit, buy, .00000035m, .000008m, .000002m, .00000001m, .01m));
        Assert.Equal(match, PaperMarketSimulator.TryMatch(frame, OrderKind.Limit, buy, D(expected), .000008m, .000002m, .00000001m, .01m));
    }

    [Fact]
    public void UnrepresentableSlippageIsRejectedBeforeMatching()
    {
        const decimal tick = .0000000000000000000000000001m;
        Assert.Throws<ArithmeticException>(() => PaperMarketSimulator.TryMatch(new(2m * tick, 1m),
            OrderKind.Market, true, null, 1m, 1m, tick, .01m));
    }

    private static RiskRequest Risk(TradeDirection direction, decimal entry, decimal tick, decimal budget) =>
        new(direction, RiskMode.FixedUsdt, budget, null, 10m, null, entry,
            entry * (direction == TradeDirection.Long ? .9m : 1.1m), .001m, .002m, .01m, RiskMarginMode.Isolated,
            new(), new(ContractKind.LinearUsdt, 2m, .000001m, .000001m, tick, null, false, true),
            new(5m, 500m, 20m, 1000m, 2000m, 5, 100000m, 0m, 100000m,
                new(10m, 1000m, 50m, 2000m, 4000m, 10, 200000m, 0m, 200000m)),
            new(10000m, 9000m, 10000m, 0m, 0m, 0, 0m));

    [Theory]
    [InlineData("0.002", "0.000001")]
    [InlineData("0.00001", "0.00000001")]
    [InlineData("0.00000035", "0.000000001")]
    [InlineData("0.00000000000035", "0.000000000000001")]
    public void UnchangedRiskCalculatorKeepsBothSidesWithinBudgetAtSmallPrices(string price, string tick)
    {
        foreach (var direction in new[] { TradeDirection.Long, TradeDirection.Short })
            AssertRiskBudget(Risk(direction, D(price), D(tick), 100m));
    }

    [Theory]
    [InlineData(TradeDirection.Long)]
    [InlineData(TradeDirection.Short)]
    public void TinyRiskBudgetProducesSmallAlignedQuantitiesWithoutOverrunning(TradeDirection direction)
    {
        var request = Risk(direction, .00000035m, .000000001m, .000000000001m);
        var result = AssertRiskBudget(request);
        Assert.InRange(result.Quantity!.Value, .000001m, .0001m);
    }

    private static RiskDecision AssertRiskBudget(RiskRequest request)
    {
        var result = new RiskCalculator().Preview(request);
        Assert.True(result.Accepted, string.Join(",", result.Reasons));
        var buy = request.Direction == TradeDirection.Long;
        var tick = request.Contract.PriceTick;
        var entry = request.EntryPrice * (buy ? 1m + request.SlippageRate : 1m - request.SlippageRate);
        var exit = request.StopPrice * (buy ? 1m - request.SlippageRate : 1m + request.SlippageRate);
        entry = (buy ? decimal.Ceiling(entry / tick) : decimal.Floor(entry / tick)) * tick;
        exit = (buy ? decimal.Floor(exit / tick) : decimal.Ceiling(exit / tick)) * tick;
        var unitLoss = request.Contract.Multiplier * (Math.Abs(entry - exit) + entry * request.EntryFeeRate + exit * request.ExitFeeRate);
        Assert.Equal(result.Quantity!.Value * unitLoss, result.EstimatedLoss);
        Assert.True(result.EstimatedLoss <= result.RiskBudget);
        Assert.True((result.Quantity.Value + request.Contract.QuantityStep) * unitLoss > result.RiskBudget);
        Assert.Equal(0m, result.Quantity.Value % request.Contract.QuantityStep);
        return result;
    }

    [Theory]
    [InlineData(TradeDirection.Long)]
    [InlineData(TradeDirection.Short)]
    public void ExtremelySmallFeesRemainInTheRiskLossEstimate(TradeDirection direction)
    {
        var request = Risk(direction, .00000035m, .000000001m, .000000000001m) with
            { EntryFeeRate = .0000000000001m, ExitFeeRate = .0000000000001m };
        var result = AssertRiskBudget(request);
        var withoutFees = new RiskCalculator().Preview(request with { EntryFeeRate = 0m, ExitFeeRate = 0m });
        Assert.True(withoutFees.Accepted);
        Assert.Equal(result.Quantity, withoutFees.Quantity);
        Assert.True(result.EstimatedLoss > withoutFees.EstimatedLoss);
    }

    [Theory]
    [InlineData(TradeDirection.Long)]
    [InlineData(TradeDirection.Short)]
    public void UnrepresentableFeesAreRejectedRatherThanDroppedFromRisk(TradeDirection direction)
    {
        var request = Risk(direction, .00000035m, .000000001m, .000000000001m) with
            { EntryFeeRate = .0000000000000000000001m };
        var result = new RiskCalculator().Preview(request);
        Assert.False(result.Accepted);
        Assert.Contains("arithmetic_overflow", result.Reasons);
    }

    [Theory]
    [InlineData(TradeDirection.Long)]
    [InlineData(TradeDirection.Short)]
    public void SmallPriceStopAndTargetFillsPreserveOcoCoverageAndReduceOnlyQuantities(TradeDirection direction)
    {
        var validator = new PositionActionValidator();
        var owner = Guid.NewGuid(); var position = Guid.NewGuid(); var stopId = Guid.NewGuid(); var targetId = Guid.NewGuid();
        var side = direction == TradeDirection.Long ? ClosingSide.Sell : ClosingSide.Buy;
        var stop = direction == TradeDirection.Long ? .00000030m : .00000040m;
        var target = direction == TradeDirection.Long ? .00000040m : .00000030m;
        var state = new PositionActionState(owner, position, 1, direction, true, .000006m, .000002m, .00000001m, []);
        PositionActionState Apply(PositionActionRequest request)
        {
            var result = validator.Validate(state, request);
            Assert.True(result.Accepted, result.Reason);
            return result.NextState!;
        }
        state = Apply(new(owner, position, state.Version, "stop", PositionActionKind.AddProtection, side,
            .000006m, stopId, ProtectionKind.StopLoss, stop, .00000035m));
        state = Apply(new(owner, position, state.Version, "target", PositionActionKind.AddProtection, side,
            .000006m, targetId, ProtectionKind.TakeProfit, target, .00000035m));
        state = Apply(new(owner, position, state.Version, "partial-target", PositionActionKind.ExecuteProtection, side,
            .000002m, targetId, MarketPrice: target));
        Assert.Equal(.000004m, state.Quantity);
        Assert.All(state.Protections, p => Assert.Equal(.000004m, p.Quantity));
        state = Apply(new(owner, position, state.Version, "remaining-stop", PositionActionKind.ExecuteProtection, side,
            .000004m, stopId, MarketPrice: stop));
        Assert.False(state.IsOpen);
        Assert.Equal(0m, state.Quantity);
        Assert.Equal(ProtectionStatus.Cancelled, state.Protections.Single(p => p.Id == targetId).Status);
        Assert.Equal(ProtectionStatus.Filled, state.Protections.Single(p => p.Id == stopId).Status);
    }
}
