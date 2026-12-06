using System.Numerics;
using System.Text;
using TradeCore.Application.FinancialArithmetic.Reservations;

namespace TradeCore.Infrastructure.Persistence.G02;

// Original synthetic evidence only. Status remains opaque, never release/finality authority.
internal sealed record RetentionObligationCertificate(ReservationOwner Owner, Guid ReservationId, Guid EpochId,
    long DependencyVersion, Guid DependencyHead, string MemberId, Guid ObligationId, Guid ParentId, Guid StageId,
    Guid? PositionId, Guid? ProtectionId, int Status, ReservationAmounts Retained, BigInteger Version,
    Guid Head, Guid ProducingOperation, Guid GenerationId, Guid WriterGrantId);

internal static class RetentionBootstrapSealCodec
{
    internal sealed record Decoded(RetentionBootstrapCodec.Artifacts Original, EntryFacts<RetentionObligationCertificate> Obligations);
    private static readonly UTF8Encoding Utf8=new(false,true);

    internal static byte[] Encode(RetentionBootstrapCodec.Artifacts original,IReadOnlyList<RetentionObligationCertificate> obligations)
    {
        ArgumentNullException.ThrowIfNull(obligations);
        if(obligations.Count is <1 or >32)throw Invalid();
        var captured=obligations.ToArray();var boot=RetentionBootstrapCodec.Encode(original);
        using var buffer=new MemoryStream();using var writer=new BinaryWriter(buffer,Utf8,true);
        writer.Write("TBS2\0"u8);Blob(boot);writer.Write(captured.Length);
        var previous=-1;var ids=new HashSet<Guid>();
        foreach(var c in captured)
        {
            var index=Validate(original,c);
            if(index<=previous || !ids.Add(c.ObligationId))throw Invalid();previous=index;
            Blob(RetentionRecordCodec.EncodeObligation(c));
        }
        return buffer.ToArray();
        void Blob(byte[] bytes)
        {
            if(bytes.Length<1 || buffer.Length+4+bytes.Length>65_536)throw Invalid();
            writer.Write(bytes.Length);writer.Write(bytes);
        }
    }

    internal static Decoded Decode(byte[] bytes)
    {
        ArgumentNullException.ThrowIfNull(bytes);
        if(bytes.Length is <5 or >65_536)throw Invalid();bytes=bytes.ToArray();
        if(bytes.AsSpan().StartsWith("TBOOT1\0"u8))return new(RetentionBootstrapCodec.Decode(bytes),new([]));
        if(!bytes.AsSpan().StartsWith("TBS2\0"u8))throw Invalid();
        using var buffer=new MemoryStream(bytes,false);buffer.Position=5;using var reader=new BinaryReader(buffer,Utf8,true);
        var original=RetentionBootstrapCodec.Decode(Blob());
        if(buffer.Length-buffer.Position<4)throw Invalid();var count=reader.ReadInt32();if(count is <1 or >32)throw Invalid();
        var obligations=new RetentionObligationCertificate[count];
        for(var i=0;i<count;i++)obligations[i]=RetentionRecordCodec.DecodeObligation(Blob());
        if(buffer.Position!=buffer.Length || !Encode(original,obligations).AsSpan().SequenceEqual(bytes))throw Invalid();
        return new(original,new(obligations));
        byte[] Blob()
        {
            if(buffer.Length-buffer.Position<4)throw Invalid();var length=reader.ReadInt32();
            if(length<1 || length>buffer.Length-buffer.Position)throw Invalid();return reader.ReadBytes(length);
        }
    }

    private static int Validate(RetentionBootstrapCodec.Artifacts boot,RetentionObligationCertificate c)
    {
        var id=boot.Admission.Request.Identity;var epoch=boot.Admission.Request.Epoch;
        if(c is null || c.Owner!=id.Owner || c.ReservationId!=id.ReservationId || c.ParentId!=id.ParentTradeId || c.StageId!=id.StageId ||
            c.EpochId!=epoch.EpochId || c.DependencyVersion!=boot.Dependencies.Version || c.DependencyHead!=boot.Dependencies.Head ||
            c.ObligationId==Guid.Empty || c.PositionId==Guid.Empty || c.ProtectionId==Guid.Empty || c.GenerationId==Guid.Empty || c.WriterGrantId==Guid.Empty ||
            c.Version!=1 || c.Head!=boot.Admission.Request.OperationId || c.ProducingOperation!=boot.Admission.Request.OperationId ||
            c.MemberId is null || Utf8.GetByteCount(c.MemberId) is <1 or >256 || c.Retained is null || !c.Retained.IsNonnegative)throw Invalid();
        for(var i=0;i<boot.Dependencies.Nodes.Count;i++)
            if(boot.Dependencies.Nodes[i].Id==c.MemberId)
            {
                if(c.Retained!=boot.Dependencies.Nodes[i].Retained)throw Invalid();return i;
            }
        throw Invalid();
    }

    internal static ProtectedDependencyWork Charge(byte[] wrapper,Decoded decoded,ProtectedDependencyWork spent)
    {
        if(decoded.Obligations.Count==0)return spent;
        long bytes=checked((4L+decoded.Obligations.Count)*wrapper.Length);long identifierBytes=0;
        foreach(var c in decoded.Obligations)
        {
            bytes=checked(bytes+RetentionRecordCodec.EncodeObligation(c).Length+RetentionRecordCodec.EncodeObligationVector(c.Retained).Length);
            identifierBytes=checked(identifierBytes+15*16+Utf8.GetByteCount(c.MemberId));
        }
        var count=decoded.Obligations.Count;
        if(!spent.TryDebit(new(Records:count,Identifiers:16L*count,IdentifierBytes:identifierBytes,Bytes:bytes,Vectors:2L*count,Checks:64L*count),out var next))throw Invalid();
        return next;
    }

    private static ArgumentException Invalid()=>new("Invalid sealed original obligation provenance.");
}
