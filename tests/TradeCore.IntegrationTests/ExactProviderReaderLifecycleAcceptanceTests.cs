using System.Numerics;
using System.Reflection;
using Microsoft.EntityFrameworkCore;
using Npgsql;
using TradeCore.Application.FinancialArithmetic.Capacity;
using TradeCore.Infrastructure.Persistence.ExactNumerics;
using TradeCore.ProviderTests;
using Xunit.Abstractions;
using static TradeCore.IntegrationTests.ExactProviderAcceptanceSupport;

namespace TradeCore.IntegrationTests;

/// <summary>One native reader per worker; controllers only operate gates and scopes.
/// Dispose is non-draining. Underlying readers/connections are kept alive until workers join.</summary>
public sealed class ExactProviderReaderLifecycleAcceptanceTests(ITestOutputHelper output)
{
    [Theory] [InlineData(false,false)] [InlineData(false,true)]
    [InlineData(true,false)] [InlineData(true,true)]
    public async Task RealReaderPrepaymentAndSecondReservationRespectNonDrainingDispose(bool pauseMetadata,bool successor)
    {
        const string text="éفارسی🙂";
        var p=Policy();var budget=new CapacityOperationBudget(p.Profile);using var old=p.BeginOperation(budget);
        await using var c=await Open();await using var tx=await c.BeginTransactionAsync();
        await using var cmd=new NpgsqlCommand("SELECT 'éفارسی🙂'::text",c,tx);
        await using var raw=await cmd.ExecuteReaderAsync();Assert.True(await raw.ReadAsync());
        using var paused=new ManualResetEventSlim();using var release=new ManualResetEventSlim();
        void Pause(){paused.Set();Wait(release);}
        using var observed=new ExactTextObservationReader(raw){
            AfterLengthRead=pauseMetadata?Pause:null,BeforeStreamOpen=pauseMetadata?null:Pause};
        using var guarded=ExactTextObservationReader.Guard(observed,p);
        var initial=Read(old);string? result=null;Exception? error=null;State? afterWorker=null;
        Assert.Equal(Fixed(p,4096),initial.Usage);
        var worker=Worker(()=>{error=Record.Exception(()=>{result=guarded.GetString(0);});afterWorker=Read(old);});
        ExactProviderOperation? next=null;
        try
        {
            Wait(paused);Assert.False(worker.IsCompleted);
            var paid=pauseMetadata?Add(initial.Usage,Fixed(p)):ReadText(initial.Usage,p,text);
            Assert.Equal(paid,budget.Usage);Assert.Equal(0,observed.BytesRead);Assert.Equal(0,observed.StreamOpens);
            // Complete disposal while the reader is still deliberately blocked.
            await Worker(()=>old.Dispose()).WaitAsync(TimeSpan.FromSeconds(30));
            Assert.False(worker.IsCompleted);Assert.False(release.IsSet);
            Assert.Equal(initial with{Disposed=true,Active=false,Usage=paid},Read(old));
            old.Dispose();Assert.Null(Ambient.Value);
            State? live=null;
            if(successor)
            {
                next=p.BeginOperation(budget);Assert.Equal(BigInteger.One,p.Validate(BigInteger.One));live=Read(next);
                Assert.Same(initial.Authority,live.Authority);Assert.Same(next,live.Ambient);
                var component=new ResourceRequirements(0,0,1,0,516*p.Profile.Limits.AllocationSafetyFactor,
                    516*p.Profile.Limits.WorkSafetyFactor,0,0);
                Assert.Equal(Add(Add(paid,Fixed(p,4096)),component),budget.Usage);
            }
            var complete=budget.Usage;release.Set();await worker.WaitAsync(TimeSpan.FromSeconds(30));
            if(pauseMetadata)
            {Assert.IsType<ObjectDisposedException>(error);Assert.Null(result);Assert.Equal(0,observed.StreamOpens);Assert.Equal(0,observed.BytesRead);}
            else
            {Assert.Null(error);Assert.Equal(text,result);Assert.Equal(System.Text.Encoding.UTF8.GetByteCount(text),observed.BytesRead);Assert.Equal(1,observed.StreamOpens);}
            Assert.Equal(complete,budget.Usage);Assert.NotNull(afterWorker);
            Assert.Equal(initial with{Disposed=true,Active=successor,Usage=complete},afterWorker);
            if(next is not null){old.Dispose();Assert.Equal(live,Read(next));Assert.Same(next,Ambient.Value);}
            else Assert.Null(Ambient.Value);
            Assert.Equal(0,observed.CharacterScans);Assert.Equal(0,observed.StringDecodes);
            output.WriteLine("metadataPause={0}, successor={1}, initial={2}, prepaid={3}, final={4}",pauseMetadata,successor,initial.Usage,paid,budget.Usage);
        }
        finally {release.Set();try{await worker.WaitAsync(TimeSpan.FromSeconds(40));}finally{next?.Dispose();old.Dispose();}}
        // Only after joining may this controller dispose the reader/connection.
    }

