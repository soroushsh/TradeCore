using System.Numerics;
using System.Text;

namespace TradeCore.Application.FinancialArithmetic.Reservations;

/// <summary>Exact bounded transport of existing PDR-S1 bytes. This supplies no ownership,
/// freshness or financial authority. It does not redefine the producer or evaluator.</summary>
public static class ProtectedDependencyPersistenceCodec
{
    private static readonly UTF8Encoding Utf8 = new(false, true);

    public static byte[] Encode(ProtectedDependencyFacts facts)
    {
        ArgumentNullException.ThrowIfNull(facts);
        if (facts.EvidenceBytes > ProtectedDependencyBounds.EvidenceBytes)
            throw new ArgumentException("PDR persistence bound exceeded.");
        return facts.CanonicalSpan.ToArray();
    }

    public static ProtectedDependencyFacts Decode(ReadOnlySpan<byte> bytes, EntryOrderFacts originalOrder)
    {
        ArgumentNullException.ThrowIfNull(originalOrder);
        if (bytes.Length is < 8 or > ProtectedDependencyBounds.EvidenceBytes)
            throw new ArgumentException("PDR persistence length rejected.");
        using var stream = new MemoryStream(bytes.ToArray(), writable: false);
        using var reader = new BinaryReader(stream, Utf8, leaveOpen: true);
        void Available(long count)
        {
            if (count < 0 || count > stream.Length - stream.Position) throw new ArgumentException("Truncated PDR.");
        }
        long Number() { Available(8); return reader.ReadInt64(); }
        int Count(int maximum)
        {
            var value = Number();
            if (value < 0 || value > maximum) throw new ArgumentException("PDR count rejected.");
            return (int)value;
        }
        Guid Id() { Available(16); return new Guid(reader.ReadBytes(16)); }
        string Text()
        {
            var size = Count(ProtectedDependencyBounds.IdentifierBytes); Available(size);
            return Utf8.GetString(reader.ReadBytes(size));
        }
        BigInteger Integer()
        {
            var size = Count(8193);
            if (size == 0) throw new ArgumentException("Empty PDR integer.");
            Available(size); var raw = reader.ReadBytes(size); var value = new BigInteger(raw);
            if (!value.ToByteArray().AsSpan().SequenceEqual(raw) ||
                value.GetBitLength() > 65536 || value.Sign < 0 && (-value).GetBitLength() > 65536)
                throw new ArgumentException("PDR integer rejected.");
            return value;
        }
        bool Boolean()
        {
            var value = Number();
            if (value is not (0 or 1)) throw new ArgumentException("PDR boolean rejected.");
            return value == 1;
        }
        DateTimeOffset Time()
        {
            var ticks = Number(); var offset = Number();
            if (offset != 0) throw new ArgumentException("PDR UTC required.");
            return new DateTimeOffset(ticks, TimeSpan.Zero);
        }
        ReservationAmounts Vector() => new(new(Integer()), new(Integer()), Integer(), Integer());

        if (Number() != 1) throw new ArgumentException("Unsupported PDR grammar.");
        // Consume the original fixed order/receipt/epoch prefix. Complete byte re-encoding
        // below compares every prefix field against the separately supplied original order.
        for (var i = 0; i < 17; i++) _ = Id();
        for (var i = 0; i < 3; i++) _ = Number();
        _ = Text(); _ = Boolean();
        _ = Number(); _ = Number(); _ = Number(); _ = Number();
        _ = Boolean(); _ = Number(); _ = Boolean(); _ = Number();
        _ = Integer(); var version = Number(); var head = Id(); var complete = Boolean();
        var boundary = Time(); var bits = Number();
        if (bits is < 1 or > 65536) throw new ArgumentException("PDR integer bound rejected.");
        var nodes = new ProtectedDependencyNode[Count(ProtectedDependencyBounds.Items)];
        for (var i = 0; i < nodes.Length; i++)
        {
            var name = Text(); var order = Id(); var generation = Id(); var fill = Id(); var bucket = Text();
            var state = Number(); var purpose = Number();
            if (!Enum.IsDefined(typeof(ProtectedDependencyState), checked((int)state)) ||
                !Enum.IsDefined(typeof(ProtectedDependencyPurpose), checked((int)purpose)))
                throw new ArgumentException("PDR enum rejected.");
            var retained = Vector(); var revision = Number(); var observedTicks = Number(); var observedOffset = Number();
            if (observedOffset != 0) throw new ArgumentException("PDR UTC required.");
            nodes[i] = new(name, order, generation, fill, bucket, (ProtectedDependencyState)state,
                retained, revision, new DateTimeOffset(observedTicks, TimeSpan.Zero), (ProtectedDependencyPurpose)purpose);
        }
        var edges = new ProtectedDependencyEdge[Count(ProtectedDependencyBounds.Edges)];
        for (var i = 0; i < edges.Length; i++) edges[i] = new(Text(), Text());
        var history = new ProtectedDependencyHistory[Count(ProtectedDependencyBounds.Records)];
        for (var i = 0; i < history.Length; i++) history[i] = new(Text(), Text(), Number());
        var contextSize = Count(ProtectedDependencyBounds.EvidenceBytes); Available(contextSize);
        var context = reader.ReadBytes(contextSize);
        if (stream.Position != stream.Length) throw new ArgumentException("Trailing PDR bytes.");
        var result = ProtectedDependencyFacts.Create(originalOrder, version, head, complete, boundary,
            (int)bits, nodes, edges, history, context);
        if (!result.CanonicalSpan.SequenceEqual(bytes)) throw new ArgumentException("PDR original-order or canonical mismatch.");
        return result;
    }
}
