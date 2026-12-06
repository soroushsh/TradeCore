using System.Text.Json;
using TradeCore.Application.FinancialArithmetic.Reservations;
using TradeCore.Infrastructure.Persistence.G02;

namespace TradeCore.UnitTests;

// Representation/history identity checks only. These detached vectors do not supply
// an authenticated database snapshot or substitute for PostgreSQL participant evidence.
public sealed class RetentionHistoryCodecTests
{
    private static (RetentionHistoryCodec.Entry[] Entries,EntryLifecycleState Current,ReservationAmounts Remaining) Fixture()
    {
        using var json=JsonDocument.Parse(File.ReadAllBytes(Path.Combine(AppContext.BaseDirectory,"Fixtures","retention-companions-v1.json")));
        byte[] Vector(string name)=>Convert.FromBase64String(json.RootElement.GetProperty("vectors").GetProperty(name).GetProperty("base64").GetString()!);
        var template=RetentionRecordCodec.DecodeState(Vector("state"));var command=RetentionRecordCodec.DecodeCommand(Vector("command"));
        var retained=RetentionRecordCodec.DecodeResult(Vector("result")).Retained;
        var before=template with{Version=0,Head=Guid.Empty};var entries=new List<RetentionHistoryCodec.Entry>();
        for(var i=0;i<2;i++)
        {
            var cmd=command with{OperationId=Guid.NewGuid(),ExpectedVersion=i,ExpectedHead=before.Head};
            var after=before with{Version=i+1,Head=cmd.OperationId};var work=new ProtectedDependencyWork(Bytes:i+1);
            var dependency=cmd.Dependency!.Facts!;
            entries.Add(new(RetentionRecordCodec.EncodeCommand(cmd),RetentionRecordCodec.EncodeState(before),RetentionRecordCodec.EncodeState(after),
                RetentionRecordCodec.EncodeWork(work),RetentionRecordCodec.EncodeResult(new(cmd.OperationId,1,after.Version,after.Head,dependency.Version,dependency.Head,retained,work)),
                new(dependency.Version,dependency.Head)));
            before=after;
        }
        return (entries.ToArray(),before,retained);
    }

    [Fact]
    public void CompleteCanonicalEqualityBindsTheOriginalFinalStateReference()
    {
        var f=Fixture();var history=RetentionHistoryCodec.Decode(f.Entries,f.Current,f.Remaining);
        Assert.Equal(2,history.Count);Assert.Same(f.Current,history[1].Next);
        var resource=new ReservationAccountState(f.Current.Order.Receipt.Identity,f.Current.Order.Epoch,1,
            f.Current.Order.Receipt.OriginOperationId,f.Remaining,f.Remaining,ReservationAmounts.Zero,ReservationAmounts.Zero);
        var validation=ProtectedDependencyEvaluator.ValidateCallerHistory(history,f.Current,resource,new(),16384);
        Assert.Equal(ProtectedDependencyOutcome.Retain,validation.Outcome);
        var changed=f.Current with{PermanentHold=true};
        Assert.Throws<ArgumentException>(()=>RetentionHistoryCodec.Decode(f.Entries,changed,f.Remaining));
    }

    [Theory]
    [InlineData("order")]
    [InlineData("gap")]
    [InlineData("work")]
    [InlineData("remaining")]
    [InlineData("truncated")]
    [InlineData("dependency-version")]
    [InlineData("dependency-head")]
    [InlineData("dependency-version-and-anchor")]
    [InlineData("dependency-head-and-anchor")]
    public void IncompleteConflictingOrReorderedHistoryCannotBeMaterialized(string variant)
    {
        var f=Fixture();var entries=f.Entries;var remaining=f.Remaining;
        if(variant=="order")Array.Reverse(entries);
        if(variant=="gap")entries=entries[1..];
        if(variant=="work")entries[1]=entries[1] with{Work=RetentionRecordCodec.EncodeWork(new())};
        if(variant=="remaining")remaining=ReservationAmounts.Zero;
        if(variant=="truncated")entries[1]=entries[1] with{AfterState=entries[1].AfterState[..^1]};
        if(variant.StartsWith("dependency-",StringComparison.Ordinal))
        {
            var result=RetentionRecordCodec.DecodeResult(entries[1].Result);
            result=variant.Contains("version",StringComparison.Ordinal)?result with{DependencyVersion=result.DependencyVersion+1}:result with{DependencyHead=Guid.NewGuid()};
            entries[1]=entries[1] with{Result=RetentionRecordCodec.EncodeResult(result)};
            if(variant.EndsWith("-anchor",StringComparison.Ordinal))entries[1]=entries[1] with{OriginalDependency=new(result.DependencyVersion,result.DependencyHead)};
        }
        Assert.Throws<ArgumentException>(()=>RetentionHistoryCodec.Decode(entries,f.Current,remaining));
    }

    [Fact]
    public void MissingFactsHoldRequiresTheSeparateOriginalAnchorAndPreservesHistory()
    {
        var f=Fixture();var entries=f.Entries;byte[]? previous=null;
        for(var i=0;i<entries.Length;i++)
        {
            var e=entries[i];var command=RetentionRecordCodec.DecodeCommand(e.Command);
            command=command with{Dependency=command.Dependency! with{Facts=null}};
            var after=RetentionRecordCodec.DecodeState(e.AfterState) with{ReconciliationRequired=true};
            var result=RetentionRecordCodec.DecodeResult(e.Result) with{Outcome=2};
            entries[i]=e with{Command=RetentionRecordCodec.EncodeCommand(command),BeforeState=previous??e.BeforeState,
                AfterState=RetentionRecordCodec.EncodeState(after),Result=RetentionRecordCodec.EncodeResult(result)};
            previous=entries[i].AfterState;
        }
        var current=f.Current with{ReconciliationRequired=true};
        var history=RetentionHistoryCodec.Decode(entries,current,f.Remaining);
        Assert.All(history,r=>Assert.Equal(EntryLifecycleStatus.Held,r.Outcome));Assert.Same(current,history[^1].Next);
        entries[1]=entries[1] with{OriginalDependency=null!};
        Assert.Throws<ArgumentException>(()=>RetentionHistoryCodec.Decode(entries,current,f.Remaining));
    }
}
