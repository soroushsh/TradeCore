using System.Data.Common;
using System.Numerics;
using System.Reflection;
using System.Text;
using Xunit.Abstractions;
using TradeCore.Application.FinancialArithmetic.Capacity;
using TradeCore.Infrastructure.Persistence.ExactNumerics;
using TradeCore.ProviderTests;

namespace TradeCore.UnitTests;

// C: validation snapshot only. Observes and acquires existing production monitors;
// never writes private fields or adds production synchronization hooks.
public sealed class ExactProviderConcurrencyValidationTests
{
    private readonly ITestOutputHelper output;
    public ExactProviderConcurrencyValidationTests(ITestOutputHelper output) => this.output=output;
    private void Evidence(string scenario,State state) => output.WriteLine($"{scenario}: Disposed={state.Disposed}; Active={state.Active}; Usage={state.Usage}");
    private static readonly Type OpType = typeof(ExactProviderOperation);
    private static readonly FieldInfo AuthorityField = OpType.GetField("authority", BindingFlags.Instance | BindingFlags.NonPublic)!;
    private static readonly FieldInfo DisposedField = OpType.GetField("disposed", BindingFlags.Instance | BindingFlags.NonPublic)!;
    private static readonly AsyncLocal<ExactProviderOperation?> Ambient = (AsyncLocal<ExactProviderOperation?>)
        OpType.GetField("Ambient", BindingFlags.Static | BindingFlags.NonPublic)!.GetValue(null)!;
    private static readonly Action<ExactProviderOperation, ResourceRequirements> Reserve = OpType
        .GetMethod("Reserve", BindingFlags.Instance | BindingFlags.NonPublic)!
        .CreateDelegate<Action<ExactProviderOperation, ResourceRequirements>>();
    private static readonly Action<ExactProviderOperation, long, long> Fixed = OpType
        .GetMethod("FixedCost", BindingFlags.Instance | BindingFlags.NonPublic)!
        .CreateDelegate<Action<ExactProviderOperation, long, long>>();

    private sealed record State(bool Disposed, bool Active, object Authority,
        ExactProviderOperation? Ambient, ResourceRequirements Usage);
    private static object Authority(ExactProviderOperation op) => AuthorityField.GetValue(op)!;
    private static object Gate(ExactProviderOperation op) => Authority(op).GetType()
        .GetField("Gate", BindingFlags.Instance | BindingFlags.NonPublic)!.GetValue(Authority(op))!;
    private static State Read(ExactProviderOperation op)
    {
        lock (Gate(op)) return new((bool)DisposedField.GetValue(op)!,
            (bool)Authority(op).GetType().GetField("Active", BindingFlags.Instance | BindingFlags.NonPublic)!.GetValue(Authority(op))!,
            Authority(op), Ambient.Value, op.Budget.Usage);
    }
    private static void Wait(ManualResetEventSlim e) => Assert.True(e.Wait(TimeSpan.FromSeconds(30)));
    private static Task Worker(Action a) => Task.Factory.StartNew(a, CancellationToken.None,
        TaskCreationOptions.LongRunning, TaskScheduler.Default);
    private static ResourceRequirements Add(ResourceRequirements a, ResourceRequirements b) => new(
        Math.Max(a.StateBits,b.StateBits),Math.Max(a.IntermediateBits,b.IntermediateBits),
        checked(a.Operations+b.Operations),checked(a.GcdSteps+b.GcdSteps),
        checked(a.EstimatedBytes+b.EstimatedBytes),checked(a.WorkUnits+b.WorkUnits),
        checked(a.InputBytes+b.InputBytes),checked(a.OutputBytes+b.OutputBytes));
    private static ResourceRequirements Opening(ExactNumericPolicy p) => new(0,0,1,0,
        4096L*p.Profile.Limits.AllocationSafetyFactor,4096L*p.Profile.Limits.WorkSafetyFactor,0,0);
    private static ResourceRequirements Metadata(ExactNumericPolicy p) => new(0,0,1,0,
        512L*p.Profile.Limits.AllocationSafetyFactor,512L*p.Profile.Limits.WorkSafetyFactor,0,0);
    private static ResourceRequirements Text(ExactNumericPolicy p,long length) => new(0,0,1,0,
        (65536+32*length)*p.Profile.Limits.AllocationSafetyFactor,
        (65536+32*length)*p.Profile.Limits.WorkSafetyFactor,length,0);
    private static readonly ResourceRequirements Cost = new(31,61,2,3,17,19,23,29);

