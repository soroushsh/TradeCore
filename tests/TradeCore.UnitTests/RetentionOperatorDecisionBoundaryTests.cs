using System.Buffers.Binary;
using System.Security.Cryptography;
using System.Text;
using TradeCore.Infrastructure.Persistence.G02;
using Xunit.Abstractions;

namespace TradeCore.UnitTests;

// Representation tests only. Synthetic positive bytes confer no live authority.
public sealed class RetentionOperatorDecisionBoundaryTests(ITestOutputHelper output)
{
    private static readonly Guid Decision = Guid.Parse("32345678-9abc-4def-8123-000000000001");
    private static readonly Guid Observation = Guid.Parse("32345678-9abc-4def-8123-000000000002");

    private static byte[] Proof(RetentionAttemptStart original) => RetentionOutcomeRecordCodec.Encode(original,
        new(Observation, RetentionAttemptFactKind.WholeRollback,
            RetentionAttemptObservation.ProvenWholeRollback, RetentionUncertainty.None, []));

    [Fact]
    public void MinimumPositiveProofAndOneCharacterActorHaveExactIndependentWireLayout()
    {
        var original = RetentionAttemptProtocolTests.Start();
        var proof = Proof(original);
        Assert.Equal(150, proof.Length);
        var actual = RetentionOperatorDecisionRecord.CreateData(original, Decision, "x",
            RetentionAttemptStatus.Aborted, proof).Encode();
        // Build an independent fixed-offset oracle, without the production writer.
        var expected = new byte[297];
        "TAOD1\0"u8.CopyTo(expected);
        var identities = new[] { original.Context.Owner.UserId, original.Context.Owner.AccountId,
            original.Context.Owner.VenueAccountId, original.Context.OriginalOperationId, original.AttemptId, Decision };
        for (var i = 0; i < identities.Length; i++)
            identities[i].TryWriteBytes(expected.AsSpan(6 + i * 16, 16), bigEndian: true, out _);
        BinaryPrimitives.WriteInt32LittleEndian(expected.AsSpan(102, 4), 3);
        SHA256.HashData(original.Encode()).CopyTo(expected, 106);
        BinaryPrimitives.WriteUInt32LittleEndian(expected.AsSpan(138, 4), 1);
        expected[142] = (byte)'x';
        BinaryPrimitives.WriteUInt32LittleEndian(expected.AsSpan(143, 4), 150);
        proof.CopyTo(expected, 147);
        Assert.Equal(expected, actual);
        Assert.Equal(expected, RetentionOperatorDecisionRecord.DecodeData(original, expected).Encode());
    }

    [Theory]
    [InlineData(149)]
    [InlineData(65_536)]
    [InlineData(65_537)]
    public void ProofLengthBoundaryNeverBypassesPositiveEvidenceValidation(int size)
    {
        var original = RetentionAttemptProtocolTests.Start();
        var incoming = new byte[size];
        Proof(original).AsSpan(0, Math.Min(size, 150)).CopyTo(incoming);
        // 65,536 is the transport ceiling, not a promise that padding a canonical
        // 150-byte whole-rollback observation creates valid positive evidence.
        if (size >= 150) BinaryPrimitives.WriteUInt32LittleEndian(incoming.AsSpan(146, 4), (uint)(size - 150));
        Assert.Throws<ArgumentException>(() => RetentionOperatorDecisionRecord.CreateData(original, Decision,
            "x", RetentionAttemptStatus.Aborted, incoming));
    }

    [Theory]
    [InlineData(0)]
    [InlineData(1)]
    [InlineData(2)]
    [InlineData(3)]
    public void InvalidUtf16AndEmbeddedNulCannotBecomeActorBytes(int scenario)
    {
        var original = RetentionAttemptProtocolTests.Start();
        // Attribute string metadata cannot preserve lone UTF-16 surrogates.
        var actor = scenario switch { 0 => new string((char)0xdc00, 1),
            1 => new string([(char)0xd800, 'x']), 2 => new string([(char)0xdc00, (char)0xd800]),
            _ => "x\0" };
        Assert.Throws<ArgumentException>(() => RetentionOperatorDecisionRecord.CreateData(original, Decision,
            actor, RetentionAttemptStatus.Aborted, Proof(original)));
    }

    [Theory]
    [InlineData("\U0001f600")]
    [InlineData("é")]
    [InlineData("e\u0301")]
    public void ActorWireBytesPreserveExactStrictUtf8WithoutNormalization(string actor)
    {
        var original = RetentionAttemptProtocolTests.Start();
        var bytes = RetentionOperatorDecisionRecord.CreateData(original, Decision, actor,
            RetentionAttemptStatus.Aborted, Proof(original)).Encode();
        var expected = new UTF8Encoding(false, true).GetBytes(actor);
        Assert.Equal((uint)expected.Length, BinaryPrimitives.ReadUInt32LittleEndian(bytes.AsSpan(138, 4)));
        Assert.Equal(expected, bytes.AsSpan(142, expected.Length).ToArray());
        Assert.Equal(actor, RetentionOperatorDecisionRecord.DecodeData(original, bytes).ActorDatabaseLogin);
    }

    [Fact]
    public void DirectSynchronousOversizeRejectionAllocationDoesNotScaleWithInput()
    {
        var original = RetentionAttemptProtocolTests.Start();
        var proof = Proof(original);
        int[] sizes = [1_048_576, 8_388_608];
        var proofs = sizes.Select(size => new byte[size]).ToArray();
        var actors = sizes.Select(size => new string('a', size)).ToArray();
        // All caller buffers and warmup are outside measurement. Calls below are
        // direct compiled calls; no reflection, closures or assertions intervene.
        for (var i = 0; i < 4; i++)
        {
            try { RetentionOperatorDecisionRecord.CreateData(original, Decision, actors[0], RetentionAttemptStatus.Aborted, proof); }
            catch (ArgumentException) { }
            try { RetentionOperatorDecisionRecord.CreateData(original, Decision, "x", RetentionAttemptStatus.Aborted, proofs[0]); }
            catch (ArgumentException) { }
        }
        for (var i = 0; i < sizes.Length; i++)
        {
            var proofRejected = false;
            var before = GC.GetAllocatedBytesForCurrentThread();
            try { RetentionOperatorDecisionRecord.CreateData(original, Decision, "x", RetentionAttemptStatus.Aborted, proofs[i]); }
            catch (ArgumentException) { proofRejected = true; }
            var proofAllocated = GC.GetAllocatedBytesForCurrentThread() - before;
            var actorRejected = false;
            before = GC.GetAllocatedBytesForCurrentThread();
            try { RetentionOperatorDecisionRecord.CreateData(original, Decision, actors[i], RetentionAttemptStatus.Aborted, proof); }
            catch (ArgumentException) { actorRejected = true; }
            var actorAllocated = GC.GetAllocatedBytesForCurrentThread() - before;
            output.WriteLine($"Input={sizes[i]} bytes/chars; proof rejection={proofAllocated} bytes; actor rejection={actorAllocated} bytes.");
            Assert.True(proofRejected && actorRejected);
            Assert.InRange(proofAllocated, 0L, 65_536L);
            Assert.InRange(actorAllocated, 0L, 65_536L);
        }
        // 64 KiB is a regression threshold for invalid input, never a production
        // memory, throughput, durability or financial-capacity guarantee.
    }
}
