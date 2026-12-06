using System.Numerics;
using System.Text;

namespace TradeCore.Application.FinancialArithmetic.Reservations;

public enum ProtectedDependencyOutcome { Retain, Hold, Reject, OriginalReplay }
public enum ProtectedDependencyState { Open, Pending, Partial, Unknown, Terminal }
public enum ProtectedDependencyPurpose { EntryOrder, Position, Protection, ReducingOrder, OcoBranch }
public sealed record ProtectedDependencyNode(string Id, Guid OrderId, Guid Generation, Guid SourceFillId,
    string BucketId, ProtectedDependencyState State, ReservationAmounts Retained, long Revision, DateTimeOffset ObservedUtc,
    ProtectedDependencyPurpose Purpose = ProtectedDependencyPurpose.Position);
public sealed record ProtectedDependencyEdge(string From, string To);
public sealed record ProtectedDependencyHistory(string Id, string Predecessor, long Revision);

/// <summary>Owner-approved OFFLINE SYNTHETIC maxima. Not registered in production configuration.</summary>
public static class ProtectedDependencyBounds
{
    public const int Items = 32, Edges = 64, Records = 128, EvidenceBytes = 65_536, IdentifierBytes = 256;
    public const long WorkUnits = 100_000;
    public static bool Contains(int items,int edges,int records,long evidenceBytes,int identifierBytes,long workUnits) =>
        items is >=0 and <=Items && edges is >=0 and <=Edges && records is >=0 and <=Records &&
        evidenceBytes is >=0 and <=EvidenceBytes && identifierBytes is >=0 and <=IdentifierBytes && workUnits is >=0 and <=WorkUnits;
}

/// <summary>PDR-W1 logical events, not elapsed time, RAM, or a retry budget.</summary>
public sealed record ProtectedDependencyWork(long Nodes = 0, long Edges = 0, long Records = 0,
    long Identifiers = 0, long IdentifierBytes = 0, long Bytes = 0, long Vectors = 0,
    long StagePasses = 0, long CommitPasses = 0, long Checks = 0)
{
    public long Units => checked(Nodes + Edges + Records + Identifiers + IdentifierBytes + Bytes +
        4 * Vectors + StagePasses + CommitPasses + Checks);
    public bool IsWithinLimit => new[]{Nodes,Edges,Records,Identifiers,IdentifierBytes,Bytes,Vectors,StagePasses,CommitPasses,Checks}
        .All(n=>n is >=0 and <=ProtectedDependencyBounds.WorkUnits) && Units<=ProtectedDependencyBounds.WorkUnits;
    public bool TryDebit(ProtectedDependencyWork debit,out ProtectedDependencyWork next)
    {
        next=this;
        if(!IsWithinLimit||!debit.IsWithinLimit)return false;
        var candidate=this+debit;if(!candidate.IsWithinLimit)return false;next=candidate;return true;
    }
    // A caller-supplied cumulative seed cannot erase any already established event.
    // Use component floors, not just Units: PDR-W1 event attribution must survive too.
    internal ProtectedDependencyWork Include(ProtectedDependencyWork minimum) => new(
        Math.Max(Nodes,minimum.Nodes),Math.Max(Edges,minimum.Edges),Math.Max(Records,minimum.Records),
        Math.Max(Identifiers,minimum.Identifiers),Math.Max(IdentifierBytes,minimum.IdentifierBytes),
        Math.Max(Bytes,minimum.Bytes),Math.Max(Vectors,minimum.Vectors),
        Math.Max(StagePasses,minimum.StagePasses),Math.Max(CommitPasses,minimum.CommitPasses),Math.Max(Checks,minimum.Checks));
    public static ProtectedDependencyWork operator +(ProtectedDependencyWork a, ProtectedDependencyWork b) =>
        new(a.Nodes+b.Nodes,a.Edges+b.Edges,a.Records+b.Records,a.Identifiers+b.Identifiers,
            a.IdentifierBytes+b.IdentifierBytes,a.Bytes+b.Bytes,a.Vectors+b.Vectors,
            a.StagePasses+b.StagePasses,a.CommitPasses+b.CommitPasses,a.Checks+b.Checks);
}

public sealed record ProtectedDependencyEvaluation(ProtectedDependencyOutcome Outcome, string Reason,
    ProtectedDependencyWork Work);
public sealed record ProtectedDependencyRequest(string CapacityProfileId, ProtectedDependencyFacts? Facts,
    ReservationChangeKind? RequestedChange = null, ReservationAmounts? RequestedAmounts = null);