    [Theory] [InlineData(true)] [InlineData(false)]
    public async Task NativeReadAndDisposeFollowTheActualAuthorityLockOrder(bool readFirst)
    {
        var p=Policy();using var op=ExactProviderFixture.Operation(p);
        await using var c=await Open();await using var cmd=new NpgsqlCommand("SELECT '42'::text",c);
        await using var raw=await cmd.ExecuteReaderAsync();Assert.True(await raw.ReadAsync());
        using var observed=new ExactTextObservationReader(raw);using var guarded=ExactTextObservationReader.Guard(observed,p);
        var before=Read(op);var authority=before.Authority;
        var gate=authority.GetType().GetField("Gate",BindingFlags.Instance|BindingFlags.NonPublic)!.GetValue(authority)!;
        using var locked=new ManualResetEventSlim();using var contenderReady=new ManualResetEventSlim();
        string? value=null;Exception? error=null;
        void ReadValue(){error=Record.Exception(()=>{value=guarded.GetString(0);});}
        var winner=Worker(()=>{lock(gate){locked.Set();Wait(contenderReady);if(readFirst)ReadValue();else op.Dispose();}});
        var contender=Worker(()=>{Wait(locked);contenderReady.Set();if(readFirst)op.Dispose();else ReadValue();});
        try{await Task.WhenAll(winner,contender).WaitAsync(TimeSpan.FromSeconds(40));}
        finally{contenderReady.Set();await Task.WhenAll(winner,contender).WaitAsync(TimeSpan.FromSeconds(40));}
        var expected=readFirst?ReadText(before.Usage,p,"42"):before.Usage;
        if(readFirst){Assert.Null(error);Assert.Equal("42",value);Assert.Equal(2,observed.BytesRead);}
        else {Assert.IsType<InvalidOperationException>(error);Assert.Null(value);Assert.Equal(0,observed.MetadataCalls);Assert.Equal(0,observed.BytesRead);}
        Assert.Equal(before with{Disposed=true,Active=false,Usage=expected},Read(op));
        var final=op.Budget.Usage;Assert.Throws<InvalidOperationException>(()=>guarded.GetString(0));Assert.Equal(final,op.Budget.Usage);
        op.Dispose();Assert.Null(Ambient.Value);output.WriteLine("readFirst={0}; all counters={1}",readFirst,final);
    }

    [Fact]
    public async Task TwoIsolatedContextsAndConnectionsKeepBudgetsAndReadersIndependent()
    {
        // Suppression creates independent worker roots. Each async delegate opens,
        // reads and disposes only its own native connection and EF context.
        using var ready=new CountdownEvent(2);using var release=new ManualResetEventSlim();
        Task<(int Backend,ResourceRequirements Usage,object Authority)> Start(int n)
        {
            using(ExecutionContext.SuppressFlow())return Task.Run(async()=>{
                var p=Policy();using var op=ExactProviderFixture.Operation(p);await using var c=await Open();
                await using var db=Context(c,p);ready.Signal();Wait(release);
                var result=await db.Database.SqlQueryRaw<string>("SELECT {0}::text AS \"Value\"",n.ToString(System.Globalization.CultureInfo.InvariantCulture)).SingleAsync();
                Assert.Equal(n.ToString(System.Globalization.CultureInfo.InvariantCulture),result);
                var state=Read(op);Assert.Same(op,state.Ambient);Assert.True(state.Active);Assert.False(state.Disposed);
                op.Dispose();Assert.Null(Ambient.Value);return(c.ProcessID,state.Usage,state.Authority);
            });
        }
        var first=Start(1);var second=Start(2);
        try{Assert.True(ready.Wait(TimeSpan.FromSeconds(30)));}
        finally{release.Set();await Task.WhenAll(first,second).WaitAsync(TimeSpan.FromSeconds(40));}
        var results=await Task.WhenAll(first,second).WaitAsync(TimeSpan.FromSeconds(40));
        Assert.NotEqual(results[0].Backend,results[1].Backend);Assert.NotSame(results[0].Authority,results[1].Authority);
        Assert.Equal(results[0].Usage,results[1].Usage);Assert.True(results[0].Usage.InputBytes>0);Assert.Null(Ambient.Value);
    }

