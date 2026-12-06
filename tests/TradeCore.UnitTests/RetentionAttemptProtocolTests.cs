using System.Collections.Immutable;
using System.Numerics;
using TradeCore.Application.FinancialArithmetic.Envelopes;
using TradeCore.Application.FinancialArithmetic.Reservations;
using TradeCore.Infrastructure.Persistence.G02;

namespace TradeCore.UnitTests;

public sealed class RetentionAttemptProtocolTests
{
    private static Guid G(int n)=>Guid.Parse($"12345678-9abc-4def-8123-{n:x12}");
    private static readonly DateTimeOffset Started=new(2026,12,5,0,0,0,TimeSpan.Zero);
    private static (TrustedRetainContext Context,EntryLifecycleCommand Command,ImmutableArray<byte> Envelope,ProtectedDependencyWork Work) Input()
    {
        var owner=new ReservationOwner(G(1),G(2),G(3));
        var identity=new ReservationIdentity(owner,G(4),G(5),G(6),G(7),new(G(8),G(9)),ExposureDirection.Long,ReservationPositionMode.OneWay,null);
        var receipt=ValidatedEntryReceipt.Create(identity,G(10),G(11),G(12),1,EntryEligibilityTests.Origin,new());
        var order=new EntryOrderFacts(receipt,new(G(13),G(14),1,new string('A',64)),G(15),G(16),new(10));
        var facts=ProtectedDependencyFacts.Create(order,1,G(21),true,receipt.DeadlineUtc,16384,[],[],[new("original","",1)],[]);
        var command=new EntryLifecycleCommand(G(18),G(19),G(20),order,3,G(17),receipt.DeadlineUtc.AddTicks(2),Dependency:new("offline-fixture",facts));
        var work=facts.CaptureWork+new ProtectedDependencyWork(Checks:7);
        var e=new WriterEnvelope(new(owner.UserId,owner.AccountId,owner.VenueAccountId),"g02.retain-protection.v1",G(18).ToString("N"),
            WriterEnvelopeAction.RetainProtection,new(G(8),G(9),null,G(16),null),new(G(4),G(5),null,1,null,G(13)),
            new("offline-fixture",1,[..Convert.FromHexString(new string('A',64))]),
            [new(WriterVersionKind.Account,2),new(WriterVersionKind.Parent,4),new(WriterVersionKind.Order,3),new(WriterVersionKind.Reservation,1)],
            [],command.EvaluationUtc,receipt.DeadlineUtc,"PDR-S1","PDR-W1",new(facts.CaptureWork,work,work),[..ProtectedDependencyPersistenceCodec.Encode(facts)]);
        var authority=new RetentionRecordCodec.AuthorityTuple(1,2,G(22),G(28),2,G(23),3,3,G(17),4,G(24),1,G(10),1,G(21));
        return (new(owner,G(30),G(31),G(32),G(33),G(34),17,G(18),authority),command,
            WriterEnvelopeCodec.Encode(e,new(WriterEnvelopeCodec.OperationWork)).Bytes,work);
    }
    internal static RetentionAttemptStart Start()
    {
        var f=Input();return RetentionAttemptStart.Create(f.Context,G(35),Started,f.Envelope,f.Command,f.Work,WriterEnvelopeCodec.OperationWork*3);
    }

    [Fact]
    public void CompleteOriginalIdentityDeadlineContextAndComponentWorkSurviveRestartWithoutRenewal()
    {
        var f=Input();var original=Start();var bytes=original.Encode();var restored=RetentionAttemptStart.Decode(bytes);
        Assert.Equal(f.Context,restored.Context);Assert.Equal(G(35),restored.AttemptId);Assert.Equal(Started,restored.StartedUtc);
        Assert.True(restored.StartedUtc>restored.OriginalDeadlineUtc);
        Assert.Equal(f.Command.Order.Receipt.DeadlineUtc,restored.OriginalDeadlineUtc);
        Assert.Equal(f.Envelope.ToArray(),restored.Envelope.ToArray());
        Assert.Equal(RetentionRecordCodec.EncodeCommand(f.Command),restored.Command.ToArray());
        Assert.Equal(f.Work,restored.Work);Assert.Equal(WriterEnvelopeCodec.OperationWork*3,restored.CodecWork);
        Assert.Equal(bytes,restored.Encode());Assert.Equal("TACT1\0"u8.ToArray(),bytes[..6]);
        Assert.Equal(G(1).ToByteArray(bigEndian:true),bytes[6..22]);
        bytes.AsSpan().Fill(0);Assert.Equal(original.Encode(),restored.Encode());
    }

