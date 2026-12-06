using System.Buffers.Binary;
using System.Collections.Immutable;
using System.Diagnostics.CodeAnalysis;
using System.Numerics;
using System.Security.Cryptography;
using System.Text;
using TradeCore.Application.FinancialArithmetic.Reservations;
using TradeCore.Application.FinancialArithmetic.Settlement;

namespace TradeCore.Application.FinancialArithmetic.Envelopes;

/// <summary>TCWE v1, explicitly bounded and independent of accepted inner encodings.
/// See docs/CANONICAL_WRITER_ENVELOPE_CONTRACT.md for exact bytes and evidence limits.</summary>
public static class WriterEnvelopeCodec
{
    public const int FormatVersion = 1;
    public const int MaximumBytes = 1_048_576, MaximumTextBytes = 256, MaximumIntegerBytes = 512,
        MaximumItems = 32, MaximumPayloadBytes = 262_144;
    public const long OperationWork = 10_000_000_000_000;
    private const byte Uuid = 1, Text = 2, Integer = 3, Ratio = 4, Time = 5, Bytes = 6, Count = 7, U32 = 8, I64 = 9;
    private static readonly UTF8Encoding Utf8 = new(false, true);
    private static ReadOnlySpan<byte> Header => "TCWE\0\x01"u8;
    private static ReadOnlySpan<byte> DigestDomain => "TradeCore.WriterEnvelope.SHA256.v1\0"u8;

    public static EncodedWriterEnvelope Encode(WriterEnvelope envelope, WriterCodecBudget budget)
    {
        ArgumentNullException.ThrowIfNull(budget);
        budget.Reserve();
        Validate(envelope);
        var counter = new Sink(null);
        Write(counter, envelope);
        var buffer = new byte[counter.Length];
        Write(new Sink(buffer), envelope);
        using var hash = IncrementalHash.CreateHash(HashAlgorithmName.SHA256);
        hash.AppendData(DigestDomain);
        hash.AppendData(buffer);
        return new(ImmutableArray.CreateRange(buffer), Convert.ToHexString(hash.GetHashAndReset()));
    }

    /// <summary>Expected scope must come from authenticated backend state. This comparison
    /// checks supplied-fact consistency only; no principal or historical registry is authenticated here.</summary>
    public static WriterEnvelope Decode(ReadOnlySpan<byte> bytes, WriterOwnedScope expectedScope, WriterCodecBudget budget)
    {
        ArgumentNullException.ThrowIfNull(budget);
        budget.Reserve();
        Require(expectedScope is not null, "expected-owner");
        Require(bytes.Length <= MaximumBytes, "envelope-bytes");
        // All parsing observes one detached bounded byte image, including when the caller's
        // original storage is mutable. Capturing bytes still supplies no trust or authority.
        var image = bytes.ToArray();
        var r = new Reader(image);
        Require(r.Take(Header.Length).SequenceEqual(Header), "format-version");
        var scope = new WriterOwnedScope(r.Guid(), r.Guid(), r.Guid());
        Require(scope == expectedScope, "owned-scope");
        var ns = r.String(); var key = r.String(); var action = (WriterEnvelopeAction)r.UInt();
        var origin = new WriterOrigin(r.Guid(), r.OptionalGuid(), r.OptionalGuid(), r.Guid(), r.OptionalString());
        var target = new WriterTarget(r.Guid(), r.OptionalGuid(), r.OptionalGuid(), r.UInt(), r.OptionalGuid(), r.Guid());
        var profile = new WriterOriginalProfile(r.String(), r.UInt(), r.Blob(32, 32));
        var versions = ImmutableArray.CreateBuilder<WriterExpectedVersion>();
        var count = r.Items();
        for (var i = 0; i < count; i++)
        {
            var item = r.Item();
            versions.Add(new((WriterVersionKind)item.UInt(), item.Number()));
            item.End();
        }
        var facts = ImmutableArray.CreateBuilder<WriterPinnedFact>();
        count = r.Items();
        for (var i = 0; i < count; i++)
        {
            var item = r.Item();
            facts.Add(new((WriterFactKind)item.UInt(), item.String(), item.Fraction()));
            item.End();
        }
        var observed = r.Timestamp(); var deadline = r.OptionalTimestamp();
        var grammar = r.String(); var workGrammar = r.OptionalString();
        var work = new WriterWorkFloors(r.Work(), r.Work(), r.Work());
        var payload = r.Blob(1, MaximumPayloadBytes);
        var hash = r.Blob(32, 32);
        r.End();
        Require(SHA256.HashData(payload.AsSpan()).AsSpan().SequenceEqual(hash.AsSpan()), "inner-hash");
        var result = new WriterEnvelope(scope, ns, key, action, origin, target, profile, versions.ToImmutable(),
            facts.ToImmutable(), observed, deadline, grammar, workGrammar, work, payload);
        Validate(result);
        return result;
    }

