using System.Buffers.Binary;
using System.Collections.Immutable;
using System.Globalization;
using System.Numerics;
using System.Reflection;
using System.Text.Json;
using TradeCore.Application.FinancialArithmetic;
using TradeCore.Application.FinancialArithmetic.Envelopes;
using TradeCore.Application.FinancialArithmetic.Reservations;

namespace TradeCore.UnitTests;

public sealed class WriterEnvelopeCodecTests
{
    private static WriterCodecBudget Budget(int operations = 1) => new(WriterEnvelopeCodec.OperationWork * operations);
    private static JsonElement Vector(int index) => JsonDocument.Parse(File.ReadAllText(
        Path.Combine(AppContext.BaseDirectory, "Fixtures", "writer-envelope-v1.json"))).RootElement[index].Clone();
    private static byte[] Wire(int index = 0) => Convert.FromHexString(Vector(index).GetProperty("Hex").GetString()!);
    private static int Offset(string name, int index = 0) => Vector(index).GetProperty("Offsets").GetProperty(name).GetInt32();
    private static WriterEnvelope Input(int index = 0)
    {
        var v = Vector(index).GetProperty("Input");
        string S(string key) => v.GetProperty(key).GetString()!;
        Guid G(string key) => Guid.Parse(S(key));
        Guid? Optional(string key) => v.GetProperty(key).ValueKind == JsonValueKind.Null ? null : G(key);
        DateTimeOffset T(string key) => new(long.Parse(S(key), CultureInfo.InvariantCulture) + DateTimeOffset.UnixEpoch.Ticks, TimeSpan.Zero);
        ProtectedDependencyWork W(string key)
        {
            var a = v.GetProperty(key).EnumerateArray().Select(x => x.GetInt64()).ToArray();
            return new(a[0], a[1], a[2], a[3], a[4], a[5], a[6], a[7], a[8], a[9]);
        }
        var scope = v.GetProperty("Scope").EnumerateArray().Select(x => Guid.Parse(x.GetString()!)).ToArray();
        return new(new(scope[0], scope[1], scope[2]), S("Namespace"), S("Key"), (WriterEnvelopeAction)v.GetProperty("Action").GetInt32(),
            new(G("Source"), Optional("Signal"), Optional("Fill"), G("OrderGeneration"), v.GetProperty("SourceRevision").GetString()),
            new(G("Parent"), Optional("Stage"), Optional("Position"), 1, null, G("Epoch")),
            new(S("ProfileId"), v.GetProperty("ProfileVersion").GetUInt32(), ImmutableArray.CreateRange(Convert.FromHexString(S("ProfileHash")))),
            v.GetProperty("Versions").EnumerateArray().Select(x => new WriterExpectedVersion((WriterVersionKind)x.GetProperty("Kind").GetInt32(),
                BigInteger.Parse(x.GetProperty("Value").GetString()!, CultureInfo.InvariantCulture))).ToImmutableArray(),
            v.GetProperty("Facts").EnumerateArray().Select(x => new WriterPinnedFact((WriterFactKind)x.GetProperty("Kind").GetInt32(),
                x.GetProperty("Revision").GetString()!, new(BigInteger.Parse(x.GetProperty("Numerator").GetString()!, CultureInfo.InvariantCulture),
                    BigInteger.Parse(x.GetProperty("Denominator").GetString()!, CultureInfo.InvariantCulture)))).ToImmutableArray(),
            T("Observed"), v.GetProperty("Deadline").ValueKind == JsonValueKind.Null ? null : T("Deadline"),
            S("InnerGrammar"), v.GetProperty("WorkGrammar").GetString(), new(W("Capture"), W("PrivatePlan"), W("Cumulative")),
            ImmutableArray.CreateRange(Convert.FromHexString(S("Payload"))));
    }
    private static WriterEnvelope Decode(byte[] bytes, int index = 0) => WriterEnvelopeCodec.Decode(bytes, Input(index).Scope, Budget());
    private static void Reject(byte[] bytes, int index = 0)
    {
        var original = bytes.ToArray();
        Assert.Throws<WriterEnvelopeException>(() => Decode(bytes, index));
        Assert.Equal(original, bytes);
    }
    private static void Reject(WriterEnvelope input)
    {
        var payload = input?.InnerPayload;
        Assert.Throws<WriterEnvelopeException>(() => WriterEnvelopeCodec.Encode(input!, Budget()));
        Assert.True(payload.Equals(input?.InnerPayload));
    }

