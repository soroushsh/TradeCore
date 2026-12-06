using System.Collections.Immutable;
using System.Numerics;
using System.Text;
using TradeCore.Application.FinancialArithmetic.Envelopes;
using TradeCore.Application.FinancialArithmetic.Reservations;

namespace TradeCore.Infrastructure.Persistence.G02;

internal enum RetentionAttemptStatus { Charged=1, Committed=2, Aborted=3, Unknown=4 }
internal enum RetentionAttemptObservation { OriginalCommittedReceipt, ProvenWholeRollback, Uncertain, Contradictory }

// Operational state never grants permission to run finance. UNKNOWN is sticky;
// a separately authenticated, explicitly scoped operator decision is required.
internal static class RetentionAttemptTransitions
{
    internal static RetentionAttemptStatus Observe(RetentionAttemptStatus current,RetentionAttemptObservation observation)
    {
        if(!Enum.IsDefined(current) || !Enum.IsDefined(observation))throw new ArgumentException("Unknown attempt transition.");
        if(current==RetentionAttemptStatus.Unknown || observation==RetentionAttemptObservation.Contradictory)return RetentionAttemptStatus.Unknown;
        return (current,observation) switch
        {
            (RetentionAttemptStatus.Charged,RetentionAttemptObservation.OriginalCommittedReceipt)=>RetentionAttemptStatus.Committed,
            (RetentionAttemptStatus.Charged,RetentionAttemptObservation.ProvenWholeRollback)=>RetentionAttemptStatus.Aborted,
            (RetentionAttemptStatus.Charged,_)=>RetentionAttemptStatus.Unknown,
            (RetentionAttemptStatus.Committed,RetentionAttemptObservation.ProvenWholeRollback)=>RetentionAttemptStatus.Unknown,
            (RetentionAttemptStatus.Aborted,RetentionAttemptObservation.OriginalCommittedReceipt)=>RetentionAttemptStatus.Unknown,
            _=>current
        };
    }
}

/// <summary>TACT1 preserves the entire original invocation. Decoding evidence
/// never reconstructs an execution permit or replenishes financial/codec work.</summary>
internal sealed class RetentionAttemptStart
{
    internal const int MaximumBytes=147_456;
    internal const string Policy="g02.local.single-attempt.no-retry.v1";
    internal TrustedRetainContext Context { get; }
    internal Guid AttemptId { get; }
    internal DateTimeOffset StartedUtc { get; }
    internal DateTimeOffset OriginalDeadlineUtc { get; }
    internal ImmutableArray<byte> Envelope { get; }
    internal ImmutableArray<byte> Command { get; }
    internal ProtectedDependencyWork Work { get; }
    internal long CodecWork { get; }
    private readonly byte[] canonical;

    private RetentionAttemptStart(TrustedRetainContext context,Guid attempt,DateTimeOffset started,
        ImmutableArray<byte> envelope,ImmutableArray<byte> command,ProtectedDependencyWork work,long codecWork,DateTimeOffset deadline,byte[] bytes)
    {
        Context=context;AttemptId=attempt;StartedUtc=started;Envelope=envelope;Command=command;
        Work=work;CodecWork=codecWork;OriginalDeadlineUtc=deadline;canonical=bytes;
    }

    internal byte[] Encode()=>canonical.ToArray();

    internal static RetentionAttemptStart Create(TrustedRetainContext context,Guid attempt,DateTimeOffset started,
        ImmutableArray<byte> envelope,EntryLifecycleCommand command,ProtectedDependencyWork work,long codecWork)
    {
        ArgumentNullException.ThrowIfNull(command);
        return Capture(context,attempt,started,envelope.AsSpan(),RetentionRecordCodec.EncodeCommand(command),work,codecWork);
    }