    /// <summary>Bounded full-byte identity, with no digest shortcut. Callers must validate the
    /// format separately; equality alone does not establish a valid or committed operation.</summary>
    public static bool SameBytes(ReadOnlySpan<byte> original, ReadOnlySpan<byte> candidate, WriterCodecBudget budget)
    {
        ArgumentNullException.ThrowIfNull(budget);
        budget.Reserve();
        Require(original.Length <= MaximumBytes && candidate.Length <= MaximumBytes, "envelope-bytes");
        return original.SequenceEqual(candidate);
    }

    private static void Require([DoesNotReturnIf(false)] bool condition, string code)
    {
        if (!condition) throw new WriterEnvelopeException(code);
    }

    private static void Validate(WriterEnvelope e)
    {
        Require(e?.Scope is not null && e.Origin is not null && e.Target is not null && e.Profile is not null &&
            e.Work?.Capture is not null && e.Work.PrivatePlan is not null && e.Work.Cumulative is not null, "missing-fields");
        var v = e!;
        Require(v.Target.Mode == 1 && v.Target.LegId is null, "one-way-only");
        Require(v.Profile.Version > 0 && !v.Profile.Hash.IsDefault && v.Profile.Hash.Length == 32, "original-profile");
        Require(!v.InnerPayload.IsDefault && v.InnerPayload.Length is > 0 and <= MaximumPayloadBytes, "payload-bytes");
        Require(!v.ExpectedVersions.IsDefault && v.ExpectedVersions.Length <= MaximumItems &&
            !v.PinnedFacts.IsDefault && v.PinnedFacts.Length <= MaximumItems, "item-count");
        var previous = 0;
        foreach (var item in v.ExpectedVersions)
        {
            Require(item is not null && (int)item.Kind > previous && (int)item.Kind <= 5 && item.Version.Sign >= 0, "version-order-or-value");
            previous = (int)item!.Kind;
        }
        previous = 0;
        foreach (var item in v.PinnedFacts)
        {
            Require(item is not null && (int)item.Kind > previous && (int)item.Kind <= 5, "fact-order");
            previous = (int)item!.Kind;
        }
        if (v.Action == WriterEnvelopeAction.ReduceFill)
        {
            Require(v.InnerGrammar == SettlementReplayIntegrity.RequestGrammar && v.WorkGrammar is null &&
                v.Origin.FillId is not null && v.Target.PositionId is not null, "reduce-variant");
            Require(v.Work == new WriterWorkFloors(new(), new(), new()), "reduce-work");
        }
        else
        {
            Require(v.Action == WriterEnvelopeAction.RetainProtection && v.InnerGrammar == "PDR-S1" &&
                v.WorkGrammar == "PDR-W1" && v.Target.StageId is not null && v.Origin.FillId is null, "retention-variant");
            Require(v.Work.Capture.IsWithinLimit && v.Work.PrivatePlan.IsWithinLimit && v.Work.Cumulative.IsWithinLimit, "original-work-limit");
            var c = Components(v.Work.Capture); var p = Components(v.Work.PrivatePlan); var total = Components(v.Work.Cumulative);
            for (var i = 0; i < total.Length; i++)
                Require(total[i] >= c[i] && total[i] >= p[i], "original-work-floor");
        }
        Require(v.ObservedUtc.Offset == TimeSpan.Zero && (v.DeadlineUtc is null || v.DeadlineUtc.Value.Offset == TimeSpan.Zero), "utc-time");
    }

    private static long[] Components(ProtectedDependencyWork w) =>
        [w.Nodes, w.Edges, w.Records, w.Identifiers, w.IdentifierBytes, w.Bytes, w.Vectors, w.StagePasses, w.CommitPasses, w.Checks];