/// <summary>Detached bounded synthetic facts, never external authentication or release authority.
/// PDR-S1 grammar: strict UTF-8 length-prefixed identifiers, little-endian BinaryWriter fixed
/// integers/Guids, signed little-endian native integers with lengths; ordered sections and opaque
/// history-context bytes. Every supplied occurrence counts. No public mutable collection escapes.</summary>
public sealed class ProtectedDependencyFacts : IEquatable<ProtectedDependencyFacts>
{
    private readonly ProtectedDependencyNode[] nodes;
    private readonly ProtectedDependencyEdge[] edges;
    private readonly ProtectedDependencyHistory[] history;
    private readonly byte[] canonical;
    public EntryOrderFacts Order { get; }
    public long Version { get; }
    public Guid Head { get; }
    public bool Complete { get; }
    public DateTimeOffset BoundaryUtc { get; }
    public int IntegerBits { get; }
    public int EvidenceBytes => canonical.Length;
    // Read-only assembly boundary for the additive persistence codec. The original
    // PDR-S1 producer, bytes, capture work and evaluator remain unchanged.
    internal ReadOnlySpan<byte> CanonicalSpan => canonical;
    public ProtectedDependencyWork CaptureWork { get; }
    public IReadOnlyList<ProtectedDependencyNode> Nodes => Array.AsReadOnly(nodes);
    public IReadOnlyList<ProtectedDependencyEdge> Edges => Array.AsReadOnly(edges);
    public IReadOnlyList<ProtectedDependencyHistory> History => Array.AsReadOnly(history);

    private ProtectedDependencyFacts(EntryOrderFacts order, long version, Guid head, bool complete,
        DateTimeOffset boundary, int bits, ProtectedDependencyNode[] nodes, ProtectedDependencyEdge[] edges,
        ProtectedDependencyHistory[] history, byte[] canonical, ProtectedDependencyWork capture)
    { Order=order;Version=version;Head=head;Complete=complete;BoundaryUtc=boundary;IntegerBits=bits;
        this.nodes=nodes;this.edges=edges;this.history=history;this.canonical=canonical;CaptureWork=capture; }

    public static ProtectedDependencyFacts Create(EntryOrderFacts order, long version, Guid head, bool complete,
        DateTimeOffset boundaryUtc, int integerBits, IEnumerable<ProtectedDependencyNode> nodes,
        IEnumerable<ProtectedDependencyEdge> edges, IEnumerable<ProtectedDependencyHistory> history,
        ReadOnlySpan<byte> historyContext = default)
    {
        ArgumentNullException.ThrowIfNull(order);
        var m=new DependencyMeter();
        if (!m.Check(integerBits > 0) || !m.Check(integerBits <= 65_536)) throw new ArgumentException("Unsupported original numeric bound.");
        // Reject size before copying. Numeric magnitude is checked before any formatting/allocation.
        if (!m.Check(historyContext.Length <= ProtectedDependencyBounds.EvidenceBytes)) throw new ArgumentException("evidence-bytes");
        var ns=Copy(nodes,ProtectedDependencyBounds.Items,m,0);
        var es=Copy(edges,ProtectedDependencyBounds.Edges,m,1);
        var hs=Copy(history,ProtectedDependencyBounds.Records,m,2);
        using var stream=new MemoryStream();
        using var writer=new BinaryWriter(stream,new UTF8Encoding(false,true),true);
        void WriteBytes(ReadOnlySpan<byte> bytes)
        {
            m.Fixed();
            if (!ProtectedDependencyBounds.Contains(ns.Length,es.Length,hs.Length,stream.Length+bytes.Length,0,m.Work.Units)) throw new ArgumentException("evidence-bytes");
            m.Bytes(bytes.Length);writer.Write(bytes);
        }
        void Number(long n) { Span<byte> b=stackalloc byte[8];System.Buffers.Binary.BinaryPrimitives.WriteInt64LittleEndian(b,n);WriteBytes(b); }
        void GuidValue(Guid id) { Span<byte> b=stackalloc byte[16];id.TryWriteBytes(b);WriteBytes(b); }
        void Id(string id, bool empty = false)
        {
            ArgumentNullException.ThrowIfNull(id);
            m.Fixed();if(id.Length>ProtectedDependencyBounds.IdentifierBytes)throw new ArgumentException("identifier-bytes");
            var size=new UTF8Encoding(false,true).GetByteCount(id);
            m.Fixed();if(size>ProtectedDependencyBounds.IdentifierBytes||(!empty&&size==0))throw new ArgumentException("identifier-bytes");
            Number(size);m.Identifier(size);m.Fixed();
            if(stream.Length+size>ProtectedDependencyBounds.EvidenceBytes)throw new ArgumentException("evidence-bytes");
            writer.Write(new UTF8Encoding(false,true).GetBytes(id));
        }
        void Integer(BigInteger n)
        {
            m.Fixed();if(n.GetBitLength()>integerBits)throw new ArgumentException("integer-bits");
            m.Fixed();if(n.Sign<0&&(-n).GetBitLength()>integerBits)throw new ArgumentException("integer-bits");
            var size=n.GetByteCount();Number(size);WriteBytes(n.ToByteArray());
        }
        void Vector(ReservationAmounts a)
        { ArgumentNullException.ThrowIfNull(a);Integer(a.Margin.Value);Integer(a.Risk.Value);Integer(a.Logical);Integer(a.ProtectedClose); }
        var i=order.Receipt.Identity;var e=order.Epoch;
        Number(1); // PDR-S1
        foreach(var id in new[]{i.Owner.UserId,i.Owner.AccountId,i.Owner.VenueAccountId,i.ParentTradeId,i.StageId,
            i.ReservationId,i.InstrumentId,i.Signal.SourceId,i.Signal.SignalId,i.LegId??Guid.Empty,
            order.Receipt.OriginOperationId,order.Receipt.ValidationEvidenceId,order.Receipt.ConfigurationRevision,
            order.OrderId,order.OrderGeneration,e.EpochId,e.ProfileId}) {m.Fixed();GuidValue(id);}
        Number((int)i.Direction);Number((int)i.PositionMode);Number(e.ProfileVersion);Id(e.ProfileHash);
        Number(i.LegId.HasValue?1:0);
        Number(order.Receipt.SignalRevision);Number(order.Receipt.ReceivedUtc.Ticks);Number(order.Receipt.DeadlineUtc.Ticks);
        Number(order.Receipt.Policy.Minutes);
        Number(order.Receipt.Policy.ParentDeadline.HasValue?1:0);Number(order.Receipt.Policy.ParentDeadline?.Ticks??0);
        Number(order.Receipt.Policy.StageDeadline.HasValue?1:0);Number(order.Receipt.Policy.StageDeadline?.Ticks??0);
        Integer(order.AcceptedQuantity.Value);Number(version);GuidValue(head);Number(complete?1:0);
        Number(boundaryUtc.Ticks);Number(boundaryUtc.Offset.Ticks);Number(integerBits);Number(ns.Length);
        foreach(var n in ns)
        {m.Node();Id(n.Id);GuidValue(n.OrderId);GuidValue(n.Generation);GuidValue(n.SourceFillId);Id(n.BucketId);
            Number((int)n.State);Number((int)n.Purpose);Vector(n.Retained);Number(n.Revision);Number(n.ObservedUtc.Ticks);Number(n.ObservedUtc.Offset.Ticks);m.Fixed();}
        Number(es.Length);foreach(var edge in es){m.Edge();Id(edge.From);Id(edge.To);m.Fixed();}
        Number(hs.Length);foreach(var h in hs){m.Record();Id(h.Id);Id(h.Predecessor,true);Number(h.Revision);m.Fixed();}
        Number(historyContext.Length);WriteBytes(historyContext);
        // The detached final copy is a distinct byte operation.
        m.Bytes(stream.Length);var bytes=stream.ToArray();
        return new(order,version,head,complete,boundaryUtc,integerBits,ns,es,hs,bytes,m.Work);
    }