    [Theory]
    [InlineData(true,"success")] [InlineData(false,"success")]
    [InlineData(true,"exhausted")] [InlineData(false,"exhausted")]
    [InlineData(true,"overflow")] [InlineData(false,"overflow")]
    public async Task ExistingAuthorityMonitorForcesBothReserveDisposeOrders(bool reserveFirst,string mode)
    {
        var p=ExactProviderFixture.Policy();var b=new CapacityOperationBudget(p.Profile);
        using var op=p.BeginOperation(b);
        if(mode=="exhausted") b.ChargeResources(new(0,0,0,0,p.Profile.Limits.EstimatedBytes-b.Usage.EstimatedBytes,0,0,0));
        if(mode=="overflow") b.ChargeResources(new(0,0,0,0,0,long.MaxValue-b.Usage.WorkUnits,0,0));
        var before=Read(op); Exception? reserveError=null; State? winner=null;
        using var locked=new ManualResetEventSlim();using var contenderReady=new ManualResetEventSlim();
        // The winning thread holds the real authority monitor through its actual call.
        // The contender announces its intent while that monitor is held. Scheduling
        // cannot reverse the selected order, even if it has not yet entered Monitor.Enter.
        var winning=Worker(()=>{
            lock(Gate(op))
            {
                locked.Set(); Wait(contenderReady);
                if(reserveFirst) reserveError=Record.Exception(()=>Reserve(op,Cost)); else op.Dispose();
                winner=Read(op);
            }
        });
        var competing=Worker(()=>{
            Wait(locked);contenderReady.Set();
            if(reserveFirst) op.Dispose(); else reserveError=Record.Exception(()=>Reserve(op,Cost));
        });
        try { await Task.WhenAll(winning,competing).WaitAsync(TimeSpan.FromSeconds(40)); }
        finally { contenderReady.Set(); await Task.WhenAll(winning,competing).WaitAsync(TimeSpan.FromSeconds(40)); }
        var expected=reserveFirst && mode=="success"?Add(before.Usage,Cost):before.Usage;
        if(!reserveFirst) Assert.IsType<ObjectDisposedException>(reserveError);
        else if(mode=="success") Assert.Null(reserveError);
        else Assert.IsType<CapacityExceededException>(reserveError);
        Assert.Equal(before with {Disposed=!reserveFirst,Active=reserveFirst,
            Ambient=reserveFirst?op:null,Usage=expected},winner);
        Assert.Equal(before with {Disposed=true,Active=false,Usage=expected},Read(op));
        Assert.Throws<ObjectDisposedException>(()=>Reserve(op,Cost));
        Assert.Equal(expected,b.Usage);Evidence($"Reserve first={reserveFirst}, mode={mode}",Read(op));op.Dispose();Assert.Null(Ambient.Value);
    }

    [Theory] [InlineData("memory")] [InlineData("input")] [InlineData("output")]
    [InlineData("gcd")] [InlineData("nodes")] [InlineData("state")] [InlineData("intermediate")]
    public void ExhaustedOrExceededDimensionPublishesNoOtherCounters(string dimension)
    {
        var p=ExactProviderFixture.Policy();var b=new CapacityOperationBudget(p.Profile);
        using var op=p.BeginOperation(b);var l=p.Profile.Limits;
        var cost=dimension switch {
            "memory"=>Cost with {EstimatedBytes=l.EstimatedBytes},
            "input"=>Cost with {InputBytes=l.InputBytes+1},
            "output"=>Cost with {OutputBytes=l.OutputBytes+1},
            "gcd"=>Cost with {GcdSteps=l.GcdSteps+1},
            "nodes"=>Cost with {Operations=l.AllocationSteps},
            "state"=>Cost with {StateBits=l.NumeratorBits+1},
            _=>Cost with {IntermediateBits=l.IntegerBits+1}
        };
        var before=Read(op);Assert.Throws<CapacityExceededException>(()=>Reserve(op,cost));
        Assert.Equal(before,Read(op));Reserve(op,Cost);
        Assert.Equal(before with {Usage=Add(before.Usage,Cost)},Read(op));Evidence("Accepted after atomic rejection",Read(op));
    }

