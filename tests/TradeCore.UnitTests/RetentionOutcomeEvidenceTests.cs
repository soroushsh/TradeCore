using System.Buffers.Binary;
using TradeCore.Infrastructure.Persistence.G02;

namespace TradeCore.UnitTests;

public sealed class RetentionOutcomeEvidenceTests
{
    [Theory]
    [InlineData(1)] [InlineData(2)] [InlineData(3)] [InlineData(4)] [InlineData(5)] [InlineData(6)]
    public void ClosedUncertaintyRecordsPreserveOriginalIdentityAndNeverBecomeAbortOrCommitProof(int reason)
    {
        var start=RetentionAttemptProtocolTests.Start();var id=Guid.NewGuid();var original=start.Encode();
        var evidence=RetentionOutcomeEvidence.Uncertain(start,id,(RetentionUncertainty)reason);var bytes=evidence.Encode();
        var record=RetentionOutcomeRecordCodec.Decode(start,bytes);
        Assert.Equal(150,bytes.Length);Assert.Equal("TAOB1\0"u8.ToArray(),bytes[..6]);
        Assert.Equal(id,record.ObservationId);Assert.Equal(RetentionAttemptFactKind.Uncertain,record.Kind);
        Assert.Equal(RetentionAttemptObservation.Uncertain,record.Observation);Assert.Equal((RetentionUncertainty)reason,record.Reason);
        Assert.Empty(record.Payload);Assert.Equal(original,start.Encode());
        Assert.Equal(bytes,RetentionOutcomeRecordCodec.Encode(start,record));
        Assert.False(typeof(RetentionOutcomeEvidence).IsAssignableFrom(record.GetType()));
        bytes.AsSpan().Fill(0);Assert.Equal(original,start.Encode());Assert.Equal(150,evidence.Encode().Length);
    }

    [Theory]
    [InlineData(6)] [InlineData(54)] [InlineData(70)] [InlineData(102)] [InlineData(106)] [InlineData(110)] [InlineData(114)] [InlineData(146)]
    public void ReboundOwnerOperationAttemptKindObservationReasonDigestOrLengthRejects(int offset)
    {
        var start=RetentionAttemptProtocolTests.Start();var bytes=RetentionOutcomeEvidence.Uncertain(start,Guid.NewGuid(),RetentionUncertainty.MissingReceipt).Encode();
        bytes[offset]^=128;
        Assert.Throws<ArgumentException>(()=>RetentionOutcomeRecordCodec.Decode(start,bytes));
    }

    [Fact]
    public void TruncationTrailingOversizeAndHugeLengthRejectBeforePayloadAllocation()
    {
        var start=RetentionAttemptProtocolTests.Start();var bytes=RetentionOutcomeEvidence.Uncertain(start,Guid.NewGuid(),RetentionUncertainty.Restart).Encode();
        for(var length=0;length<bytes.Length;length++)Assert.Throws<ArgumentException>(()=>RetentionOutcomeRecordCodec.Decode(start,bytes[..length]));
        Assert.Throws<ArgumentException>(()=>RetentionOutcomeRecordCodec.Decode(start,[..bytes,0]));
        Assert.Throws<ArgumentException>(()=>RetentionOutcomeRecordCodec.Decode(start,new byte[RetentionOutcomeRecordCodec.MaximumBytes+1]));
        BinaryPrimitives.WriteUInt32LittleEndian(bytes.AsSpan(146),uint.MaxValue);
        Assert.Throws<ArgumentException>(()=>RetentionOutcomeRecordCodec.Decode(start,bytes));
    }

    [Fact]
    public void StableObservationRequestIsDeterministicAndDistinctIdsAreNotCollapsed()
    {
        var start=RetentionAttemptProtocolTests.Start();var id=Guid.NewGuid();
        var first=RetentionOutcomeEvidence.Uncertain(start,id,RetentionUncertainty.CommitAcknowledgementLost);
        Assert.Equal(first.Encode(),RetentionOutcomeEvidence.Uncertain(start,id,RetentionUncertainty.CommitAcknowledgementLost).Encode());
        Assert.NotEqual(first.Encode(),RetentionOutcomeEvidence.Uncertain(start,Guid.NewGuid(),RetentionUncertainty.CommitAcknowledgementLost).Encode());
        Assert.NotEqual(first.Encode(),RetentionOutcomeEvidence.Uncertain(start,id,RetentionUncertainty.RollbackAcknowledgementLost).Encode());
        Assert.Throws<ArgumentException>(()=>RetentionOutcomeEvidence.Uncertain(start,id,RetentionUncertainty.None));
        Assert.Throws<ArgumentException>(()=>RetentionOutcomeEvidence.Uncertain(start,Guid.Empty,RetentionUncertainty.Restart));
    }

    [Fact]
    public async Task StoredStartUnusedPermitAndFailedInvocationCannotAssertSuccessfulWholeRollback()
    {
        var constructor=Assert.Single(typeof(RetentionAttemptRepository.OneUsePermit).GetConstructors(
            System.Reflection.BindingFlags.Instance|System.Reflection.BindingFlags.NonPublic));
        var permit=(RetentionAttemptRepository.OneUsePermit)constructor.Invoke([RetentionAttemptProtocolTests.Start()]);
        await Assert.ThrowsAsync<ArgumentException>(()=>RetentionOutcomeEvidence.AcknowledgeRollbackAsync(permit,Guid.Empty));
        await Assert.ThrowsAsync<InvalidOperationException>(()=>RetentionOutcomeEvidence.AcknowledgeRollbackAsync(permit,Guid.NewGuid()));
        await Assert.ThrowsAsync<ArgumentNullException>(()=>permit.StageAsync(null!,null!));
        await Assert.ThrowsAsync<InvalidOperationException>(()=>RetentionOutcomeEvidence.AcknowledgeRollbackAsync(permit,Guid.NewGuid()));
    }
}