    private static void Write(Sink w, WriterEnvelope e)
    {
        w.Raw(Header);
        w.Guid(e.Scope.UserId); w.Guid(e.Scope.AccountId); w.Guid(e.Scope.VenueAccountId);
        w.String(e.Namespace); w.String(e.IdempotencyKey); w.UInt((uint)e.Action);
        w.Guid(e.Origin.SourceId); w.Guid(e.Origin.SignalId); w.Guid(e.Origin.FillId); w.Guid(e.Origin.OrderGeneration);
        w.String(e.Origin.SourceRevision, optional: true);
        w.Guid(e.Target.ParentId); w.Guid(e.Target.StageId); w.Guid(e.Target.PositionId); w.UInt(e.Target.Mode);
        w.Guid(e.Target.LegId); w.Guid(e.Target.EpochId);
        w.String(e.Profile.Id); w.UInt(e.Profile.Version); w.Blob(e.Profile.Hash.AsSpan());
        w.Tag(Count); w.Length32(e.ExpectedVersions.Length);
        foreach (var item in e.ExpectedVersions)
        {
            var size = new Sink(null); VersionItem(size, item);
            w.Length32(size.Length); VersionItem(w, item);
        }
        w.Tag(Count); w.Length32(e.PinnedFacts.Length);
        foreach (var item in e.PinnedFacts)
        {
            var size = new Sink(null); FactItem(size, item);
            w.Length32(size.Length); FactItem(w, item);
        }
        w.Timestamp(e.ObservedUtc); w.Timestamp(e.DeadlineUtc);
        w.String(e.InnerGrammar); w.String(e.WorkGrammar, optional: true);
        foreach (var work in new[] { e.Work.Capture, e.Work.PrivatePlan, e.Work.Cumulative })
            foreach (var component in Components(work)) w.Long(component);
        w.Blob(e.InnerPayload.AsSpan()); w.Blob(SHA256.HashData(e.InnerPayload.AsSpan()));
    }

    private static void VersionItem(Sink w, WriterExpectedVersion item) { w.UInt((uint)item.Kind); w.Number(item.Version); }
    private static void FactItem(Sink w, WriterPinnedFact item)
    {
        w.UInt((uint)item.Kind); w.String(item.Revision); w.Tag(Ratio);
        w.Number(item.Value.Numerator); w.Number(item.Value.Denominator);
    }

    private sealed class Sink(byte[]? output)
    {
        public int Length { get; private set; }
        public void Raw(ReadOnlySpan<byte> bytes)
        {
            Require(bytes.Length <= MaximumBytes - Length, "envelope-bytes");
            if (output is not null) bytes.CopyTo(output.AsSpan(Length));
            Length += bytes.Length;
        }
        public void Tag(byte type, bool present = true) => Raw([type, present ? (byte)1 : (byte)0]);
        public void Length32(int length)
        {
            Span<byte> bytes = stackalloc byte[4]; BinaryPrimitives.WriteUInt32BigEndian(bytes, checked((uint)length)); Raw(bytes);
        }
        public void UInt(uint value)
        {
            Tag(U32); Span<byte> bytes = stackalloc byte[4]; BinaryPrimitives.WriteUInt32BigEndian(bytes, value); Raw(bytes);
        }
        public void Long(long value)
        {
            Tag(I64); Span<byte> bytes = stackalloc byte[8]; BinaryPrimitives.WriteInt64BigEndian(bytes, value); Raw(bytes);
        }
        public void Guid(Guid value)
        {
            Require(value != System.Guid.Empty, "empty-uuid");
            Tag(Uuid); Span<byte> bytes = stackalloc byte[16]; value.TryWriteBytes(bytes, bigEndian: true, out _); Raw(bytes);
        }
        public void Guid(Guid? value) { if (value is null) Tag(Uuid, false); else Guid(value.Value); }
        public void String(string? value, bool optional = false)
        {
            if (value is null) { Require(optional, "required-text"); Tag(Text, false); return; }
            Require(value.Length <= MaximumTextBytes && (optional || value.Length > 0), "text-bytes");
            int size;
            try { size = Utf8.GetByteCount(value); }
            catch (EncoderFallbackException) { throw new WriterEnvelopeException("unicode"); }
            Require(size <= MaximumTextBytes, "text-bytes");
            Tag(Text); Length32(size);
            Require(size <= MaximumBytes - Length, "envelope-bytes");
            if (output is not null) Utf8.GetBytes(value, output.AsSpan(Length, size));
            Length += size;
        }
        public void Blob(ReadOnlySpan<byte> bytes) { Tag(Bytes); Length32(bytes.Length); Raw(bytes); }
        public void Number(BigInteger value)
        {
            Require(value.GetByteCount() <= MaximumIntegerBytes, "integer-bytes");
            Tag(Integer); var bytes = value.ToByteArray(isUnsigned: false, isBigEndian: true); Length32(bytes.Length); Raw(bytes);
        }
        public void Timestamp(DateTimeOffset? value)
        {
            Tag(Time, value is not null);
            if (value is null) return;
            Span<byte> bytes = stackalloc byte[8];
            BinaryPrimitives.WriteInt64BigEndian(bytes, value.Value.Ticks - DateTimeOffset.UnixEpoch.Ticks); Raw(bytes);
        }
    }