    [Theory]
    [InlineData(0)]
    [InlineData(1)]
    [InlineData(2)]
    [InlineData(3)]
    public void IndependentGoldenBytesDigestsAndRoundtripMatch(int index)
    {
        var input = Input(index); var golden = Wire(index);
        var encoded = WriterEnvelopeCodec.Encode(input, Budget());
        Assert.Equal(golden, encoded.Bytes.ToArray());
        Assert.Equal(Vector(index).GetProperty("Digest").GetString(), encoded.Digest);
        var decoded = Decode(golden, index);
        Assert.Equal(input.Scope, decoded.Scope);
        Assert.Equal(input.Origin, decoded.Origin);
        Assert.Equal(input.Target, decoded.Target);
        Assert.Equal(input.Profile.Id, decoded.Profile.Id);
        Assert.Equal(input.Profile.Version, decoded.Profile.Version);
        Assert.Equal(input.Profile.Hash.ToArray(), decoded.Profile.Hash.ToArray());
        Assert.Equal(input.ExpectedVersions.ToArray(), decoded.ExpectedVersions.ToArray());
        Assert.Equal(input.PinnedFacts.ToArray(), decoded.PinnedFacts.ToArray());
        Assert.Equal(input.Work, decoded.Work);
        Assert.Equal(input.InnerPayload.ToArray(), decoded.InnerPayload.ToArray());
        Assert.Equal(golden, WriterEnvelopeCodec.Encode(decoded, Budget()).Bytes.ToArray());
    }

    [Fact]
    public void UuidNetworkOrderNullEmptyAndUnicodeAreDistinct()
    {
        var wire = Wire();
        Assert.Equal(Convert.FromHexString("00112233445566778899AABBCCDDEEFF"), wire.AsSpan(Offset("Source") + 2, 16).ToArray());
        var input = Input(); var a = WriterEnvelopeCodec.Encode(input, Budget());
        var empty = WriterEnvelopeCodec.Encode(input with { Origin = input.Origin with { SourceRevision = "" } }, Budget());
        Assert.False(WriterEnvelopeCodec.SameBytes(a.Bytes.AsSpan(), empty.Bytes.AsSpan(), Budget()));
        var composed = WriterEnvelopeCodec.Encode(input with { Namespace = "é" }, Budget());
        var decomposed = WriterEnvelopeCodec.Encode(input with { Namespace = "e\u0301" }, Budget());
        Assert.False(WriterEnvelopeCodec.SameBytes(composed.Bytes.AsSpan(), decomposed.Bytes.AsSpan(), Budget()));
        Assert.Equal("é中😀\0", Decode(Wire(1), 1).Namespace);
    }

    [Theory]
    [InlineData("Scope.0")]
    [InlineData("Scope.1")]
    [InlineData("Scope.2")]
    public void ForeignOwnershipRejectsBeforePublication(string key)
    {
        var wire = Wire(); wire[Offset(key) + 2] ^= 128; Reject(wire);
        Assert.Throws<WriterEnvelopeException>(() => WriterEnvelopeCodec.Decode(Wire(), null!, Budget()));
    }

    [Theory]
    [InlineData("Scope.0")]
    [InlineData("Source")]
    [InlineData("Fill")]
    [InlineData("OrderGeneration")]
    [InlineData("Parent")]
    [InlineData("Position")]
    [InlineData("Epoch")]
    public void EmptyPresentUuidIsNeverNull(string field)
    {
        var wire = Wire(); wire.AsSpan(Offset(field) + 2, 16).Clear(); Reject(wire);
    }

    [Theory]
    [InlineData(0)]
    [InlineData(4)]
    [InlineData(5)]
    public void UnsupportedHeaderOrVersionRejects(int index)
    {
        var wire = Wire(); wire[index] ^= 1; Reject(wire);
    }