    private static T[] Copy<T>(IEnumerable<T> source,int max,DependencyMeter m,int kind)
    {
        ArgumentNullException.ThrowIfNull(source);var list=new List<T>();
        using var iterator=source.GetEnumerator();
        while(m.Check(iterator.MoveNext()))
        {
            m.Fixed();if(list.Count==max)throw new ArgumentException("item-count");
            if(kind==0)m.Node();else if(kind==1)m.Edge();else m.Record();
            var item=iterator.Current;m.Fixed();if(item is null)throw new ArgumentException("null-item");list.Add(item);
        }
        return list.ToArray();
    }
    internal bool Same(ProtectedDependencyFacts? other, DependencyMeter m)
    {
        if(!m.Check(other is not null))return false;
        m.Fixed();if(canonical.Length!=other!.canonical.Length)return false;
        m.Bytes(2L*canonical.Length);return canonical.AsSpan().SequenceEqual(other.canonical);
    }
    public bool Equals(ProtectedDependencyFacts? other) => other is not null && canonical.AsSpan().SequenceEqual(other.canonical);
    public override bool Equals(object? obj)=>obj is ProtectedDependencyFacts other&&Equals(other);
    public override int GetHashCode()=>HashCode.Combine(Version,Head,canonical.Length);
}

internal sealed class DependencyMeter
{
    internal ProtectedDependencyWork Work { get; private set; }
    internal DependencyMeter(ProtectedDependencyWork? spent = null)
    { Work=spent??new();if(!Work.IsWithinLimit)throw new DependencyWorkExceeded(Work); }
    private void Add(ProtectedDependencyWork value)
    { if(!Work.TryDebit(value,out var next))throw new DependencyWorkExceeded(Work);Work=next; }
    internal bool Check(bool value){Fixed();return value;}
    internal void Fixed()=>Add(new(Checks:1));
    internal void Node()=>Add(new(Nodes:1));
    internal void Edge()=>Add(new(Edges:1));
    internal void Record()=>Add(new(Records:1));
    internal void Vector()=>Add(new(Vectors:1));
    internal void Bytes(long bytes)=>Add(new(Bytes:bytes));
    internal void Identifier(long bytes)=>Add(new(Identifiers:1,IdentifierBytes:bytes));
    internal bool Id(string a,string b)
    {
        if(!Check(a.Length<=ProtectedDependencyBounds.IdentifierBytes)||!Check(b.Length<=ProtectedDependencyBounds.IdentifierBytes))return false;
        var encoding=new UTF8Encoding(false,true);
        try {Identifier(encoding.GetByteCount(a)+encoding.GetByteCount(b));return string.Equals(a,b,StringComparison.Ordinal);}
        catch(EncoderFallbackException){return false;}
    }
}
internal sealed class DependencyWorkExceeded(ProtectedDependencyWork work) : ArithmeticException("dependency-work")
{internal ProtectedDependencyWork Work { get; }=work;}