    [Theory] [InlineData(true)] [InlineData(false)]
    public void CheckedCostMultiplicationFailsBeforeAnyReservation(bool bytes)
    {
        var p=ExactProviderFixture.Policy();var b=new CapacityOperationBudget(p.Profile);
        using var op=p.BeginOperation(b);var before=Read(op);
        Assert.Throws<OverflowException>(()=>Fixed(op,bytes?long.MaxValue:512,bytes?512:long.MaxValue));
        Assert.Equal(before,Read(op));Reserve(op,Cost);
        Assert.Equal(before with {Usage=Add(before.Usage,Cost)},Read(op));Evidence("Accepted after atomic rejection",Read(op));
    }

    [Theory] [InlineData("memory")] [InlineData("input")] [InlineData("output")]
    [InlineData("gcd")] [InlineData("nodes")] [InlineData("work")]
    public void ExactResourceBoundaryIsAcceptedAndFollowingUnitIsRejectedAtomically(string dimension)
    {
        var p=ExactProviderFixture.Policy();var b=new CapacityOperationBudget(p.Profile);
        using var op=p.BeginOperation(b);var before=Read(op);var l=p.Profile.Limits;
        var zero=new ResourceRequirements(0,0,0,0,0,0,0,0);
        var exact=dimension switch {
            "memory"=>zero with {EstimatedBytes=l.EstimatedBytes-before.Usage.EstimatedBytes},
            "input"=>zero with {InputBytes=l.InputBytes},
            "output"=>zero with {OutputBytes=l.OutputBytes},
            "gcd"=>zero with {GcdSteps=l.GcdSteps},
            "nodes"=>zero with {Operations=l.AllocationSteps-before.Usage.Operations},
            _=>zero with {WorkUnits=l.WorkUnits-before.Usage.WorkUnits}
        };
        Reserve(op,exact);var full=Read(op);
        Assert.Equal(before with {Usage=Add(before.Usage,exact)},full);
        var one=dimension switch {
            "memory"=>Cost with {EstimatedBytes=1}, "input"=>Cost with {InputBytes=1},
            "output"=>Cost with {OutputBytes=1}, "gcd"=>Cost with {GcdSteps=1},
            "nodes"=>Cost with {Operations=1}, _=>Cost with {WorkUnits=1}
        };
        Assert.Throws<CapacityExceededException>(()=>Reserve(op,one));Assert.Equal(full,Read(op));
        op.Dispose();Assert.Equal(full with {Disposed=true,Active=false,Ambient=null},Read(op));Evidence($"Exact {dimension} boundary",Read(op));
    }
    [Fact]
    public async Task OldReservationAndRepeatedDisposalCannotReleaseOrChargeSuccessor()
    {
        var p=ExactProviderFixture.Policy();var b=new CapacityOperationBudget(p.Profile);
        using var old=p.BeginOperation(b);var initial=Read(old);old.Dispose();
        using var next=p.BeginOperation(b);var live=Read(next);
        Assert.Same(initial.Authority,live.Authority);
        await Worker(()=>{
            Assert.Same(next,Ambient.Value);
            Assert.Throws<ObjectDisposedException>(()=>Reserve(old,Cost));old.Dispose();
            Assert.Equal(live,Read(next));Reserve(next,Cost);
        });
        Assert.Equal(live with {Usage=Add(live.Usage,Cost)},Read(next));
        Assert.Equal(Add(Add(initial.Usage,Opening(p)),Cost),b.Usage);Evidence("Protected successor",Read(next));
    }