    [Fact]
    public void EveryTruncatedPrefixAndTrailingByteRejectsAtomically()
    {
        var bytes = Wire();
        for (var n = 0; n < bytes.Length; n++) Reject(bytes[..n]);
        Reject([.. bytes, 0]);
        Assert.Equal(bytes, WriterEnvelopeCodec.Encode(Decode(bytes), Budget()).Bytes.ToArray());
    }

    [Theory]
    [InlineData("Namespace", 0, 3)]
    [InlineData("Namespace", 1, 0)]
    [InlineData("SourceRevision", 1, 2)]
    [InlineData("Leg", 1, 2)]
    [InlineData("Payload", 0, 2)]
    [InlineData("Observed", 1, 0)]
    public void WrongTypesOrPresenceReject(string field, int relative, byte changed)
    {
        var wire = Wire(); wire[Offset(field) + relative] = changed; Reject(wire);
    }

    [Theory]
    [InlineData("Namespace", 0u)]
    [InlineData("Namespace", 257u)]
    [InlineData("Namespace", uint.MaxValue)]
    [InlineData("Versions", 33u)]
    [InlineData("Versions", uint.MaxValue)]
    [InlineData("Facts", 33u)]
    [InlineData("ProfileHash", 31u)]
    [InlineData("Payload", 0u)]
    [InlineData("Payload", 262145u)]
    [InlineData("PayloadHash", 33u)]
    public void UntrustedLengthsAndCountsRejectBeforeAllocation(string field, uint value)
    {
        var bytes = Wire(); BinaryPrimitives.WriteUInt32BigEndian(bytes.AsSpan(Offset(field) + 2, 4), value); Reject(bytes);
    }

    [Theory]
    [InlineData(0u)]
    [InlineData(1u)]
    [InlineData(128u)]
    [InlineData(uint.MaxValue)]
    public void CollectionItemLengthsAreExact(uint length)
    {
        var bytes = Wire(); BinaryPrimitives.WriteUInt32BigEndian(bytes.AsSpan(Offset("Versions.0.length"), 4), length); Reject(bytes);
    }

    [Theory]
    [InlineData(0)]
    [InlineData(1)]
    [InlineData(2)]
    public void MalformedUtf16RejectsWithoutReplacement(int variant)
    {
        // Attribute metadata replaces lone surrogates. Construct the actual invalid input at runtime.
        var bad = variant switch { 0 => new string((char)0xD800, 1), 1 => new string((char)0xDFFF, 1), _ => "a" + (char)0xD800 + "b" };
        Reject(Input() with { Namespace = bad });
    }

    [Theory]
    [InlineData(0xFF)]
    [InlineData(0xC0)]
    [InlineData(0x80)]
    public void MalformedUtf8RejectsWithoutReplacement(byte bad)
    {
        var bytes = Wire(); bytes[Offset("Namespace") + 6] = bad; Reject(bytes);
    }

    [Fact]
    public void ByteAndNotCharacterLimitsApplyToUnicode()
    {
        var input = Input() with { Namespace = new string('é', 128) };
        Assert.Equal(input.Namespace, WriterEnvelopeCodec.Decode(WriterEnvelopeCodec.Encode(input, Budget()).Bytes.AsSpan(), input.Scope, Budget()).Namespace);
        Reject(input with { Namespace = new string('é', 129) });
        Reject(input with { Namespace = new string('a', 257) });
        Reject(input with { Namespace = "" });
    }

    [Theory]
    [InlineData(-129)]
    [InlineData(-128)]
    [InlineData(-1)]
    [InlineData(0)]
    [InlineData(127)]
    [InlineData(128)]
    [InlineData(256)]
    public void SignedIntegerAndExactJsonValueConventionsAgree(int n)
    {
        var input = Input() with { PinnedFacts = [new(WriterFactKind.Instrument, "r", new(n, 3))] };
        var result = WriterEnvelopeCodec.Decode(WriterEnvelopeCodec.Encode(input, Budget()).Bytes.AsSpan(), input.Scope, Budget());
        var options = ExactJson.CreateOptions(new(32, 0));
        var json = JsonSerializer.Serialize(input.PinnedFacts[0].Value, options);
        Assert.Equal(JsonSerializer.Deserialize<Rational>(json, options), result.PinnedFacts[0].Value);
        Assert.Equal(CanonicalInteger.Parse(n.ToString(CultureInfo.InvariantCulture), new(32, 0)), new BigInteger(n));
    }