internal sealed class DependencyIdComparer(DependencyMeter meter) : IEqualityComparer<string>
{
    public bool Equals(string? a,string? b)=>a is not null&&b is not null&&meter.Id(a,b);
    public int GetHashCode(string id)
    {
        meter.Identifier(Encoding.UTF8.GetByteCount(id));
        // Fixed hash, not process-random string hashing: work traces are reproducible.
        unchecked { var hash=2166136261u;foreach(var c in id){hash^=c;hash*=16777619u;}return (int)hash; }
    }
}

/// <summary>Pure deterministic evaluation over immutable trusted synthetic caller facts.
/// Returns no effect, release vector or financial capability. No IO, clock, registry or commit.</summary>
public static class ProtectedDependencyEvaluator
{
    private static bool WithinBits(BigInteger value,int bits)=>value.GetBitLength()<=bits&&
        (value.Sign>=0||(-value).GetBitLength()<=bits);
    private static bool WithinBits(ReservationAmounts value,int bits)=>
        WithinBits(value.Margin.Value,bits)&WithinBits(value.Risk.Value,bits)&WithinBits(value.Logical,bits)&WithinBits(value.ProtectedClose,bits);
    public static ProtectedDependencyEvaluation Evaluate(EntryLifecycleSnapshot snapshot,EntryLifecycleCommand command,
        ProtectedDependencyWork? spent = null)
    {
        if(spent is not null&&!spent.IsWithinLimit)return new(ProtectedDependencyOutcome.Reject,"invalid-work-budget",new());
        var seed=spent??new();
        if(snapshot.Receipt is null && command.Dependency?.Facts is { } captured)seed=seed.Include(captured.CaptureWork);
        if(!seed.IsWithinLimit)return new(ProtectedDependencyOutcome.Reject,"dependency-work",spent??new());
        var m=new DependencyMeter(seed);
        ProtectedDependencyEvaluation Result(ProtectedDependencyOutcome outcome,string reason)=>new(outcome,reason,m.Work);
        try
        {
            if(!m.Check(command.Order?.Receipt is not null))return Result(ProtectedDependencyOutcome.Reject,"invalid-contract");
            var epoch=command.Order!.Epoch;
            m.Fixed(); // Preserve the debit of the original m.Check(epoch is not null).
            if(epoch is null||!m.Check(command.Order.OrderId!=Guid.Empty)||!m.Check(command.Order.OrderGeneration!=Guid.Empty)||
                !m.Check(command.Order.AcceptedQuantity.Value.Sign>0)||!m.Check(command.OperationId!=Guid.Empty)||
                !m.Check(command.ConsumeOperationId!=Guid.Empty)||!m.Check(command.ReleaseOperationId!=Guid.Empty)||
                !m.Check(command.OperationId!=command.ConsumeOperationId)||!m.Check(command.OperationId!=command.ReleaseOperationId)||
                !m.Check(command.ConsumeOperationId!=command.ReleaseOperationId)||!m.Check(command.OperationId!=command.Order.Receipt.OriginOperationId)||
                !m.Check(command.ConsumeOperationId!=command.Order.Receipt.OriginOperationId)||!m.Check(command.ReleaseOperationId!=command.Order.Receipt.OriginOperationId))
                return Result(ProtectedDependencyOutcome.Reject,"invalid-contract");
            if(!m.Check(command.Order.Receipt.Identity.Owner==snapshot.Owner))return Result(ProtectedDependencyOutcome.Reject,"ownership");
            if(!m.Check(snapshot.WriterFence==snapshot.CurrentFence))return Result(ProtectedDependencyOutcome.Reject,"stale-writer");
            if(m.Check(snapshot.Receipt is not null))
            {
                m.Record();var old=snapshot.Receipt!.Request;var a=old.Dependency;var b=command.Dependency;
                var equal=m.Check((old with {Dependency=null})==(command with {Dependency=null}));
                if(m.Check(a is null)||m.Check(b is null))equal=false;
                else
                {
                    equal&=m.Id(a!.CapacityProfileId,b!.CapacityProfileId);equal&=m.Check(a.RequestedChange==b.RequestedChange);
                    m.Vector();equal&=m.Check(a.RequestedAmounts==b.RequestedAmounts);
                    equal&=a.Facts is null?m.Check(b.Facts is null):a.Facts.Same(b.Facts,m);
                }
                return Result(equal?ProtectedDependencyOutcome.OriginalReplay:ProtectedDependencyOutcome.Reject,equal?"original-replay":"payload-conflict");
            }
            var request=command.Dependency;
            if(!m.Check(request is not null))return Result(ProtectedDependencyOutcome.Reject,"missing-request");
            if(m.Check(request!.RequestedChange is not null))return Result(ProtectedDependencyOutcome.Reject,"unsupported-financial-change");
            if(m.Check(request.RequestedAmounts is not null))return Result(ProtectedDependencyOutcome.Reject,"unsupported-financial-vector");
            if(!m.Check(request.CapacityProfileId is not null)||!m.Check(request.CapacityProfileId!.Length<=ProtectedDependencyBounds.IdentifierBytes))
                return Result(ProtectedDependencyOutcome.Reject,"identifier-bytes");
            var profileIdBytes=new UTF8Encoding(false,true).GetByteCount(request.CapacityProfileId!);
            m.Identifier(profileIdBytes);
            if(!m.Check(profileIdBytes<=ProtectedDependencyBounds.IdentifierBytes))return Result(ProtectedDependencyOutcome.Reject,"identifier-bytes");
            var profile=snapshot.HistoricalProfile;
            if(!m.Check(profile is not null))return Result(ProtectedDependencyOutcome.Reject,"historical-profile-unavailable");
            if(!m.Id(request.CapacityProfileId!,profile!.Id)||!m.Check(profile.Version==epoch.ProfileVersion)||
                !m.Id(profile.Hash,epoch.ProfileHash))return Result(ProtectedDependencyOutcome.Reject,"original-profile-binding");
            if(!m.Check(profile.Limits.IntegerBits>0)||!m.Check(profile.Limits.IntegerBits<=65_536))
                return Result(ProtectedDependencyOutcome.Reject,"unsupported-numeric-profile");
            var reservation=snapshot.Reservation;var priorState=snapshot.State;var receipt=command.Order.Receipt;
            m.Record(); // Existing admission receipt read from the caller's authority.
            if(!m.Check(priorState is not null)||!m.Check(priorState!.Order==command.Order)||
                !m.Check(reservation.Identity==receipt.Identity)||!m.Check(reservation.Epoch==command.Order.Epoch)||
                !m.Check(snapshot.Admission.Request.OperationId==receipt.OriginOperationId)||
                !m.Check(snapshot.Admission.Request.Kind==ReservationChangeKind.Admit)||
                !m.Check(snapshot.Admission.Request.Identity==receipt.Identity)||!m.Check(snapshot.Admission.Request.Epoch==command.Order.Epoch))
                return Result(ProtectedDependencyOutcome.Reject,"original-admission-binding");
            m.Identifier(2L*command.Order.Epoch!.ProfileHash.Length);m.Fixed();
            if(!snapshot.Domain.IsCompatible(command.Order.Epoch))return Result(ProtectedDependencyOutcome.Reject,"admission-domain-binding");
            if(!m.Check(command.ExpectedVersion==priorState.Version)||!m.Check(command.ExpectedHead==priorState.Head))
                return Result(ProtectedDependencyOutcome.Reject,"lifecycle-version-or-head");
            foreach(var value in new[]{reservation.Granted,reservation.Consumed,reservation.Released,reservation.Remaining,priorState.Consumed,priorState.Released})
            {
                m.Vector();if(!WithinBits(value,profile.Limits.IntegerBits))return Result(ProtectedDependencyOutcome.Reject,"original-numeric-bound");
                m.Vector();if(!value.IsNonnegative)return Result(ProtectedDependencyOutcome.Reject,"negative-authority-vector");
                m.Fixed();
            }
            m.Vector();var sameGrant=m.Check(snapshot.Admission.Next.Granted==reservation.Granted);
            m.Vector();var sameConsume=m.Check(reservation.Consumed==priorState.Consumed);
            m.Vector();var sameRelease=m.Check(reservation.Released==priorState.Released);
            m.Vector();var nonnegative=m.Check(reservation.Remaining.IsNonnegative);
            m.Vector();var used=reservation.Consumed+reservation.Released;
            m.Vector();var all=used+reservation.Remaining;
            m.Vector();var conserved=m.Check(all==reservation.Granted);
            if(!sameGrant||!sameConsume||!sameRelease||!nonnegative||!conserved)
                return Result(ProtectedDependencyOutcome.Reject,"unreconciled-reservation-effects");
            if(m.Check(command.Fill is not null)||m.Check(command.Attribution is not null)||m.Check(command.Cancellation is not null)||
                m.Check(command.Unused is not null)||m.Check(command.ProfileHistory is not null))
                return Result(ProtectedDependencyOutcome.Reject,"mixed-financial-input");
            if(!m.Check(command.EvaluationUtc.Offset==TimeSpan.Zero)||!m.Check(command.EvaluationUtc>=priorState.Eligibility.LatestEvaluationUtc))
                return Result(ProtectedDependencyOutcome.Reject,"dependency-chronology");
            var facts=request.Facts;var root=snapshot.Dependencies;
            if(!m.Check(snapshot.DependencyReceiptCount>=0)||!m.Check(snapshot.DependencyReceiptCount<=ProtectedDependencyBounds.Records-(facts?.History.Count??0)))
                return Result(ProtectedDependencyOutcome.Reject,"combined-history-receipt-limit");
            // PDR-S1 command envelope surrounds the canonical fact body: three operation IDs,
            // expected head/version, UTC ticks/offset, nullable change/vector tags and profile ID.
            m.Fixed();var envelopeBytes=checked(3L*16+16+8+command.ExpectedVersion.GetByteCount()+16+2*8+
                8+profileIdBytes);
            if(!m.Check((facts?.EvidenceBytes??0)+envelopeBytes<=ProtectedDependencyBounds.EvidenceBytes))
                return Result(ProtectedDependencyOutcome.Reject,"evidence-envelope-bytes");
            if(!m.Check(facts is not null)||!m.Check(root is not null))return Result(ProtectedDependencyOutcome.Hold,"missing-authoritative-dependencies");
            if(!m.Check(facts!.Order==command.Order))return Result(ProtectedDependencyOutcome.Reject,"original-order-binding");
            if(!m.Check(facts.IntegerBits==profile.Limits.IntegerBits))return Result(ProtectedDependencyOutcome.Reject,"original-profile-binding");
            if(!m.Check(facts.Version>0)||!m.Check(facts.Head!=Guid.Empty)||!m.Check(facts.Version==root!.Version)||!m.Check(facts.Head==root.Head))
                return Result(ProtectedDependencyOutcome.Reject,"dependency-version-or-head");
            if(!m.Check(facts.BoundaryUtc.Offset==TimeSpan.Zero)||!m.Check(facts.BoundaryUtc>=command.Order.Receipt.ReceivedUtc)||
                !m.Check(command.EvaluationUtc>=facts.BoundaryUtc))
                return Result(ProtectedDependencyOutcome.Reject,"dependency-chronology");
            if(!m.Check(facts.Complete)||!m.Check(root.Complete))return Result(ProtectedDependencyOutcome.Hold,"incomplete-coverage");
            if(!m.Check(facts.Nodes.Count==root.Nodes.Count)||!m.Check(facts.History.Count==root.History.Count))
                return Result(ProtectedDependencyOutcome.Hold,"missing-member-or-history");
            var total=ReservationAmounts.Zero;var hold=false;
            var nodeIds=new HashSet<string>(new DependencyIdComparer(m));var buckets=new HashSet<string>(new DependencyIdComparer(m));
            for(var n=0;m.Check(n<facts.Nodes.Count);n++)
            {
                m.Node();var node=facts.Nodes[n];m.Vector();
                if(!m.Check(node.Retained.IsNonnegative))return Result(ProtectedDependencyOutcome.Reject,"negative-retained-vector");
                if(!m.Check(Enum.IsDefined(node.State))||!m.Check(Enum.IsDefined(node.Purpose))||!m.Check(node.Revision>0)||!m.Check(node.OrderId!=Guid.Empty)||!m.Check(node.Generation!=Guid.Empty)||
                    !m.Check(node.ObservedUtc.Offset==TimeSpan.Zero)||!m.Check(node.ObservedUtc>=command.Order.Receipt.ReceivedUtc)||!m.Check(node.ObservedUtc<=facts.BoundaryUtc))
                    return Result(ProtectedDependencyOutcome.Reject,"invalid-member");
                m.Fixed();if(!nodeIds.Add(node.Id))return Result(ProtectedDependencyOutcome.Reject,"duplicate-entitlement");
                m.Fixed();if(!buckets.Add(node.BucketId))return Result(ProtectedDependencyOutcome.Reject,"duplicate-entitlement");
                if(m.Check(node.SourceFillId!=Guid.Empty))for(var j=0;m.Check(j<n);j++)
                {
                    m.Node();var prior=facts.Nodes[j];
                    if(m.Check(prior.SourceFillId==node.SourceFillId)&&
                        (!m.Check(prior.OrderId==node.OrderId)||!m.Check(prior.Generation==node.Generation)))
                        return Result(ProtectedDependencyOutcome.Reject,"cross-order-source-ownership");
                }
                m.Vector();total+=node.Retained;
                hold|=m.Check(node.State==ProtectedDependencyState.Unknown);
            }
            for(var k=0;m.Check(k<facts.Edges.Count);k++)
            {
                m.Edge();var edge=facts.Edges[k];var from=-1;var to=-1;
                for(var n=0;m.Check(n<facts.Nodes.Count);n++)
                {m.Node();if(m.Id(facts.Nodes[n].Id,edge.From))from=n;if(m.Id(facts.Nodes[n].Id,edge.To))to=n;}
                // Ownership links form a forward DAG in canonical node order. Cycles fail closed.
                if(!m.Check(from>=0)||!m.Check(to>from))return Result(ProtectedDependencyOutcome.Reject,"orphan-or-cyclic-edge");
            }
            var predecessor="";long revision=0;var historyIds=new HashSet<string>(new DependencyIdComparer(m));
            for(var h=0;m.Check(h<facts.History.Count);h++)
            {
                m.Record();var record=facts.History[h];
                if(!m.Id(predecessor,record.Predecessor)||!m.Check(record.Revision>revision))return Result(ProtectedDependencyOutcome.Reject,"history-chain");
                m.Fixed();if(!historyIds.Add(record.Id))return Result(ProtectedDependencyOutcome.Reject,"duplicate-history");
                predecessor=record.Id;revision=record.Revision;
            }
            m.Vector();if(!m.Check(total==snapshot.Reservation.Remaining))return Result(ProtectedDependencyOutcome.Reject,"retained-partition");
            if(!facts.Same(root,m))return Result(ProtectedDependencyOutcome.Reject,"dependency-content-conflict");
            return Result(hold?ProtectedDependencyOutcome.Hold:ProtectedDependencyOutcome.Retain,hold?"unknown-retained":"all-protection-retained");
        }
        catch(DependencyWorkExceeded ex){return new(ProtectedDependencyOutcome.Reject,"dependency-work",ex.Work);}
        catch(EncoderFallbackException){return Result(ProtectedDependencyOutcome.Reject,"invalid-identifier-encoding");}
    }

