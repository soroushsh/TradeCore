using System.Collections.Immutable;
using System.Security.Cryptography;
using System.Text;

namespace TradeCore.Infrastructure.Persistence.G02;

/// <summary>TAOD1 is bounded audit DATA, not an operator approval, authenticated
/// actor, live outcome proof or execution permit. No decoder opens slot10 or
/// changes state. A future separate admin boundary must establish every authority
/// and reverify the original positive evidence before applying any decision.</summary>
internal sealed class RetentionOperatorDecisionRecord
{
    private const int FixedBytes=6+16*6+4+32+4+4;
    internal const int MaximumActorBytes=63;
    internal const int MinimumBytes=FixedBytes+1+150;
    internal const int MaximumBytes=FixedBytes+MaximumActorBytes+RetentionOutcomeRecordCodec.MaximumBytes;
    private static readonly UTF8Encoding Utf8=new(false,true);
    private readonly byte[] canonical;
    internal Guid DecisionId { get; }
    internal string ActorDatabaseLogin { get; }
    internal RetentionAttemptStatus Target { get; }
    internal ImmutableArray<byte> OriginalObservation { get; }

    private RetentionOperatorDecisionRecord(Guid decision,string actor,RetentionAttemptStatus target,byte[] proof,byte[] canonical)
    {
        DecisionId=decision;ActorDatabaseLogin=actor;Target=target;OriginalObservation=[..proof];this.canonical=canonical;
    }
    internal byte[] Encode()=>canonical.ToArray();

    internal static RetentionOperatorDecisionRecord CreateData(RetentionAttemptStart original,Guid decision,string actor,
        RetentionAttemptStatus target,byte[] originalObservation)
    {
        ArgumentNullException.ThrowIfNull(original);ArgumentNullException.ThrowIfNull(actor);ArgumentNullException.ThrowIfNull(originalObservation);
        // Known lengths reject before any caller-sized scan, encoding or copy.
        // Valid UTF-8 needs at least one byte per UTF-16 code unit; the bounded
        // strict count below still checks multibyte scalars and surrogate pairs.
        if(originalObservation.Length is <150 or >RetentionOutcomeRecordCodec.MaximumBytes ||
            actor.Length is <1 or >MaximumActorBytes || decision==Guid.Empty ||
            target is not (RetentionAttemptStatus.Committed or RetentionAttemptStatus.Aborted) || actor.Contains('\0'))throw Invalid();
        int actorByteCount;
        try { actorByteCount=Utf8.GetByteCount(actor); } catch(EncoderFallbackException){throw Invalid();}
        if(actorByteCount>MaximumActorBytes)throw Invalid();
        var actorBytes=Utf8.GetBytes(actor);
        var proof=originalObservation.ToArray();var observation=RetentionOutcomeRecordCodec.Decode(original,proof);
        if(target==RetentionAttemptStatus.Committed && observation.Kind!=RetentionAttemptFactKind.VerifiedReceipt ||
            target==RetentionAttemptStatus.Aborted && observation.Kind!=RetentionAttemptFactKind.WholeRollback)throw Invalid();
        using var buffer=new MemoryStream();using var writer=new BinaryWriter(buffer,Encoding.UTF8,true);
        writer.Write("TAOD1\0"u8);
        foreach(var id in new[]{original.Context.Owner.UserId,original.Context.Owner.AccountId,original.Context.Owner.VenueAccountId,
            original.Context.OriginalOperationId,original.AttemptId,decision})writer.Write(id.ToByteArray(bigEndian:true));
        writer.Write((int)target);writer.Write(SHA256.HashData(original.Encode()));
        writer.Write((uint)actorBytes.Length);writer.Write(actorBytes);writer.Write((uint)proof.Length);writer.Write(proof);
        if(buffer.Length>MaximumBytes)throw Invalid();
        return new(decision,actor,target,proof,buffer.ToArray());
    }

    internal static RetentionOperatorDecisionRecord DecodeData(RetentionAttemptStart original,byte[] bytes)
    {
        ArgumentNullException.ThrowIfNull(original);ArgumentNullException.ThrowIfNull(bytes);
        if(bytes.Length is <MinimumBytes or >MaximumBytes || !bytes.AsSpan(0,6).SequenceEqual("TAOD1\0"u8))throw Invalid();
        var image=bytes.ToArray();using var buffer=new MemoryStream(image,false);buffer.Position=6;
        using var reader=new BinaryReader(buffer,Encoding.UTF8,true);
        foreach(var expected in new[]{original.Context.Owner.UserId,original.Context.Owner.AccountId,original.Context.Owner.VenueAccountId,
            original.Context.OriginalOperationId,original.AttemptId})
            if(new Guid(reader.ReadBytes(16),bigEndian:true)!=expected)throw Invalid();
        var decision=new Guid(reader.ReadBytes(16),bigEndian:true);var target=(RetentionAttemptStatus)reader.ReadInt32();
        if(!reader.ReadBytes(32).AsSpan().SequenceEqual(SHA256.HashData(original.Encode())))throw Invalid();
        var actorBytes=Blob(MaximumActorBytes);string actor;
        try { actor=Utf8.GetString(actorBytes); } catch(DecoderFallbackException){throw Invalid();}
        var proof=Blob(RetentionOutcomeRecordCodec.MaximumBytes);
        if(buffer.Position!=buffer.Length)throw Invalid();
        var result=CreateData(original,decision,actor,target,proof);
        if(!result.canonical.AsSpan().SequenceEqual(image))throw Invalid();
        return result;

        byte[] Blob(int maximum)
        {
            if(buffer.Length-buffer.Position<4)throw Invalid();
            var length=reader.ReadUInt32();
            if(length>maximum || length>buffer.Length-buffer.Position)throw Invalid();
            return reader.ReadBytes((int)length);
        }
    }
    private static ArgumentException Invalid()=>new("Invalid bounded original operator-decision audit data.");
}