    [Fact]
    public void MaximumMinimalSignedIntegersAcceptedOneMoreByteRejects()
    {
        var max = (BigInteger.One << 4095) - 1;
        var input = Input() with
        {
            ExpectedVersions = [new(WriterVersionKind.Account, max)],
            PinnedFacts = [new(WriterFactKind.Instrument, "r", new(-(BigInteger.One << 4095)))]
        };
        var bytes = WriterEnvelopeCodec.Encode(input, Budget()).Bytes;
        Assert.Equal(max, WriterEnvelopeCodec.Decode(bytes.AsSpan(), input.Scope, Budget()).ExpectedVersions[0].Version);
        Reject(input with { ExpectedVersions = [new(WriterVersionKind.Account, BigInteger.One << 4095)] });
        Reject(input with { PinnedFacts = [new(WriterFactKind.Instrument, "r", new(-(BigInteger.One << 4095) - 1))] });
    }

    [Fact]
    public void NonminimalZeroAndSignExtensionAndIntegerOverflowReject()
    {
        // The second version is +128, encoded 00 80; turn it into redundant 00 01.
        var bytes = Wire(); var start = Offset("Versions.1.body");
        bytes[start + 13] = 1; Reject(bytes);
        bytes = Wire(); BinaryPrimitives.WriteUInt32BigEndian(bytes.AsSpan(start + 8, 4), 0); Reject(bytes);
        bytes = Wire(); BinaryPrimitives.WriteUInt32BigEndian(bytes.AsSpan(start + 8, 4), uint.MaxValue); Reject(bytes);
        // One-byte -1 version violates the nonnegative version domain.
        bytes = Wire(); bytes[Offset("Versions.0.body") + 12] = 255; Reject(bytes);
    }

    [Theory]
    [InlineData(0, 0)]
    [InlineData(0, 3)]
    [InlineData(2, 4)]
    [InlineData(255, 255)]
    public void NoncanonicalRatiosReject(byte numerator, byte denominator)
    {
        var bytes = Wire();
        var start = Offset("Facts.0.body");
        // U32 kind (6), revision text (8), ratio tag (2), integers (7 each).
        bytes[start + 22] = numerator; bytes[start + 29] = denominator;
        Reject(bytes);
    }

    [Fact]
    public void CollectionOrderingDuplicatesUnknownKeysAndMissingCollectionsReject()
    {
        var input = Input();
        Reject(input with { ExpectedVersions = input.ExpectedVersions.Reverse().ToImmutableArray() });
        Reject(input with { ExpectedVersions = [input.ExpectedVersions[0], input.ExpectedVersions[0]] });
        Reject(input with { ExpectedVersions = [new((WriterVersionKind)6, 0)] });
        Reject(input with { ExpectedVersions = [new(WriterVersionKind.Account, -1)] });
        Reject(input with { ExpectedVersions = default });
        Reject(input with { PinnedFacts = default });
        Reject(input with { PinnedFacts = [input.PinnedFacts[0], input.PinnedFacts[0]] });
        Reject(input with { PinnedFacts = [new((WriterFactKind)0, "r", new(0))] });
        Reject(input with { PinnedFacts = Enumerable.Repeat(input.PinnedFacts[0], 33).ToImmutableArray() });
        var empty = input with { ExpectedVersions = [], PinnedFacts = [] };
        Assert.Empty(WriterEnvelopeCodec.Decode(WriterEnvelopeCodec.Encode(empty, Budget()).Bytes.AsSpan(), empty.Scope, Budget()).PinnedFacts);
        var bytes = Wire(); bytes[Offset("Versions.1.body") + 5] = 1; Reject(bytes);
        bytes = Wire(); bytes[Offset("Facts.0.body") + 5] = 6; Reject(bytes);
    }