    [Theory] [InlineData(false)] [InlineData(true)]
    public async Task PrepaidTextCompletesAfterNonDrainingDisposeWithOptionalSuccessor(bool successor)
    {
        const string text="exact \u06cc\u06a9 \U0001F600";
        var p=ExactProviderFixture.Policy();var b=new CapacityOperationBudget(p.Profile);
        using var old=p.BeginOperation(b);var opening=Read(old);
        using var native=new PausedReader(text,false);
        using var reader=ExactTextObservationReader.Guard(native,p);
        string? result=null;State? workerBefore=null;State? workerAfter=null;
        // This reader and its stream are used by exactly one worker; the controller
        // only touches synchronization signals and counters at ordered boundaries.
        var worker=Worker(()=>{
            workerBefore=Read(old);result=reader.GetString(0);workerAfter=Read(old);
        });
        ExactProviderOperation? next=null;
        try
        {
            Wait(native.Paused);Assert.False(worker.IsCompleted);
            var prepaid=Add(Add(opening.Usage,Metadata(p)),Text(p,native.LengthBytes));
            Assert.Equal(prepaid,b.Usage);Assert.Equal(0,native.PayloadReads);
            Assert.Equal(opening,workerBefore);
            // Execute disposal on a separate inherited context and require completion
            // while the worker remains blocked. A draining implementation times out.
            await Worker(()=>old.Dispose()).WaitAsync(TimeSpan.FromSeconds(30));
            Assert.False(worker.IsCompleted);Assert.False(native.Release.IsSet);Assert.False(native.ReaderDisposed);
            Assert.Equal(opening with {Disposed=true,Active=false,Usage=prepaid},Read(old));
            Assert.Throws<ObjectDisposedException>(()=>Reserve(old,Cost));
            old.Dispose();Assert.Null(Ambient.Value);
            State? live=null;
            if(successor)
            {
                next=p.BeginOperation(b);live=Read(next);
                Assert.Same(opening.Authority,live.Authority);
                Assert.Equal(Add(prepaid,Opening(p)),live.Usage);Reserve(next,Cost);
                live=Read(next);
            }
            native.Release.Set();await worker.WaitAsync(TimeSpan.FromSeconds(30));
            Assert.Equal(text,result);Assert.Equal(native.LengthBytes,native.PayloadBytes);
            Assert.True(native.PayloadReads>0);
            var final=successor?Add(Add(prepaid,Opening(p)),Cost):prepaid;
            Assert.Equal(final,b.Usage);
            Assert.Equal(opening with {Disposed=true,Active=successor,Usage=final},workerAfter);Evidence($"Prepaid completion, successor={successor}",workerAfter!);
            if(successor)
            {
                Assert.Equal(live,Read(next!));old.Dispose();Assert.Equal(live,Read(next!));
                Assert.Same(next,Ambient.Value);
            }
            else Assert.Null(Ambient.Value);
        }
        finally {native.Release.Set();await worker.WaitAsync(TimeSpan.FromSeconds(30));next?.Dispose();old.Dispose();}
    }

    [Theory] [InlineData(false)] [InlineData(true)]
    public async Task MultistageTextRejectsNextReservationAfterDisposeWithoutRefund(bool successor)
    {
        var p=ExactProviderFixture.Policy();var b=new CapacityOperationBudget(p.Profile);
        using var old=p.BeginOperation(b);var opening=Read(old);
        using var native=new PausedReader("not read",true);
        using var reader=ExactTextObservationReader.Guard(native,p);
        Exception? failure=null;State? after=null;
        var worker=Worker(()=>{failure=Record.Exception(()=>reader.GetString(0));after=Read(old);});
        ExactProviderOperation? next=null;
        try
        {
            Wait(native.Paused);var paid=Add(opening.Usage,Metadata(p));
            Assert.Equal(paid,b.Usage);Assert.Equal(0,native.PayloadReads);
            old.Dispose();Assert.False(worker.IsCompleted);Assert.False(native.ReaderDisposed);
            if(successor) {next=p.BeginOperation(b);Reserve(next,Cost);}
            var live=next is null?null:Read(next);
            native.Release.Set();await worker.WaitAsync(TimeSpan.FromSeconds(30));
            Assert.IsType<ObjectDisposedException>(failure);Assert.Equal(0,native.StreamOpens);
            Assert.Equal(0,native.PayloadBytes);
            var final=successor?Add(Add(paid,Opening(p)),Cost):paid;
            Assert.Equal(final,b.Usage);
            Assert.Equal(opening with {Disposed=true,Active=successor,Usage=final},after);Evidence($"Second stage rejected, successor={successor}",after!);
            if(next is not null) Assert.Equal(live,Read(next));
        }
        finally {native.Release.Set();await worker.WaitAsync(TimeSpan.FromSeconds(30));next?.Dispose();old.Dispose();}
    }

