using TradeCore.Exchange.Abstractions;
using TradeCore.Exchange.Paper;
namespace TradeCore.UnitTests;
public sealed class PaperOrderStateMachineTests
{
    [Theory] [InlineData(OrderState.Pending,OrderState.New,true)] [InlineData(OrderState.Pending,OrderState.Rejected,true)] [InlineData(OrderState.New,OrderState.PartiallyFilled,true)] [InlineData(OrderState.PartiallyFilled,OrderState.Filled,true)] [InlineData(OrderState.PartiallyFilled,OrderState.Cancelled,true)] [InlineData(OrderState.Filled,OrderState.New,false)] [InlineData(OrderState.Cancelled,OrderState.Filled,false)] [InlineData(OrderState.Rejected,OrderState.New,false)] [InlineData(OrderState.Expired,OrderState.New,false)]
    public void OnlyLegalTransitionsAreAllowed(OrderState from,OrderState to,bool expected) => Assert.Equal(expected,PaperOrderStateMachine.CanTransition(from,to));
}