    [Theory]
    [InlineData(long.MinValue)]
    [InlineData(-621355968000000001)]
    [InlineData(2534023008000000000)]
    [InlineData(long.MaxValue)]
    public void TimeRangeRejectsBeforeOverflow(long ticks)
    {
        var bytes = Wire(); BinaryPrimitives.WriteInt64BigEndian(bytes.AsSpan(Offset("Observed") + 2, 8), ticks); Reject(bytes);
    }

    [Fact]
    public void NonUtcOffsetRejectsAndEndpointsRetainExactTicks()
    {
        var input = Input(); Reject(input with { ObservedUtc = DateTimeOffset.UnixEpoch.ToOffset(TimeSpan.FromHours(4)) });
        Reject(input with { DeadlineUtc = DateTimeOffset.UnixEpoch.ToOffset(TimeSpan.FromMinutes(-30)) });
        var result = Decode(Wire(1), 1);
        Assert.Equal(DateTimeOffset.MinValue, result.ObservedUtc);
        Assert.Equal(DateTimeOffset.MaxValue, result.DeadlineUtc);
    }

    [Fact]
    public void VariantsProfileAndOriginalGrammarCannotBeSubstituted()
    {
        var input = Input();
        Reject(input with { Action = (WriterEnvelopeAction)3 });
        Reject(input with { InnerGrammar = "exact-reduce-fill-v2" });
        Reject(input with { WorkGrammar = "PDR-W1" });
        Reject(input with { Origin = input.Origin with { FillId = null } });
        Reject(input with { Target = input.Target with { PositionId = null } });
        Reject(input with { Target = input.Target with { Mode = 2 } });
        Reject(input with { Target = input.Target with { LegId = Guid.NewGuid() } });
        Reject(input with { Profile = input.Profile with { Version = 0 } });
        Reject(input with { Profile = input.Profile with { Hash = ImmutableArray.CreateRange(new byte[31]) } });
        var retention = Input(2);
        Reject(retention with { InnerGrammar = input.InnerGrammar });
        Reject(retention with { WorkGrammar = null });
        Reject(retention with { Target = retention.Target with { StageId = null } });
        Reject(retention with { Origin = retention.Origin with { FillId = input.Origin.FillId } });
        var changed = input with { Profile = input.Profile with { Version = input.Profile.Version + 1 } };
        Assert.False(WriterEnvelopeCodec.SameBytes(Wire(), WriterEnvelopeCodec.Encode(changed, Budget()).Bytes.AsSpan(), Budget()));
    }

    [Theory]
    [InlineData(0)]
    [InlineData(1)]
    [InlineData(2)]
    [InlineData(3)]
    [InlineData(4)]
    [InlineData(5)]
    [InlineData(6)]
    [InlineData(7)]
    [InlineData(8)]
    [InlineData(9)]
    public void EveryOriginalWorkComponentFloorRejectsReductionOrSwap(int component)
    {
        var bytes = Wire(2); var offset = Offset($"Cumulative.{component}", 2) + 2;
        var value = BinaryPrimitives.ReadInt64BigEndian(bytes.AsSpan(offset, 8));
        BinaryPrimitives.WriteInt64BigEndian(bytes.AsSpan(offset, 8), 0);
        // Even a larger total in another component cannot replace the original event floor.
        var other = Offset($"Cumulative.{(component + 1) % 10}", 2) + 2;
        BinaryPrimitives.WriteInt64BigEndian(bytes.AsSpan(other, 8), value + 100);
        Reject(bytes, 2);
        Assert.Equal(Wire(2), WriterEnvelopeCodec.Encode(Decode(Wire(2), 2), Budget()).Bytes.ToArray());
    }

