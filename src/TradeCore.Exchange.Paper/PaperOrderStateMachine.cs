using TradeCore.Exchange.Abstractions;
namespace TradeCore.Exchange.Paper;

/// <summary>Allowed transitions for simulated orders. Terminal orders cannot be reopened.</summary>
public static class PaperOrderStateMachine
{
    public static bool CanTransition(OrderState current, OrderState next) => current switch {
        OrderState.Pending => next is OrderState.New or OrderState.Rejected,
        OrderState.New => next is OrderState.PartiallyFilled or OrderState.Filled or OrderState.Cancelled or OrderState.Expired,
        OrderState.PartiallyFilled => next is OrderState.PartiallyFilled or OrderState.Filled or OrderState.Cancelled or OrderState.Expired,
        _ => false
    };
}
