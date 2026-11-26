using TradeCore.Application.Risk;

namespace TradeCore.UnitTests;

public sealed class PositionActionTests
{
    private readonly Guid owner=Guid.NewGuid(), position=Guid.NewGuid();
    private readonly PositionActionValidator validator=new();
    private PositionActionState State(TradeDirection direction=TradeDirection.Long) => new(owner,position,1,direction,true,10m,.1m,1m,[]);
    private PositionActionRequest Close(PositionActionState state, decimal quantity, string key="close") =>
        new(owner,position,state.Version,key,PositionActionKind.Close,state.Direction==TradeDirection.Long ? ClosingSide.Sell : ClosingSide.Buy,quantity);
    private PositionActionRequest Add(PositionActionState state, ProtectionKind kind, decimal trigger, decimal qty, Guid id) =>
        new(owner,position,state.Version,id.ToString(),PositionActionKind.AddProtection,state.Direction==TradeDirection.Long ? ClosingSide.Sell : ClosingSide.Buy,qty,id,kind,trigger,100m);
    private PositionActionState Apply(PositionActionState state, PositionActionRequest request)
    {
        var result=validator.Validate(state,request); Assert.True(result.Accepted,result.Reason); return result.NextState!;
    }

    [Theory] [InlineData(TradeDirection.Long)] [InlineData(TradeDirection.Short)]
    public void PartialAndFullClosesOnlyReduceExposure(TradeDirection direction)
    {
        var state=State(direction); state=Apply(state,Close(state,3m)); Assert.Equal(7m,state.Quantity); Assert.True(state.IsOpen);
        state=Apply(state,Close(state,7m,"full")); Assert.Equal(0m,state.Quantity); Assert.False(state.IsOpen);
        Assert.Equal("position_closed",validator.Validate(state,Close(state,1m)).Reason);
    }
    [Theory] [InlineData(TradeDirection.Long)] [InlineData(TradeDirection.Short)]
    public void OwnershipDirectionVersionAndQuantityAreEnforced(TradeDirection direction)
    {
        var state=State(direction); var req=Close(state,1m);
        Assert.Equal("not_found",validator.Validate(state,req with { UserId=Guid.NewGuid() }).Reason);
        Assert.Equal("version_conflict",validator.Validate(state,req with { ExpectedVersion=0 }).Reason);
        Assert.Equal("invalid_closing_side",validator.Validate(state,req with { Side=direction==TradeDirection.Long ? ClosingSide.Buy : ClosingSide.Sell }).Reason);
        Assert.Equal("invalid_close_quantity",validator.Validate(state,req with { Quantity=10.1m }).Reason);
        Assert.Equal("invalid_close_quantity",validator.Validate(state,req with { Quantity=.05m }).Reason);
    }
    [Theory] [InlineData(TradeDirection.Long,90,110)] [InlineData(TradeDirection.Short,110,90)]
    public void TriggersAndClosingSidesArePositionAware(TradeDirection direction, int stop, int take)
    {
        var state=State(direction); var sl=Add(state,ProtectionKind.StopLoss,stop,10m,Guid.NewGuid());
        Assert.Equal("invalid_trigger",validator.Validate(state,sl with { TriggerPrice=take }).Reason);
        Assert.Equal("invalid_closing_side",validator.Validate(state,sl with { Side=direction==TradeDirection.Long ? ClosingSide.Buy : ClosingSide.Sell }).Reason);
        state=Apply(state,sl); state=Apply(state,Add(state,ProtectionKind.TakeProfit,take,5m,Guid.NewGuid()));
        Assert.Equal(2,state.Protections.Count);
    }
    [Fact] public void MultipleTargetsAndStopAreClampedOnPartialExecution()
    {
        var state=State(); var sl=Guid.NewGuid(); var tp1=Guid.NewGuid(); var tp2=Guid.NewGuid();
        state=Apply(state,Add(state,ProtectionKind.StopLoss,90m,10m,sl));
        state=Apply(state,Add(state,ProtectionKind.TakeProfit,110m,4m,tp1));
        state=Apply(state,Add(state,ProtectionKind.TakeProfit,120m,6m,tp2));
        var fill=new PositionActionRequest(owner,position,state.Version,"tp-fill",PositionActionKind.ExecuteProtection,ClosingSide.Sell,4m,tp1,MarketPrice:110m);
        Assert.Equal("not_triggered",validator.Validate(state,fill with { MarketPrice=109m }).Reason);
        state=Apply(state,fill); Assert.Equal(6m,state.Quantity);
        Assert.Equal(ProtectionStatus.Filled,state.Protections.Single(x=>x.Id==tp1).Status);
        Assert.Equal(6m,state.Protections.Single(x=>x.Id==sl).Quantity);
        Assert.Equal(6m,state.Protections.Single(x=>x.Id==tp2).Quantity);
        var stop=new PositionActionRequest(owner,position,state.Version,"sl-fill",PositionActionKind.ExecuteProtection,ClosingSide.Sell,6m,sl,MarketPrice:90m);
        state=Apply(state,stop); Assert.False(state.IsOpen);
        Assert.Equal(ProtectionStatus.Cancelled,state.Protections.Single(x=>x.Id==tp2).Status);
        Assert.Equal("position_closed",validator.Validate(state,stop with { ExpectedVersion=state.Version }).Reason);
    }
    [Fact] public void DuplicateUpdateCancelAndCoverageAreChecked()
    {
        var state=State(); var id=Guid.NewGuid(); state=Apply(state,Add(state,ProtectionKind.TakeProfit,110m,6m,id));
        Assert.Equal("duplicate_protection",validator.Validate(state,Add(state,ProtectionKind.TakeProfit,110m,1m,Guid.NewGuid())).Reason);
        Assert.Equal("protection_exceeds_position",validator.Validate(state,Add(state,ProtectionKind.TakeProfit,120m,5m,Guid.NewGuid())).Reason);
        var update=new PositionActionRequest(owner,position,state.Version,"update",PositionActionKind.UpdateProtection,ClosingSide.Sell,4m,id,TriggerPrice:111m,MarketPrice:100m);
        state=Apply(state,update); Assert.Equal(4m,state.Protections.Single().Quantity);
        state=Apply(state,new(owner,position,state.Version,"cancel",PositionActionKind.CancelProtection,ProtectionId:id));
        Assert.Equal(ProtectionStatus.Cancelled,state.Protections.Single().Status);
    }
    [Theory] [InlineData(TradeDirection.Long,90)] [InlineData(TradeDirection.Short,110)]
    public void StopsCloseBothDirectionsAndCancelTargets(TradeDirection direction,int stop)
    {
        var state=State(direction); var id=Guid.NewGuid(); state=Apply(state,Add(state,ProtectionKind.StopLoss,stop,10m,id));
        var req=new PositionActionRequest(owner,position,state.Version,"stop",PositionActionKind.ExecuteProtection,direction==TradeDirection.Long ? ClosingSide.Sell : ClosingSide.Buy,10m,id,MarketPrice:stop);
        state=Apply(state,req); Assert.Equal(0m,state.Quantity); Assert.Equal(ProtectionStatus.Filled,state.Protections.Single().Status);
    }
    [Theory] [InlineData(TradeDirection.Long,110)] [InlineData(TradeDirection.Short,90)]
    public void PartialTakeProfitAndFinalFillDoNotReverse(TradeDirection direction,int trigger)
    {
        var state=State(direction); var id=Guid.NewGuid(); state=Apply(state,Add(state,ProtectionKind.TakeProfit,trigger,10m,id));
        var action=new PositionActionRequest(owner,position,state.Version,"part",PositionActionKind.ExecuteProtection,direction==TradeDirection.Long ? ClosingSide.Sell : ClosingSide.Buy,4m,id,MarketPrice:trigger);
        state=Apply(state,action); Assert.Equal(6m,state.Quantity); Assert.Equal(6m,state.Protections.Single().Quantity);
        Assert.Equal("invalid_close_quantity",validator.Validate(state,action with { ExpectedVersion=state.Version, Quantity=7m }).Reason);
        state=Apply(state,action with { ExpectedVersion=state.Version, Quantity=6m, IdempotencyKey="rest" });
        Assert.Equal(0m,state.Quantity); Assert.Equal(ProtectionStatus.Filled,state.Protections.Single().Status);
    }
    [Fact] public void PartialManualCloseClampsTargetsAndStopAtomically()
    {
        var state=State(); var sl=Guid.NewGuid(); var first=Guid.NewGuid(); var second=Guid.NewGuid();
        state=Apply(state,Add(state,ProtectionKind.StopLoss,90m,10m,sl));
        state=Apply(state,Add(state,ProtectionKind.TakeProfit,110m,6m,first));
        state=Apply(state,Add(state,ProtectionKind.TakeProfit,120m,4m,second));
        state=Apply(state,Close(state,7m)); Assert.Equal(3m,state.Quantity);
        Assert.Equal(3m,state.Protections.Single(x=>x.Id==sl).Quantity);
        Assert.Equal(3m,state.Protections.Single(x=>x.Id==first).Quantity);
        Assert.Equal(ProtectionStatus.Cancelled,state.Protections.Single(x=>x.Id==second).Status);
    }