    [Theory]
    [InlineData("attempt")]
    [InlineData("operation")]
    [InlineData("owner")]
    [InlineData("authority")]
    [InlineData("negative-authority")]
    [InlineData("wide-authority")]
    [InlineData("work")]
    [InlineData("codec-work")]
    [InlineData("utc")]
    public void InvalidOrReboundOriginalEvidenceCannotBeCaptured(string change)
    {
        var f=Input();var context=f.Context;var attempt=G(35);var started=Started;var work=f.Work;var codec=WriterEnvelopeCodec.OperationWork;
        switch(change)
        {
            case "attempt":attempt=Guid.Empty;break;
            case "operation":context=context with{OriginalOperationId=G(99)};break;
            case "owner":context=context with{Owner=context.Owner with{AccountId=G(99)}};break;
            case "authority":context=context with{Expected=context.Expected with{LifecycleHead=G(99)}};break;
            case "negative-authority":context=context with{Expected=context.Expected with{AuthorizationVersion=-1}};break;
            case "wide-authority":context=context with{Expected=context.Expected with{RecoveryVersion=BigInteger.One<<4095}};break;
            case "work":work=new();break;
            case "codec-work":codec=WriterEnvelopeCodec.OperationWork-1;break;
            case "utc":started=started.ToOffset(TimeSpan.FromHours(4));break;
        }
        Assert.ThrowsAny<ArgumentException>(()=>RetentionAttemptStart.Create(context,attempt,started,f.Envelope,f.Command,work,codec));
    }

    [Fact]
    public void EveryTruncatedPrefixTrailingBytesUnknownPolicyAndOversizedCarrierReject()
    {
        var bytes=Start().Encode();
        for(var length=0;length<bytes.Length;length++)Assert.ThrowsAny<ArgumentException>(()=>RetentionAttemptStart.Decode(bytes[..length]));
        Assert.Throws<ArgumentException>(()=>RetentionAttemptStart.Decode([..bytes,0]));
        Assert.Throws<ArgumentException>(()=>RetentionAttemptStart.Decode(new byte[RetentionAttemptStart.MaximumBytes+1]));
        var policy=System.Text.Encoding.ASCII.GetBytes(RetentionAttemptStart.Policy);var offset=bytes.AsSpan().IndexOf(policy);
        Assert.True(offset>0);bytes[offset]^=1;Assert.Throws<ArgumentException>(()=>RetentionAttemptStart.Decode(bytes));
    }

    [Fact]
    public void IdentityChangesRemainDistinctEvenWhenAllOtherOriginalFieldsMatch()
    {
        var f=Input();var first=Start();
        var second=RetentionAttemptStart.Create(f.Context,G(36),Started,f.Envelope,f.Command,f.Work,first.CodecWork);
        Assert.NotEqual(first.Encode(),second.Encode());
        var changed=f.Command with{ConsumeOperationId=G(99)};
        var third=RetentionAttemptStart.Create(f.Context,G(35),Started,f.Envelope,changed,f.Work,first.CodecWork);
        Assert.NotEqual(first.Encode(),third.Encode());Assert.Equal(G(99),RetentionRecordCodec.DecodeCommand(third.Command.ToArray()).ConsumeOperationId);
    }

