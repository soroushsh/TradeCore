using System.Buffers.Binary;
using TradeCore.Application.FinancialArithmetic.Reservations;
using TradeCore.Infrastructure.Persistence.G02;

namespace TradeCore.UnitTests;

public sealed class RetentionOperatorDecisionRecordTests
{
    [Theory]
    [InlineData(1_048_576)]
    [InlineData(8_388_608)]
    public void OversizedCreateProofRejectsBeforeCallerSizedClone(int size)
    {
        var original=RetentionAttemptProtocolTests.Start();var decision=Guid.NewGuid();
        var incoming=new byte[size];Proof(original,false).CopyTo(incoming,0);
        // Warm the creation rejection/exception path. Incoming caller buffers,
        // closures and test assertions are outside the measured synchronous call.
        RejectedAllocation(()=>RetentionOperatorDecisionRecord.CreateData(original,decision,"operator",RetentionAttemptStatus.Aborted,[]));
        var allocated=RejectedAllocation(()=>RetentionOperatorDecisionRecord.CreateData(original,decision,"operator",RetentionAttemptStatus.Aborted,incoming));
        Assert.InRange(allocated,0L,65_536L);
    }

    [Theory]
    [InlineData(1_048_576)]
    [InlineData(8_388_608)]
    public void OversizedCreateActorRejectsBeforeCallerSizedUtf8Encoding(int size)
    {
        var original=RetentionAttemptProtocolTests.Start();var decision=Guid.NewGuid();var proof=Proof(original,false);
        var incoming=new string('a',size);var shortInvalid=new string('a',64);
        RejectedAllocation(()=>RetentionOperatorDecisionRecord.CreateData(original,decision,shortInvalid,RetentionAttemptStatus.Aborted,proof));
        var allocated=RejectedAllocation(()=>RetentionOperatorDecisionRecord.CreateData(original,decision,incoming,RetentionAttemptStatus.Aborted,proof));
        Assert.InRange(allocated,0L,65_536L);
    }

    [Theory]
    [InlineData(false)]
    [InlineData(true)]
    public void ExactMultibyteActorMaximumStillRoundTripsAndNextByteRejects(bool astral)
    {
        var original=RetentionAttemptProtocolTests.Start();var decision=Guid.NewGuid();var proof=Proof(original,false);
        var actor=astral?new string('a',59)+"\U0001f600":new string('é',31)+"a";
        Assert.Equal(63,System.Text.Encoding.UTF8.GetByteCount(actor));
        var data=RetentionOperatorDecisionRecord.CreateData(original,decision,actor,RetentionAttemptStatus.Aborted,proof);
        Assert.Equal(actor,RetentionOperatorDecisionRecord.DecodeData(original,data.Encode()).ActorDatabaseLogin);
        Assert.Throws<ArgumentException>(()=>RetentionOperatorDecisionRecord.CreateData(original,decision,actor+"a",RetentionAttemptStatus.Aborted,proof));
    }

    private static long RejectedAllocation(Action invoke)
    {
        var rejected=false;var before=GC.GetAllocatedBytesForCurrentThread();
        try {invoke();}catch(ArgumentException){rejected=true;}
        var allocated=GC.GetAllocatedBytesForCurrentThread()-before;
        Assert.True(rejected);
        // A regression detector for this invalid-input path, not a financial
        // resident-memory/calibration/capacity or production throughput promise.
        return allocated;
    }

    private static byte[] Proof(RetentionAttemptStart original,bool committed)
    {
        if(!committed)return RetentionOutcomeRecordCodec.Encode(original,new(Guid.NewGuid(),RetentionAttemptFactKind.WholeRollback,
            RetentionAttemptObservation.ProvenWholeRollback,RetentionUncertainty.None,[]));
        // Synthetic representation fixture, never a live committed receipt.
        var command=RetentionRecordCodec.DecodeCommand(original.Command.ToArray());
        var result=RetentionRecordCodec.EncodeResult(new(original.Context.OriginalOperationId,1,command.ExpectedVersion+1,
            original.Context.OriginalOperationId,original.Context.Expected.DependencyVersion,original.Context.Expected.DependencyHead,
            ReservationAmounts.Zero,original.Work+new ProtectedDependencyWork(StagePasses:1,CommitPasses:1)));
        return RetentionOutcomeRecordCodec.Encode(original,new(Guid.NewGuid(),RetentionAttemptFactKind.VerifiedReceipt,
            RetentionAttemptObservation.OriginalCommittedReceipt,RetentionUncertainty.None,[..result]));
    }