    [Fact]
    public async Task TwoNativeReadersCompeteForOneSharedRemainingPayloadAllowance()
    {
        var p=Policy();using var op=ExactProviderFixture.Operation(p);
        await using var first=await Open();await using var second=await Open();Assert.NotEqual(first.ProcessID,second.ProcessID);
        await using var firstCommand=new NpgsqlCommand("SELECT 'é'::text",first);
        await using var secondCommand=new NpgsqlCommand("SELECT 'é'::text",second);
        await using var firstRaw=await firstCommand.ExecuteReaderAsync();Assert.True(await firstRaw.ReadAsync());
        await using var secondRaw=await secondCommand.ExecuteReaderAsync();Assert.True(await secondRaw.ReadAsync());
        using var bothMetadata=new Barrier(2);
        void Rendezvous(){Assert.True(bothMetadata.SignalAndWait(TimeSpan.FromSeconds(30)));}
        using var a=new ExactTextObservationReader(firstRaw){AfterLengthRead=Rendezvous};
        using var b=new ExactTextObservationReader(secondRaw){AfterLengthRead=Rendezvous};
        using var guardedA=ExactTextObservationReader.Guard(a,p);using var guardedB=ExactTextObservationReader.Guard(b,p);
        op.Budget.ChargeResources(Zero with{InputBytes=p.Profile.Limits.InputBytes-2});var before=Read(op);
        string? valueA=null,valueB=null;Exception? errorA=null,errorB=null;
        var workerA=Worker(()=>{errorA=Record.Exception(()=>{valueA=guardedA.GetString(0);});});
        var workerB=Worker(()=>{errorB=Record.Exception(()=>{valueB=guardedB.GetString(0);});});
        await Task.WhenAll(workerA,workerB).WaitAsync(TimeSpan.FromSeconds(40));
        Assert.Single(new[]{valueA,valueB},v=>v=="é");
        Assert.Single(new[]{errorA,errorB},e=>e is CapacityExceededException);
        Assert.Single(new[]{errorA,errorB},e=>e is null);
        Assert.Equal(1,a.StreamOpens+b.StreamOpens);Assert.Equal(2,a.BytesRead+b.BytesRead);
        Assert.Equal(0,a.CharacterScans+b.CharacterScans+a.StringDecodes+b.StringDecodes);
        var expected=Add(Add(Add(before.Usage,Fixed(p)),Fixed(p)),Text(p,2));
        Assert.Equal(before with{Usage=expected},Read(op));output.WriteLine("Two native readers; one codec reservation, all counters={0}",expected);
    }

    [Fact]
    public async Task IndependentNativeSessionCannotStealSharedArena()
    {
        var p=Policy();var budget=new CapacityOperationBudget(p.Profile);using var owner=p.BeginOperation(budget);
        await using var c=await Open();var before=Read(owner);
        Task<int> worker;
        using(ExecutionContext.SuppressFlow())worker=Task.Run(async()=>{
            await using var other=await Open();Assert.Null(Ambient.Value);
            Assert.Throws<InvalidOperationException>(()=>p.BeginOperation(budget));Assert.Equal(before.Usage,budget.Usage);
            return other.ProcessID;
        });
        Assert.NotEqual(c.ProcessID,await worker.WaitAsync(TimeSpan.FromSeconds(40)));
        Assert.Equal(before,Read(owner));await using var db=Context(c,p);
        Assert.Equal("owner",await db.Database.SqlQueryRaw<string>("SELECT 'owner'::text AS \"Value\"").SingleAsync());
    }

    [Fact]
    public async Task WrongPinnedProfileAndPreCancelledReadTouchNoPayloadThenOwnerRecovers()
    {
        var p=Policy();var wrong=Policy(version:42);using var op=ExactProviderFixture.Operation(p);
        await using var c=await Open();await using var cmd=new NpgsqlCommand("SELECT '42'::text",c);
        await using var raw=await cmd.ExecuteReaderAsync();Assert.True(await raw.ReadAsync());
        using var observed=new ExactTextObservationReader(raw);var before=Read(op);
        using(var mismatched=ExactTextObservationReader.Guard(observed,wrong))
            Assert.Throws<InvalidOperationException>(()=>mismatched.GetString(0));
        // The observation facade intentionally does not own/dispose the native
        // reader; raw remains alive. No concurrent access or pending I/O here.
        using var guarded=ExactTextObservationReader.Guard(observed,p);using var cancelled=new CancellationTokenSource();cancelled.Cancel();
        await Assert.ThrowsAnyAsync<OperationCanceledException>(()=>guarded.GetFieldValueAsync<string>(0,cancelled.Token));
        Assert.Equal(before,Read(op));Assert.Equal(0,observed.MetadataCalls);Assert.Equal(0,observed.StreamOpens);
        Assert.Equal("42",await guarded.GetFieldValueAsync<string>(0));Assert.Equal(ReadText(before.Usage,p,"42"),op.Budget.Usage);
    }
}