    private sealed class AtomicTestStore(PositionActionState initial) : IPositionActionStore
    {
        private readonly object sync=new(); private PositionActionState state=initial;
        private readonly Dictionary<string,PositionActionReceipt> receipts=[];
        public Task<PositionActionRead> ReadAsync(Guid userId,Guid positionId,string key,CancellationToken ct)
        {
            lock(sync) return Task.FromResult(userId==state.UserId && positionId==state.PositionId ? new PositionActionRead(state,receipts.GetValueOrDefault(key)) : new(null,null));
        }
        public Task<PositionActionCommit> TryCommitAsync(PositionActionRequest request,PositionActionDecision decision,CancellationToken ct)
        {
            lock(sync) {
                if (state.Version!=request.ExpectedVersion || receipts.ContainsKey(request.IdempotencyKey)) return Task.FromResult(PositionActionCommit.Conflict);
                state=decision.NextState!; receipts.Add(request.IdempotencyKey,new(request,decision)); return Task.FromResult(PositionActionCommit.Committed);
            }
        }
    }
    [Fact] public async Task DuplicateAndConcurrentClosesCannotReversePosition()
    {
        var state=State(); var store=new AtomicTestStore(state); var service=new PositionActionCoordinator(validator,store);
        var request=Close(state,6m,"one");
        var results=await Task.WhenAll(Task.Run(()=>service.ApplyAsync(request,default)),Task.Run(()=>service.ApplyAsync(request,default)));
        Assert.All(results,x=>Assert.True(x.Accepted)); Assert.Equal(4m,results[0].NextState!.Quantity); Assert.Equal(results[0],results[1]);
        Assert.Equal("idempotency_conflict",(await service.ApplyAsync(request with { Quantity=5m },default)).Reason);
        Assert.Equal("not_found",(await service.ApplyAsync(request with { UserId=Guid.NewGuid() },default)).Reason);
        var latest=(await store.ReadAsync(owner,position,"none",default)).State!;
        var a=Close(latest,3m,"two"); var b=Close(latest,3m,"three");
        var races=await Task.WhenAll(Task.Run(()=>service.ApplyAsync(a,default)),Task.Run(()=>service.ApplyAsync(b,default)));
        Assert.Single(races,x=>x.Accepted); Assert.Single(races,x=>x.Reason=="version_conflict");
        Assert.Equal(1m,(await store.ReadAsync(owner,position,"none",default)).State!.Quantity);
    }
}
