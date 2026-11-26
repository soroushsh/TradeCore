using TradeCore.Exchange.Abstractions;
using TradeCore.Exchange.Paper;
using static TradeCore.Exchange.Paper.PaperMarketSimulator;

namespace TradeCore.UnitTests;

public sealed class PaperMarketSimulatorTests
{
    [Theory]
    [InlineData(true, 110)]
    [InlineData(false, 90)]
    public void MarketOrdersUseAdverseTickAlignedPrices(bool isBuy, int expectedPrice)
    {
        var match=TryMatch(new Frame(100m, 1.25m), OrderKind.Market, isBuy, null, 3m, .1m, 10m, .01m);
        Assert.NotNull(match); Assert.Equal(expectedPrice, match.Price); Assert.Equal(1.2m, match.Quantity);
    }

    [Theory]
    [InlineData(true, 109, false)] [InlineData(true, 110, true)]
    [InlineData(false, 91, false)] [InlineData(false, 90, true)]
    public void LimitsNeverFillAtWorsePrices(bool isBuy, int limit, bool fills)
    {
        // A one-unit tick makes all four limits valid, while the slippage itself is ten units.
        var match=TryMatch(new Frame(100m, 2m), OrderKind.Limit, isBuy, limit, 2m, .1m, 1m, .1m);
        Assert.Equal(fills,match is not null);
    }

    [Fact] public void NoFillWhenLiquidityIsBelowOneStep()
        => Assert.Null(TryMatch(new Frame(100m,.09m), OrderKind.Market, true, null, 1m,.1m,.1m,0m));

    [Fact] public void IdenticalInputsProduceIdenticalPartialFills()
    {
        var frame=new Frame(100m,1.25m);
        Assert.Equal(TryMatch(frame,OrderKind.Market,true,null,3m,.1m,.1m,.001m), TryMatch(frame,OrderKind.Market,true,null,3m,.1m,.1m,.001m));
    }

    [Fact] public void InvalidAndUnrepresentablePricesAreRejected()
    {
        Assert.Throws<ArgumentException>(()=>TryMatch(new Frame(100.1m,1m),OrderKind.Market,true,null,1m,.1m,1m,0m));
        Assert.Throws<ArithmeticException>(()=>TryMatch(new Frame(100.1m,1m),OrderKind.Market,true,null,1m,.1m,.1m,.0000000000000000000000000001m));
        Assert.Throws<ArithmeticException>(()=>TryMatch(new Frame(.1m,1m),OrderKind.Market,false,null,1m,.1m,.1m,.01m));
    }
}