    private sealed class PausedReader : DbDataReader
    {
        private readonly byte[] data;private readonly bool pauseMetadata;private int disposed;
        public readonly ManualResetEventSlim Paused=new();public readonly ManualResetEventSlim Release=new();
        public int PayloadReads;public int PayloadBytes;public int StreamOpens;
        public int LengthBytes=>data.Length;
        public bool ReaderDisposed=>Volatile.Read(ref disposed)!=0;
        public PausedReader(string text,bool pauseMetadata){data=new UTF8Encoding(false,true).GetBytes(text);this.pauseMetadata=pauseMetadata;}
        private void Pause(){Paused.Set();Wait(Release);}
        public override string GetDataTypeName(int ordinal)=>"text";
        public override long GetBytes(int ordinal,long offset,byte[]? buffer,int bufferOffset,int length)
        {Assert.Null(buffer);if(pauseMetadata)Pause();return data.LongLength;}
        public override T GetFieldValue<T>(int ordinal)
        {
            Assert.Equal(typeof(Stream),typeof(T));StreamOpens++;
            if(!pauseMetadata)Pause();return (T)(object)new OwnedStream(new MemoryStream(data,false),this);
        }
        private sealed class OwnedStream(Stream inner,PausedReader owner):Stream
        {
            public override int Read(Span<byte> buffer){owner.PayloadReads++;var n=inner.Read(buffer);owner.PayloadBytes+=n;return n;}
            public override int Read(byte[] buffer,int offset,int count)=>Read(buffer.AsSpan(offset,count));
            public override int ReadByte(){owner.PayloadReads++;var n=inner.ReadByte();if(n>=0)owner.PayloadBytes++;return n;}
            public override bool CanRead=>true;public override bool CanSeek=>false;public override bool CanWrite=>false;
            public override long Length=>throw new NotSupportedException();public override long Position{get=>throw new NotSupportedException();set=>throw new NotSupportedException();}
            public override void Flush()=>throw new NotSupportedException();public override long Seek(long x,SeekOrigin s)=>throw new NotSupportedException();
            public override void SetLength(long x)=>throw new NotSupportedException();public override void Write(byte[] b,int x,int y)=>throw new NotSupportedException();
            protected override void Dispose(bool disposing){if(disposing)inner.Dispose();base.Dispose(disposing);}
        }
        protected override void Dispose(bool disposing){if(disposing && Interlocked.Exchange(ref disposed,1)==0){Release.Set();Paused.Dispose();Release.Dispose();}base.Dispose(disposing);}
        public override bool Read()=>true;public override bool NextResult()=>false;public override bool IsDBNull(int i)=>false;
        public override int Depth=>0;public override int FieldCount=>1;public override bool HasRows=>true;
        public override bool IsClosed=>ReaderDisposed;public override int RecordsAffected=>0;
        public override string GetName(int i)=>"Value";public override int GetOrdinal(string n)=>0;public override Type GetFieldType(int i)=>typeof(string);
        public override object GetValue(int i)=>throw new NotSupportedException();public override int GetValues(object[] v)=>throw new NotSupportedException();
        public override object this[int i]=>throw new NotSupportedException();public override object this[string n]=>throw new NotSupportedException();
        public override bool GetBoolean(int i)=>throw new NotSupportedException();public override byte GetByte(int i)=>throw new NotSupportedException();
        public override char GetChar(int i)=>throw new NotSupportedException();public override DateTime GetDateTime(int i)=>throw new NotSupportedException();
        public override decimal GetDecimal(int i)=>throw new NotSupportedException();public override double GetDouble(int i)=>throw new NotSupportedException();
        public override float GetFloat(int i)=>throw new NotSupportedException();public override Guid GetGuid(int i)=>throw new NotSupportedException();
        public override short GetInt16(int i)=>throw new NotSupportedException();public override int GetInt32(int i)=>throw new NotSupportedException();
        public override long GetInt64(int i)=>throw new NotSupportedException();public override string GetString(int i)=>throw new NotSupportedException();
        public override long GetChars(int i,long x,char[]? b,int y,int z)=>throw new NotSupportedException();
        public override System.Collections.IEnumerator GetEnumerator()=>throw new NotSupportedException();
    }
}




