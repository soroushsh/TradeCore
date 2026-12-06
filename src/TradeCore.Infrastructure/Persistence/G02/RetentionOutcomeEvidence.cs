using System.Collections.Immutable;
using System.Security.Cryptography;
using System.Text;
using Npgsql;
using TradeCore.Application.FinancialArithmetic.Envelopes;

namespace TradeCore.Infrastructure.Persistence.G02;

internal enum RetentionAttemptFactKind { Start=1, CommitAcknowledged=2, VerifiedReceipt=3, WholeRollback=4, Uncertain=5, Contradiction=6, Exhausted=7, OperatorDecision=8 }
internal enum RetentionUncertainty { None=0, MissingReceipt=1, ProvisionalReceipt=2, CommitAcknowledgementLost=3, InfrastructureFailure=4, Restart=5, RollbackAcknowledgementLost=6, Contradictory=7, Capacity=8 }

// Persisted data is deliberately not an authoritative live observation proof.
internal sealed record RetentionStoredObservation(Guid ObservationId,RetentionAttemptFactKind Kind,
    RetentionAttemptObservation Observation,RetentionUncertainty Reason,ImmutableArray<byte> Payload);

/// <summary>Closed live host evidence. There is no decode/restore constructor for
/// this capability, no caller-asserted commit/rollback boolean and no financial retry.</summary>
internal sealed class RetentionOutcomeEvidence
{
    internal RetentionAttemptStart Original { get; }
    internal RetentionStoredObservation Record { get; }
    private readonly byte[] canonical;
    private RetentionOutcomeEvidence(RetentionAttemptStart original,RetentionStoredObservation record)
    {
        Original=original;Record=record;canonical=RetentionOutcomeRecordCodec.Encode(original,record);
    }
    internal byte[] Encode()=>canonical.ToArray();

    internal static RetentionOutcomeEvidence Uncertain(RetentionAttemptStart original,Guid observation,RetentionUncertainty reason)
    {
        if(reason is <RetentionUncertainty.MissingReceipt or >RetentionUncertainty.RollbackAcknowledgementLost)throw new ArgumentException("Closed uncertainty reason required.");
        return new(original,new(observation,RetentionAttemptFactKind.Uncertain,RetentionAttemptObservation.Uncertain,reason,[]));
    }

    internal static async Task<RetentionOutcomeEvidence> InspectReceiptAsync(NpgsqlConnection connection,NpgsqlTransaction transaction,
        TrustedRetentionResolutionIdentity current,RetentionAttemptStart original,Guid observation,WriterCodecBudget resolutionBudget,
        CancellationToken cancellationToken=default)
    {
        if(observation==Guid.Empty)throw new ArgumentException("Stable observation identity required.");
        var result=await RetentionAttemptReceiptReader.ReadAsync(connection,transaction,current,original,resolutionBudget,cancellationToken);
        return result switch
        {
            RetentionReceiptObservation.Missing=>Uncertain(original,observation,RetentionUncertainty.MissingReceipt),
            RetentionReceiptObservation.Provisional=>Uncertain(original,observation,RetentionUncertainty.ProvisionalReceipt),
            RetentionReceiptObservation.Committed committed=>new(original,new(observation,RetentionAttemptFactKind.VerifiedReceipt,
                RetentionAttemptObservation.OriginalCommittedReceipt,RetentionUncertainty.None,committed.Original.Result)),
            _=>throw new InvalidOperationException("Unsupported original receipt observation.")
        };
    }

    internal static async Task<RetentionOutcomeEvidence> AcknowledgeRollbackAsync(RetentionAttemptRepository.OneUsePermit invocation,
        Guid observation,CancellationToken cancellationToken=default)
    {
        ArgumentNullException.ThrowIfNull(invocation);
        if(observation==Guid.Empty)throw new ArgumentException("Stable observation identity required.");
        var original=await invocation.AcknowledgeWholeRollbackAsync(cancellationToken);
        return new(original,new(observation,RetentionAttemptFactKind.WholeRollback,RetentionAttemptObservation.ProvenWholeRollback,RetentionUncertainty.None,[]));
    }
}

internal static class RetentionOutcomeRecordCodec
{
    internal const int MaximumBytes=65_536;
    private const int PrefixBytes=150;