    [Fact]
    public void OriginalWorkInclusiveMaximumAndOneOverAreNotCodecBudgetSeeds()
    {
        var input = Input(3); Assert.Equal(100000, Decode(Wire(3), 3).Work.Cumulative.Units);
        Reject(input with { Work = input.Work with { Cumulative = new(Checks: 100001) } });
        Reject(input with { Work = input.Work with { Capture = new(Checks: -1) } });
        Reject(input with { Work = input.Work with { Capture = new(Checks: long.MaxValue) } });
        Reject(Input() with { Work = new(new(Checks: 1), new(), new()) });
        var budget = Budget();
        WriterEnvelopeCodec.Encode(input, budget);
        Assert.Equal(WriterEnvelopeCodec.OperationWork, budget.Consumed);
    }

    [Fact]
    public void SharedBudgetExactBoundaryFailureNoRefundAndNoCounterOverflow()
    {
        var shortBudget = new WriterCodecBudget(WriterEnvelopeCodec.OperationWork - 1);
        Assert.Throws<WriterEnvelopeException>(() => WriterEnvelopeCodec.Encode(Input(), shortBudget));
        Assert.Equal(0, shortBudget.Consumed);
        var shared = Budget(2);
        WriterEnvelopeCodec.Encode(Input(), shared);
        Assert.Throws<WriterEnvelopeException>(() => WriterEnvelopeCodec.Decode([1], Input().Scope, shared));
        Assert.Equal(2 * WriterEnvelopeCodec.OperationWork, shared.Consumed);
        Assert.Throws<WriterEnvelopeException>(() => WriterEnvelopeCodec.SameBytes(Wire(), Wire(), shared));
        Assert.Equal(2 * WriterEnvelopeCodec.OperationWork, shared.Consumed);
        Assert.Throws<ArgumentOutOfRangeException>(() => new WriterCodecBudget(-1));
        var huge = new WriterCodecBudget(long.MaxValue);
        WriterEnvelopeCodec.Encode(Input(), huge);
        Assert.Equal(WriterEnvelopeCodec.OperationWork, huge.Consumed);
    }

    [Fact]
    public async Task ConcurrentOperationsShareOneAtomicBudgetAndDeterministicBytes()
    {
        var input = Input(); var shared = Budget(8);
        var results = await Task.WhenAll(Enumerable.Range(0, 24).Select(_ => Task.Run(() =>
        {
            try { return WriterEnvelopeCodec.Encode(input, shared); }
            catch (WriterEnvelopeException e) { Assert.Equal("codec-work", e.Code); return null; }
        })));
        Assert.Equal(8, results.Count(x => x is not null));
        Assert.Equal(8 * WriterEnvelopeCodec.OperationWork, shared.Consumed);
        foreach (var result in results.OfType<EncodedWriterEnvelope>()) Assert.Equal(Wire(), result.Bytes.ToArray());
    }

    [Fact]
    public void PayloadMaximumHashTamperingAndDetachedOutput()
    {
        var input = Input() with { InnerPayload = ImmutableArray.CreateRange(new byte[WriterEnvelopeCodec.MaximumPayloadBytes]) };
        var encoded = WriterEnvelopeCodec.Encode(input, Budget());
        Assert.Equal(input.InnerPayload.Length, WriterEnvelopeCodec.Decode(encoded.Bytes.AsSpan(), input.Scope, Budget()).InnerPayload.Length);
        Reject(input with { InnerPayload = ImmutableArray.CreateRange(new byte[WriterEnvelopeCodec.MaximumPayloadBytes + 1]) });
        Reject(input with { InnerPayload = [] });
        Reject(input with { InnerPayload = default });
        var wire = Wire(); wire[Offset("Payload") + 6] ^= 1; Reject(wire);
        wire = Wire(); wire[^1] ^= 1; Reject(wire);
        var original = Wire(); var decoded = Decode(original); original.AsSpan().Clear();
        Assert.Equal(Input().InnerPayload.ToArray(), decoded.InnerPayload.ToArray());
        var forged = encoded with { Bytes = ImmutableArray.CreateRange(Wire()), Digest = encoded.Digest };
        Assert.False(WriterEnvelopeCodec.SameBytes(encoded.Bytes.AsSpan(), forged.Bytes.AsSpan(), Budget()));
        Assert.True(WriterEnvelopeCodec.SameBytes(encoded.Bytes.AsSpan(), encoded.Bytes.AsSpan(), Budget()));
        Assert.False(WriterEnvelopeCodec.SameBytes(Wire(), Wire()[..^1], Budget()));
    }