    [Theory]
    [InlineData(1,0,2)] [InlineData(1,1,3)] [InlineData(1,2,4)] [InlineData(1,3,4)]
    [InlineData(2,0,2)] [InlineData(2,1,4)] [InlineData(2,2,2)] [InlineData(2,3,4)]
    [InlineData(3,0,4)] [InlineData(3,1,3)] [InlineData(3,2,3)] [InlineData(3,3,4)]
    [InlineData(4,0,4)] [InlineData(4,1,4)] [InlineData(4,2,4)] [InlineData(4,3,4)]
    public void NoObservationReopensAnAttemptAndUnknownRequiresExplicitOperatorResolution(int current,int observation,int expected)
    {
        Assert.Equal((RetentionAttemptStatus)expected,RetentionAttemptTransitions.Observe((RetentionAttemptStatus)current,(RetentionAttemptObservation)observation));
    }

    [Fact]
    public void UnknownStatusAndObservationValuesCannotBecomeImplicitTransitions()
    {
        Assert.Throws<ArgumentException>(()=>RetentionAttemptTransitions.Observe((RetentionAttemptStatus)0,RetentionAttemptObservation.Uncertain));
        Assert.Throws<ArgumentException>(()=>RetentionAttemptTransitions.Observe(RetentionAttemptStatus.Charged,(RetentionAttemptObservation)4));
    }

    [Fact]
    public async Task PrivatePermitIsIrreversiblyConsumedBeforeAnyFinancialValidationEvenUnderContention()
    {
        // Reflection is confined to this test. Production has no permit factory
        // other than the method that commits a newly inserted durable charge.
        var type=typeof(RetentionAttemptRepository.OneUsePermit);
        Assert.Empty(type.GetCustomAttributes(typeof(SerializableAttribute),false));
        var constructor=Assert.Single(type.GetConstructors(System.Reflection.BindingFlags.Instance|System.Reflection.BindingFlags.NonPublic));
        Assert.True(constructor.IsPrivate);
        var permit=(RetentionAttemptRepository.OneUsePermit)constructor.Invoke([Start()]);
        var failures=await Task.WhenAll(Enumerable.Range(0,16).Select(_=>Task.Run(async ()=>
        {
            try{await permit.StageAsync(null!,null!);return (Exception?)null;}
            catch(Exception error){return error;}
        })));
        Assert.Single(failures.OfType<ArgumentNullException>());
        Assert.Equal(15,failures.OfType<InvalidOperationException>().Count());
        await Assert.ThrowsAsync<InvalidOperationException>(async ()=>await permit.StageAsync(null!,null!));
    }

    [Theory]
    [InlineData("deadline")]
    [InlineData("started")]
    [InlineData("codec")]
    [InlineData("attempt")]
    public void OperationalProjectionsCannotDivergeFromCanonicalStartEvidence(string field)
    {
        var start=Start();var deadline=start.OriginalDeadlineUtc;var started=start.StartedUtc;var codec=start.CodecWork;var attempt=start.AttemptId;
        switch(field)
        {
            case "deadline":deadline=deadline.AddTicks(10);break;
            case "started":started=started.AddTicks(10);break;
            case "codec":codec++;break;
            case "attempt":attempt=G(99);break;
        }
        Assert.Throws<InvalidOperationException>(()=>RetentionAttemptRepository.OneUsePermit.ValidateProjection(start,deadline,started,codec,attempt));
    }

    [Fact]
    public void SubMicrosecondStartTicksRemainInOriginalWhileDatabaseProjectionIsExplicit()
    {
        var f=Input();var start=RetentionAttemptStart.Create(f.Context,G(35),Started.AddTicks(7),f.Envelope,f.Command,f.Work,WriterEnvelopeCodec.OperationWork);
        RetentionAttemptRepository.OneUsePermit.ValidateProjection(start,start.OriginalDeadlineUtc,Started,start.CodecWork,start.AttemptId);
        Assert.Equal(Started.AddTicks(7),RetentionAttemptStart.Decode(start.Encode()).StartedUtc);
    }
}