    public static ProtectedDependencyWork CompareRoots(ProtectedDependencyFacts? expected,ProtectedDependencyFacts? actual,
        ProtectedDependencyWork spent,out bool equal)
    {
        var m=new DependencyMeter(spent);
        try {equal=expected is null?m.Check(actual is null):expected.Same(actual,m);return m.Work;}
        catch(DependencyWorkExceeded ex){equal=false;return ex.Work;}
    }

    /// <summary>Bounded counterpart of the existing caller's canonical-history checks.
    /// No LINQ sorting/grouping or unmetered history traversal is used for a guarded entry.</summary>
    public static ProtectedDependencyEvaluation ValidateCallerHistory(IReadOnlyList<EntryLifecycleReceipt> receipts,
        EntryLifecycleState entry, ReservationAccountState resource, ProtectedDependencyWork spent,int integerBits)
    {
        var m=new DependencyMeter(spent);
        ProtectedDependencyEvaluation Result(bool valid)=>new(valid?ProtectedDependencyOutcome.Retain:ProtectedDependencyOutcome.Reject,
            valid?"caller-history-retained":"invalid-caller-history",m.Work);
        bool EqualUnused(EntryUnusedAttribution a,EntryUnusedAttribution b)
        {
            m.Fixed();var order=a.Order==b.Order;
            m.Identifier(32);var evidence=a.CancellationEvidenceId==b.CancellationEvidenceId;
            m.Identifier(32);var revision=a.AttributionRevision==b.AttributionRevision;
            m.Vector();var unused=a.ProvenUnused==b.ProvenUnused;m.Vector();var retained=a.Retained==b.Retained;
            return order&evidence&revision&unused&retained;
        }
        bool Equal<T>(T a,T b)
        {
            if(a is EntryUnusedAttribution x&&b is EntryUnusedAttribution y)return EqualUnused(x,y);
            if(a is EntryUnusedSupersession s&&b is EntryUnusedSupersession t)
            {var same=EqualUnused(s.Observation,t.Observation);m.Identifier(32);return same&(s.ResolvingEvidenceId==t.ResolvingEvidenceId);}
            m.Fixed();return EqualityComparer<T>.Default.Equals(a,b);
        }
        bool Contains<T>(IReadOnlyList<T> values,T value)
        {
            if(!m.Check(values.Count<=ProtectedDependencyBounds.Records))return false;
            for(var i=0;m.Check(i<values.Count);i++){m.Record();if(Equal(values[i],value))return true;}
            return false;
        }
        bool Preserves<T>(IReadOnlyList<T> previous,IReadOnlyList<T> next)
        {
            if(!m.Check(previous.Count<=ProtectedDependencyBounds.Records))return false;
            for(var i=0;m.Check(i<previous.Count);i++){m.Record();if(!Contains(next,previous[i]))return false;}
            return true;
        }
        try
        {
            if(!m.Check(integerBits>0)||!m.Check(integerBits<=65_536))return Result(false);
            if(!m.Check(receipts.Count<=ProtectedDependencyBounds.Records))return Result(false);
            m.Vector();var consumed=resource.Consumed==entry.Consumed;m.Vector();var released=resource.Released==entry.Released;
            if(!m.Check(consumed&released)||!m.Check(resource.Identity==entry.Order.Receipt.Identity)||!m.Check(resource.Epoch==entry.Order.Epoch))return Result(false);
            var history=new List<EntryLifecycleReceipt>();
            for(var i=0;m.Check(i<receipts.Count);i++)
            {
                m.Record();var receipt=receipts[i];if(!m.Check(receipt.Next.Order==entry.Order))continue;
                // Explicit deterministic insertion sort; every comparison is charged.
                var at=history.Count;
                while(m.Check(at>0)) {m.Record();if(m.Check(history[at-1].Next.Version<=receipt.Next.Version))break;at--;}
                history.Insert(at,receipt);
            }
            EntryLifecycleState? previous=null;
            for(var i=0;m.Check(i<history.Count);i++)
            {
                m.Record();var receipt=history[i];var next=receipt.Next;
                if(!m.Check(next.UnusedObservations.Count<=ProtectedDependencyBounds.Records)||!m.Check(next.ValidatedUnusedHistory.Count<=ProtectedDependencyBounds.Records)||
                    !m.Check(next.UnusedSupersessions.Count<=ProtectedDependencyBounds.Records))return Result(false);
                foreach(var records in new[]{next.UnusedObservations,next.ValidatedUnusedHistory})
                {
                    for(var a=0;m.Check(a<records.Count);a++)
                    {m.Record();m.Vector();var unused=WithinBits(records[a].ProvenUnused,integerBits);m.Vector();var retained=WithinBits(records[a].Retained,integerBits);
                        if(!m.Check(unused&retained))return new(ProtectedDependencyOutcome.Reject,"original-numeric-bound",m.Work);}
                }
                if(!m.Check(next.Version==(previous?.Version??0)+1)||!m.Check(receipt.Request.ExpectedVersion==(previous?.Version??0)))return Result(false);
                m.Identifier(32);if(receipt.Request.ExpectedHead!=(previous?.Head??Guid.Empty))return Result(false);
                m.Identifier(32);if(next.Head!=receipt.Request.OperationId)return Result(false);
                if(m.Check(previous is not null))
                {
                    if(!Preserves(previous!.UnusedObservations,next.UnusedObservations)||!Preserves(previous.ValidatedUnusedHistory,next.ValidatedUnusedHistory)||
                        !Preserves(previous.UnusedSupersessions,next.UnusedSupersessions)||!m.Check(!previous.PermanentHold||next.PermanentHold))return Result(false);
                }
                if(m.Check(next.Unused is not null)&&!Contains(next.ValidatedUnusedHistory,next.Unused!))return Result(false);
                if(!m.Check(next.ValidatedUnusedHistory.Count<=ProtectedDependencyBounds.Records)||!m.Check(next.UnusedSupersessions.Count<=ProtectedDependencyBounds.Records))return Result(false);
                for(var a=0;m.Check(a<next.ValidatedUnusedHistory.Count);a++)
                {
                    m.Record();var pin=next.ValidatedUnusedHistory[a];
                    for(var b=0;m.Check(b<a);b++)
                    {
                        m.Record();var other=next.ValidatedUnusedHistory[b];m.Identifier(32);
                        if(pin.CancellationEvidenceId==other.CancellationEvidenceId&&!EqualUnused(pin,other))return Result(false);
                    }
                }
                for(var s=0;m.Check(s<next.UnusedSupersessions.Count);s++)
                {
                    m.Record();var supersession=next.UnusedSupersessions[s];if(!Contains(next.UnusedObservations,supersession.Observation))return Result(false);
                    var found=false;
                    for(var a=0;m.Check(a<next.ValidatedUnusedHistory.Count);a++)
                    {m.Record();m.Identifier(32);if(next.ValidatedUnusedHistory[a].CancellationEvidenceId==supersession.ResolvingEvidenceId){found=true;break;}}
                    if(!m.Check(found))return Result(false);
                }
                m.Vector();if(next.Released!=ReservationAmounts.Zero)
                {if(!m.Check(next.Unused is not null))return Result(false);m.Vector();if(!next.Released.Fits(next.Unused!.ProvenUnused))return Result(false);}
                previous=next;
            }
            return Result(m.Check(ReferenceEquals(previous,entry)));
        }
        catch(DependencyWorkExceeded ex){return new(ProtectedDependencyOutcome.Reject,"dependency-work",ex.Work);}
    }
}
