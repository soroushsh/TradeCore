using TradeCore.Application.Paper;

namespace TradeCore.UnitTests;

public sealed class PaperTransactionGuardTests
{
    private static PaperTransactionPlan Plan()
    {
        var order=Guid.NewGuid(); var position=Guid.NewGuid(); var fill=Guid.NewGuid();
        return new(new(Guid.NewGuid(),Guid.NewGuid(),"operation","hash"),1,new(1000m,0m),new(999m,10m),
            [new(order,1m,0m,1m)],[new(position,1,0m,1m)],[new(fill,order,position,"fill",1m,1m,100m,1m,0m)],
            [new(Guid.NewGuid(),"fee",fill,-1m,0m),new(Guid.NewGuid(),"reserve",null,0m,10m)],[],[new(Guid.NewGuid(),"event","{}")],"{}");
    }
    [Fact] public void BalancedOrderAndFeePlanPasses() => Assert.Null(PaperTransactionGuard.Validate(Plan()));
    [Fact] public void BalanceAndMarginMustReconcile()
    {
        var p=Plan(); Assert.Equal("projection_mismatch",PaperTransactionGuard.Validate(p with { After=p.After with { Balance=1000m } }));
        Assert.Equal("projection_mismatch",PaperTransactionGuard.Validate(p with { After=p.After with { ReservedMargin=11m } }));
    }
    [Fact] public void MissingOrDuplicateFeePostingIsRejected()
    {
        var p=Plan(); Assert.Equal("fill_posting_mismatch",PaperTransactionGuard.Validate(p with { Postings=[p.Postings[1]] }));
        Assert.Equal("fill_posting_mismatch",PaperTransactionGuard.Validate(p with { Postings=[..p.Postings,new(Guid.NewGuid(),"duplicate",p.Fills[0].Id,-1m,0m)] }));
        Assert.Equal("fill_posting_mismatch",PaperTransactionGuard.Validate(p with { Postings=[p.Postings[0] with { BalanceChange=0m },p.Postings[1]] }));
    }
    [Fact] public void DuplicateFillsAndPostingsAreRejected()
    {
        var p=Plan(); Assert.Equal("invalid_fill",PaperTransactionGuard.Validate(p with { Fills=[p.Fills[0],p.Fills[0] with { Id=Guid.NewGuid() }] }));
        Assert.Equal("invalid_posting",PaperTransactionGuard.Validate(p with { Postings=[p.Postings[0],p.Postings[1] with { PostingKey="fee" }] }));
    }
    [Fact] public void FillQuantitiesMustMatchOrderAndPosition()
    {
        var p=Plan(); Assert.Equal("order_fill_mismatch",PaperTransactionGuard.Validate(p with { Orders=[p.Orders[0] with { FilledAfter=.5m }] }));
        Assert.Equal("position_fill_mismatch",PaperTransactionGuard.Validate(p with { Positions=[p.Positions[0] with { QuantityAfter=.5m }] }));
        Assert.Equal("invalid_position",PaperTransactionGuard.Validate(p with { Positions=[p.Positions[0] with { QuantityAfter=-1m }] }));
    }
    [Fact] public void UnknownFillAndExcessPrecisionFailClosed()
    {
        var p=Plan(); Assert.Equal("fill_posting_mismatch",PaperTransactionGuard.Validate(p with { Postings=[p.Postings[0] with { FillId=Guid.NewGuid() },p.Postings[1]] }));
        Assert.Equal("invalid_posting",PaperTransactionGuard.Validate(p with { Postings=[p.Postings[0] with { BalanceChange=-.00000000001m },p.Postings[1]] }));
        Assert.Equal("invalid_json",PaperTransactionGuard.Validate(p with { ReceiptJson="not-json" }));
    }
}