    private ref struct Reader(ReadOnlySpan<byte> input)
    {
        private ReadOnlySpan<byte> remaining = input;
        public ReadOnlySpan<byte> Take(int length)
        {
            Require(length >= 0 && length <= remaining.Length, "truncated");
            var result = remaining[..length]; remaining = remaining[length..]; return result;
        }
        public void End() => Require(remaining.IsEmpty, "trailing-bytes");
        private bool Presence(byte type, bool optional = false)
        {
            var tag = Take(2);
            Require(tag[0] == type && (tag[1] == 1 || (optional && tag[1] == 0)), "type-or-presence");
            return tag[1] == 1;
        }
        private int Length32(int minimum, int maximum)
        {
            var value = BinaryPrimitives.ReadUInt32BigEndian(Take(4));
            Require(value >= minimum && value <= maximum, "length-or-count");
            return (int)value;
        }
        public Guid Guid()
        {
            Presence(Uuid); var id = new Guid(Take(16), bigEndian: true);
            Require(id != System.Guid.Empty, "empty-uuid"); return id;
        }
        public Guid? OptionalGuid()
        {
            if (!Presence(Uuid, true)) return null;
            var id = new Guid(Take(16), bigEndian: true); Require(id != System.Guid.Empty, "empty-uuid"); return id;
        }
        public string String() { Presence(Text); return StringBody(false); }
        public string? OptionalString() => Presence(Text, true) ? StringBody(true) : null;
        private string StringBody(bool empty)
        {
            var bytes = Take(Length32(empty ? 0 : 1, MaximumTextBytes));
            try { return Utf8.GetString(bytes); }
            catch (DecoderFallbackException) { throw new WriterEnvelopeException("unicode"); }
        }
        public uint UInt() { Presence(U32); return BinaryPrimitives.ReadUInt32BigEndian(Take(4)); }
        private long Long() { Presence(I64); return BinaryPrimitives.ReadInt64BigEndian(Take(8)); }
        public BigInteger Number()
        {
            Presence(Integer); var bytes = Take(Length32(1, MaximumIntegerBytes));
            Require(bytes.Length == 1 || !((bytes[0] == 0 && bytes[1] < 128) || (bytes[0] == 255 && bytes[1] >= 128)), "nonminimal-integer");
            return new BigInteger(bytes, isUnsigned: false, isBigEndian: true);
        }
        public Rational Fraction()
        {
            Presence(Ratio); var n = Number(); var d = Number();
            Require(d.Sign > 0 && BigInteger.GreatestCommonDivisor(BigInteger.Abs(n), d) == BigInteger.One, "noncanonical-ratio");
            // Existing normalization is bounded by the encoded scalar ceilings; never round.
            return new Rational(n, d);
        }
        public ImmutableArray<byte> Blob(int minimum, int maximum)
        {
            Presence(Bytes); return ImmutableArray.Create(Take(Length32(minimum, maximum)).ToArray());
        }
        public int Items() { Presence(Count); return Length32(0, MaximumItems); }
        public Reader Item() => new(Take(Length32(1, MaximumBytes)));
        public DateTimeOffset Timestamp() { Presence(Time); return TimeBody(); }
        public DateTimeOffset? OptionalTimestamp() => Presence(Time, true) ? TimeBody() : null;
        private DateTimeOffset TimeBody()
        {
            var ticks = BinaryPrimitives.ReadInt64BigEndian(Take(8));
            Require(ticks is >= -621355968000000000 and <= 2534023007999999999, "time-range");
            return new DateTimeOffset(ticks + DateTimeOffset.UnixEpoch.Ticks, TimeSpan.Zero);
        }
        public ProtectedDependencyWork Work() => new(Long(), Long(), Long(), Long(), Long(), Long(), Long(), Long(), Long(), Long());
    }
}