    [Theory]
    [InlineData(false)] [InlineData(true)]
    public void CompletePositiveObservationAndOriginalIdentityRoundTripAsDetachedAuditData(bool committed)
    {
        var original=RetentionAttemptProtocolTests.Start();var before=original.Encode();var proof=Proof(original,committed);var retained=proof.ToArray();
        var decision=Guid.NewGuid();var target=committed?RetentionAttemptStatus.Committed:RetentionAttemptStatus.Aborted;
        var data=RetentionOperatorDecisionRecord.CreateData(original,decision,"synthetic_operator",target,proof);
        var bytes=data.Encode();var copy=RetentionOperatorDecisionRecord.DecodeData(original,bytes);
        Assert.Equal("TAOD1\0"u8.ToArray(),bytes[..6]);Assert.Equal(decision,copy.DecisionId);
        Assert.Equal("synthetic_operator",copy.ActorDatabaseLogin);Assert.Equal(target,copy.Target);
        Assert.Equal(retained,copy.OriginalObservation.ToArray());Assert.Equal(bytes,copy.Encode());
        proof.AsSpan().Fill(0);bytes.AsSpan().Fill(0);
        Assert.Equal(retained,data.OriginalObservation.ToArray());Assert.Equal(retained,copy.OriginalObservation.ToArray());
        Assert.Equal(before,original.Encode());Assert.Equal(data.Encode(),copy.Encode());
        Assert.False(typeof(RetentionOutcomeEvidence).IsAssignableFrom(copy.GetType()));
        Assert.False(typeof(RetentionAttemptRepository.OneUsePermit).IsAssignableFrom(copy.GetType()));
    }

    [Theory]
    [InlineData(6)] [InlineData(22)] [InlineData(38)] [InlineData(54)] [InlineData(70)] [InlineData(102)] [InlineData(106)] [InlineData(138)]
    public void ReboundOwnerOperationAttemptStatusOriginalDigestOrLengthRejects(int offset)
    {
        var original=RetentionAttemptProtocolTests.Start();var bytes=RetentionOperatorDecisionRecord.CreateData(original,Guid.NewGuid(),"operator",RetentionAttemptStatus.Aborted,Proof(original,false)).Encode();
        bytes[offset]^=128;
        Assert.Throws<ArgumentException>(()=>RetentionOperatorDecisionRecord.DecodeData(original,bytes));
    }

    [Fact]
    public void MissingUncertainOrOppositeOutcomeIsNeverPositiveResolutionEvidence()
    {
        var original=RetentionAttemptProtocolTests.Start();var uncertainty=RetentionOutcomeEvidence.Uncertain(original,Guid.NewGuid(),RetentionUncertainty.MissingReceipt).Encode();
        foreach(var target in new[]{RetentionAttemptStatus.Committed,RetentionAttemptStatus.Aborted})
        {
            Assert.Throws<ArgumentException>(()=>RetentionOperatorDecisionRecord.CreateData(original,Guid.NewGuid(),"operator",target,uncertainty));
            Assert.Throws<ArgumentException>(()=>RetentionOperatorDecisionRecord.CreateData(original,Guid.NewGuid(),"operator",target,[]));
        }
        Assert.Throws<ArgumentException>(()=>RetentionOperatorDecisionRecord.CreateData(original,Guid.NewGuid(),"operator",RetentionAttemptStatus.Committed,Proof(original,false)));
        Assert.Throws<ArgumentException>(()=>RetentionOperatorDecisionRecord.CreateData(original,Guid.NewGuid(),"operator",RetentionAttemptStatus.Aborted,Proof(original,true)));
        foreach(var target in new[]{RetentionAttemptStatus.Charged,RetentionAttemptStatus.Unknown,(RetentionAttemptStatus)99})
            Assert.Throws<ArgumentException>(()=>RetentionOperatorDecisionRecord.CreateData(original,Guid.NewGuid(),"operator",target,Proof(original,false)));
    }