    internal static byte[] Encode(RetentionAttemptStart original,RetentionStoredObservation record)
    {
        ArgumentNullException.ThrowIfNull(original);ArgumentNullException.ThrowIfNull(record);
        Validate(original,record);
        using var buffer=new MemoryStream();using var writer=new BinaryWriter(buffer,Encoding.UTF8,true);
        writer.Write("TAOB1\0"u8);
        foreach(var id in new[]{original.Context.Owner.UserId,original.Context.Owner.AccountId,original.Context.Owner.VenueAccountId,
            original.Context.OriginalOperationId,original.AttemptId,record.ObservationId})writer.Write(id.ToByteArray(bigEndian:true));
        writer.Write((int)record.Kind);writer.Write((int)record.Observation);writer.Write((int)record.Reason);
        writer.Write(SHA256.HashData(original.Encode()));writer.Write((uint)record.Payload.Length);writer.Write(record.Payload.AsSpan());
        return buffer.ToArray();
    }

    internal static RetentionStoredObservation Decode(RetentionAttemptStart original,byte[] bytes)
    {
        ArgumentNullException.ThrowIfNull(original);ArgumentNullException.ThrowIfNull(bytes);
        if(bytes.Length is <PrefixBytes or >MaximumBytes || !bytes.AsSpan(0,6).SequenceEqual("TAOB1\0"u8))throw Invalid();
        var image=bytes.ToArray();using var buffer=new MemoryStream(image,false);buffer.Position=6;
        using var reader=new BinaryReader(buffer,Encoding.UTF8,true);
        var owner=original.Context.Owner;
        foreach(var expected in new[]{owner.UserId,owner.AccountId,owner.VenueAccountId,original.Context.OriginalOperationId,original.AttemptId})
            if(new Guid(reader.ReadBytes(16),bigEndian:true)!=expected)throw Invalid();
        var id=new Guid(reader.ReadBytes(16),bigEndian:true);
        var kind=(RetentionAttemptFactKind)reader.ReadInt32();var observation=(RetentionAttemptObservation)reader.ReadInt32();var reason=(RetentionUncertainty)reader.ReadInt32();
        if(!reader.ReadBytes(32).AsSpan().SequenceEqual(SHA256.HashData(original.Encode())))throw Invalid();
        var length=reader.ReadUInt32();if(length>MaximumBytes-PrefixBytes || length!=buffer.Length-buffer.Position)throw Invalid();
        var result=new RetentionStoredObservation(id,kind,observation,reason,[..reader.ReadBytes((int)length)]);
        if(!Encode(original,result).AsSpan().SequenceEqual(image))throw Invalid();
        return result;
    }

    private static void Validate(RetentionAttemptStart original,RetentionStoredObservation record)
    {
        if(record.ObservationId==Guid.Empty || record.Payload.IsDefault || record.Payload.Length>MaximumBytes-PrefixBytes ||
            !Enum.IsDefined(record.Kind) || !Enum.IsDefined(record.Observation) || !Enum.IsDefined(record.Reason))throw Invalid();
        switch(record.Kind)
        {
            case RetentionAttemptFactKind.VerifiedReceipt:
                if(record.Observation!=RetentionAttemptObservation.OriginalCommittedReceipt || record.Reason!=RetentionUncertainty.None ||
                    RetentionRecordCodec.DecodeResult(record.Payload.ToArray()).OperationId!=original.Context.OriginalOperationId)throw Invalid();
                break;
            case RetentionAttemptFactKind.WholeRollback:
                if(record.Observation!=RetentionAttemptObservation.ProvenWholeRollback || record.Reason!=RetentionUncertainty.None || !record.Payload.IsEmpty)throw Invalid();
                break;
            case RetentionAttemptFactKind.Uncertain:
                if(record.Observation!=RetentionAttemptObservation.Uncertain || record.Reason is <RetentionUncertainty.MissingReceipt or >RetentionUncertainty.RollbackAcknowledgementLost || !record.Payload.IsEmpty)throw Invalid();
                break;
            default:throw Invalid();
        }
    }
    private static ArgumentException Invalid()=>new("Invalid bounded original outcome record.");
}