    [Fact]
    public void TotalEnvelopeBoundRejectsBeforeTraversal()
    {
        Reject(new byte[WriterEnvelopeCodec.MaximumBytes + 1]);
        Reject(new byte[WriterEnvelopeCodec.MaximumBytes]); // Size fits, invalid header.
        Assert.Throws<WriterEnvelopeException>(() => WriterEnvelopeCodec.SameBytes(new byte[WriterEnvelopeCodec.MaximumBytes + 1], [], Budget()));
    }

    [Fact]
    public void AllSupportedCollectionKeysRoundtripInCanonicalOrder()
    {
        var input = Input() with
        {
            ExpectedVersions = Enumerable.Range(1, 5).Select(i => new WriterExpectedVersion((WriterVersionKind)i, i)).ToImmutableArray(),
            PinnedFacts = Enumerable.Range(1, 5).Select(i => new WriterPinnedFact((WriterFactKind)i, "r", new(i, 7))).ToImmutableArray()
        };
        var actual = WriterEnvelopeCodec.Decode(WriterEnvelopeCodec.Encode(input, Budget()).Bytes.AsSpan(), input.Scope, Budget());
        Assert.Equal(input.ExpectedVersions.ToArray(), actual.ExpectedVersions.ToArray());
        Assert.Equal(input.PinnedFacts.ToArray(), actual.PinnedFacts.ToArray());
        Reject(input with { PinnedFacts = input.PinnedFacts.Reverse().ToImmutableArray() });
    }

    [Fact]
    public void NullRequiredShapesRejectWithoutPartialOutput()
    {
        var input = Input(); Reject(null!);
        Reject(input with { Scope = null! }); Reject(input with { Origin = null! });
        Reject(input with { Target = null! }); Reject(input with { Profile = null! });
        Reject(input with { Work = null! }); Reject(input with { Work = input.Work with { Capture = null! } });
        Reject(input with { ExpectedVersions = [null!] }); Reject(input with { PinnedFacts = [null!] });
        Reject(input with { Namespace = null! }); Reject(input with { Profile = input.Profile with { Hash = default } });
    }

    [Fact]
    public void ExistingPdrS1CanonicalBytesAndCaptureFloorAreWrappedWithoutReencoding()
    {
        var identity = EntryEligibilityTests.Identity(); var receipt = EntryEligibilityTests.Receipt(identity);
        var epoch = new ReservationEpoch(Guid.NewGuid(), Guid.NewGuid(), 2, "original-profile-hash");
        var order = new EntryOrderFacts(receipt, epoch, Guid.NewGuid(), Guid.NewGuid(), new(10));
        var facts = ProtectedDependencyFacts.Create(order, 1, Guid.NewGuid(), true, EntryEligibilityTests.Origin,
            4096, [], [], [], [0, 255, 128]);
        // Read-only observation of the existing private grammar; production has no new export or mutator.
        var canonical = ((byte[])typeof(ProtectedDependencyFacts).GetField("canonical", BindingFlags.Instance | BindingFlags.NonPublic)!.GetValue(facts)!).ToArray();
        var before = canonical.ToArray();
        var input = Input(2) with
        {
            Scope = new(identity.Owner.UserId, identity.Owner.AccountId, identity.Owner.VenueAccountId),
            InnerPayload = ImmutableArray.CreateRange(canonical),
            Work = new(facts.CaptureWork, facts.CaptureWork, facts.CaptureWork)
        };
        var decoded = WriterEnvelopeCodec.Decode(WriterEnvelopeCodec.Encode(input, Budget()).Bytes.AsSpan(), input.Scope, Budget());
        Assert.Equal(before, decoded.InnerPayload.ToArray());
        Assert.Equal(facts.CaptureWork, decoded.Work.Capture);
        Assert.Equal(facts.CaptureWork, decoded.Work.PrivatePlan);
        Assert.Equal(facts.CaptureWork, decoded.Work.Cumulative);
        Assert.Equal(before, canonical);
    }
}