    [Fact]
    public void ActorIsExactBoundedUtf8DataRatherThanAuthenticatedOrNormalizedIdentity()
    {
        var original=RetentionAttemptProtocolTests.Start();var proof=Proof(original,false);var decision=Guid.NewGuid();
        RetentionOperatorDecisionRecord Make(string actor)=>RetentionOperatorDecisionRecord.CreateData(original,decision,actor,RetentionAttemptStatus.Aborted,proof);
        Assert.Equal(new string('a',63),RetentionOperatorDecisionRecord.DecodeData(original,Make(new string('a',63)).Encode()).ActorDatabaseLogin);
        foreach(var actor in new[]{"",new string('a',64),"op\0erator","\ud800",new string('é',32)})Assert.Throws<ArgumentException>(()=>Make(actor));
        var composed=Make("é");var decomposed=Make("e\u0301");
        Assert.Equal("é",RetentionOperatorDecisionRecord.DecodeData(original,composed.Encode()).ActorDatabaseLogin);
        Assert.Equal("e\u0301",RetentionOperatorDecisionRecord.DecodeData(original,decomposed.Encode()).ActorDatabaseLogin);
        Assert.NotEqual(composed.Encode(),decomposed.Encode());
        var bytes=Make("operator").Encode();bytes[142]=255;
        Assert.Throws<ArgumentException>(()=>RetentionOperatorDecisionRecord.DecodeData(original,bytes));
    }

    [Fact]
    public void EveryTruncatedPrefixTrailingBytesAndHugeBlobLengthsRejectBeforeAllocation()
    {
        var original=RetentionAttemptProtocolTests.Start();var bytes=RetentionOperatorDecisionRecord.CreateData(original,Guid.NewGuid(),"operator",RetentionAttemptStatus.Aborted,Proof(original,false)).Encode();
        for(var length=0;length<bytes.Length;length++)Assert.Throws<ArgumentException>(()=>RetentionOperatorDecisionRecord.DecodeData(original,bytes[..length]));
        Assert.Throws<ArgumentException>(()=>RetentionOperatorDecisionRecord.DecodeData(original,[..bytes,0]));
        Assert.Throws<ArgumentException>(()=>RetentionOperatorDecisionRecord.DecodeData(original,new byte[RetentionOperatorDecisionRecord.MaximumBytes+1]));
        var actor=bytes.ToArray();BinaryPrimitives.WriteUInt32LittleEndian(actor.AsSpan(138),uint.MaxValue);
        Assert.Throws<ArgumentException>(()=>RetentionOperatorDecisionRecord.DecodeData(original,actor));
        BinaryPrimitives.WriteUInt32LittleEndian(bytes.AsSpan(142+"operator".Length),uint.MaxValue);
        Assert.Throws<ArgumentException>(()=>RetentionOperatorDecisionRecord.DecodeData(original,bytes));
    }

    [Fact]
    public void ReboundOriginalStartOrChargeRejectsAndAChangedDecisionIdIsOnlyDifferentData()
    {
        var original=RetentionAttemptProtocolTests.Start();var proof=Proof(original,false);var first=Guid.NewGuid();
        var data=RetentionOperatorDecisionRecord.CreateData(original,first,"operator",RetentionAttemptStatus.Aborted,proof);
        var command=RetentionRecordCodec.DecodeCommand(original.Command.ToArray());
        var changed=RetentionAttemptStart.Create(original.Context,original.AttemptId,original.StartedUtc.AddTicks(1),original.Envelope,command,original.Work,original.CodecWork);
        Assert.Throws<ArgumentException>(()=>RetentionOperatorDecisionRecord.DecodeData(changed,data.Encode()));
        changed=RetentionAttemptStart.Create(original.Context,original.AttemptId,original.StartedUtc,original.Envelope,command,original.Work,original.CodecWork+1);
        Assert.Throws<ArgumentException>(()=>RetentionOperatorDecisionRecord.DecodeData(changed,data.Encode()));
        Assert.Throws<ArgumentException>(()=>RetentionOperatorDecisionRecord.CreateData(original,Guid.Empty,"operator",RetentionAttemptStatus.Aborted,proof));
        var second=Guid.NewGuid();var bytes=data.Encode();second.TryWriteBytes(bytes.AsSpan(86,16),bigEndian:true,out _);
        var decoded=RetentionOperatorDecisionRecord.DecodeData(original,bytes);
        Assert.Equal(second,decoded.DecisionId);Assert.NotEqual(first,decoded.DecisionId);
        Assert.Equal(proof,decoded.OriginalObservation.ToArray()); // Data is not a signature/approval.
    }
}