    private static RetentionAttemptStart Capture(TrustedRetainContext context,Guid attempt,DateTimeOffset started,
        ReadOnlySpan<byte> envelope,ReadOnlySpan<byte> command,ProtectedDependencyWork work,long codecWork)
    {
        ArgumentNullException.ThrowIfNull(context);ArgumentNullException.ThrowIfNull(work);
        if(attempt==Guid.Empty || started.Offset!=TimeSpan.Zero || envelope.Length is <1 or >65_536 ||
            command.Length is <1 or >65_536 || !work.IsWithinLimit || codecWork<WriterEnvelopeCodec.OperationWork)throw Invalid();
        // Copy before validation; no mutable caller buffer survives in durable identity.
        var originalEnvelope=envelope.ToArray();var originalCommand=command.ToArray();
        var c=RetentionRecordCodec.DecodeCommand(originalCommand);
        var o=context.Owner;
        if(o is null || o.UserId==Guid.Empty || o.AccountId==Guid.Empty || o.VenueAccountId==Guid.Empty ||
            new[]{context.Principal,context.Deployment,context.Writer,context.Generation,context.Grant,context.OriginalOperationId}.Any(g=>g==Guid.Empty) ||
            context.OriginalOperationId!=c.OperationId || c.Order.Receipt.Identity.Owner!=o)throw Invalid();
        var e=WriterEnvelopeCodec.Decode(originalEnvelope,new(o.UserId,o.AccountId,o.VenueAccountId),new(WriterEnvelopeCodec.OperationWork));
        RetentionSnapshotMaterializer.ValidateEnvelope(e,c,c.Dependency?.CapacityProfileId??"",c.ExpectedVersion);
        if(e.IdempotencyKey!=c.OperationId.ToString("N") || !RetentionSnapshotMaterializer.Covers(work,e.Work.Capture) ||
            !RetentionSnapshotMaterializer.Covers(work,e.Work.PrivatePlan) || !RetentionSnapshotMaterializer.Covers(work,e.Work.Cumulative))throw Invalid();
        var a=context.Expected;
        if(a is null || a.DependencyVersion<=0 || a.AuthorizationHead==Guid.Empty || a.PermissionRevision==Guid.Empty ||
            new[]{a.AccountHead,a.LifecycleHead,a.ParentHead,a.ReservationHead,a.DependencyHead}.Any(g=>g==Guid.Empty) ||
            a.LifecycleVersion!=c.ExpectedVersion || a.LifecycleHead!=c.ExpectedHead ||
            a.AccountVersion!=e.ExpectedVersions[0].Version || a.ParentVersion!=e.ExpectedVersions[1].Version ||
            a.ReservationVersion!=e.ExpectedVersions[3].Version)throw Invalid();
        using var buffer=new MemoryStream();using var w=new BinaryWriter(buffer,Encoding.UTF8,true);
        w.Write("TACT1\0"u8);G(o.UserId);G(o.AccountId);G(o.VenueAccountId);
        G(context.Principal);G(context.Deployment);G(context.Writer);G(context.Generation);G(context.Grant);N(context.Fence);G(context.OriginalOperationId);
        N(a.RecoveryVersion);N(a.AuthorizationVersion);G(a.AuthorizationHead);G(a.PermissionRevision);N(a.AccountVersion);G(a.AccountHead);
        N(a.WriterAuthorityVersion);N(a.LifecycleVersion);G(a.LifecycleHead);N(a.ParentVersion);G(a.ParentHead);
        N(a.ReservationVersion);G(a.ReservationHead);w.Write(a.DependencyVersion);G(a.DependencyHead);
        G(attempt);w.Write(started.Ticks);w.Write(c.Order.Receipt.DeadlineUtc.Ticks);w.Write(codecWork);
        Blob(Encoding.ASCII.GetBytes(Policy));Blob(originalEnvelope);Blob(originalCommand);w.Write(RetentionRecordCodec.EncodeWork(work));
        if(buffer.Length>MaximumBytes)throw Invalid();
        return new(context,attempt,started,[..originalEnvelope],[..originalCommand],work,codecWork,c.Order.Receipt.DeadlineUtc,buffer.ToArray());
        void G(Guid value)=>w.Write(value.ToByteArray(bigEndian:true));
        void N(BigInteger value)
        {
            if(value.Sign<0 || value.GetBitLength()>4095)throw Invalid();
            Blob(value.ToByteArray(isUnsigned:true,isBigEndian:true));
        }
        void Blob(byte[] value){w.Write((uint)value.Length);w.Write(value);}
    }

    internal static RetentionAttemptStart Decode(byte[] bytes)
    {
        ArgumentNullException.ThrowIfNull(bytes);
        if(bytes.Length is <6 or >MaximumBytes || !bytes.AsSpan(0,6).SequenceEqual("TACT1\0"u8))throw Invalid();
        var original=bytes.ToArray();using var buffer=new MemoryStream(original,false);buffer.Position=6;
        using var r=new BinaryReader(buffer,Encoding.UTF8,true);
        var owner=new ReservationOwner(G(),G(),G());
        var principal=G();var deployment=G();var writer=G();var generation=G();var grant=G();var fence=N();var operation=G();
        var authority=new RetentionRecordCodec.AuthorityTuple(N(),N(),G(),G(),N(),G(),N(),N(),G(),N(),G(),N(),G(),L(),G());
        var attempt=G();var started=T();var deadline=T();var codecWork=L();
        if(!Blob(256).AsSpan().SequenceEqual(Encoding.ASCII.GetBytes(Policy)))throw Invalid();
        var envelope=Blob(65_536);var command=Blob(65_536);Available(86);var work=RetentionRecordCodec.DecodeWork(r.ReadBytes(86));
        if(buffer.Position!=buffer.Length)throw Invalid();
        var result=Capture(new(owner,principal,deployment,writer,generation,grant,fence,operation,authority),attempt,started,envelope,command,work,codecWork);
        if(result.OriginalDeadlineUtc!=deadline || !result.canonical.AsSpan().SequenceEqual(original))throw Invalid();
        return result;
        Guid G(){Available(16);return new Guid(r.ReadBytes(16),bigEndian:true);}
        long L(){Available(8);return r.ReadInt64();}
        DateTimeOffset T(){var ticks=L();if(ticks<0 || ticks>DateTimeOffset.MaxValue.Ticks)throw Invalid();return new(ticks,TimeSpan.Zero);}
        BigInteger N()
        {
            var raw=Blob(512);if(raw.Length==0)throw Invalid();
            var value=new BigInteger(raw,isUnsigned:true,isBigEndian:true);
            if(!value.ToByteArray(isUnsigned:true,isBigEndian:true).AsSpan().SequenceEqual(raw))throw Invalid();return value;
        }
        byte[] Blob(int maximum)
        {
            Available(4);var length=r.ReadUInt32();if(length>maximum)throw Invalid();Available(length);return r.ReadBytes((int)length);
        }
        void Available(long count){if(count<0 || count>buffer.Length-buffer.Position)throw Invalid();}
    }

    private static ArgumentException Invalid()=>new("Invalid bounded original attempt evidence.");
}
