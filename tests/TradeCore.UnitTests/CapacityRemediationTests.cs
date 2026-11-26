using System.Globalization;
using System.Numerics;
using System.Text;
using TradeCore.Application.FinancialArithmetic;
using TradeCore.Application.FinancialArithmetic.Capacity;
using Xunit.Abstractions;

namespace TradeCore.UnitTests;

public class CapacityRemediationTests(ITestOutputHelper output)
{
    [Fact]
    public void Audit867MillionByteCounterexampleRejectsBeforeEncodingAllocation()
    {
        var limits = CapacityTestData.Limits with { AllocationSafetyFactor = 1, WorkSafetyFactor = 1,
            IdentifierBytes = 32_000_000, InputBytes = 70_000_000, OutputBytes = 70_000_000,
            EstimatedBytes = 591_660_032 };
        var p = CapacityTestData.Profile(limits: limits, k: 1);
        var e = CapacityTestData.Envelope() with { ScopeId = new string('a', 32_000_000),
            Anchor = new(AllocationSide.Long, new(12), new Rational(1), default) };
        var baseline = GC.GetAllocatedBytesForCurrentThread();
        var result = new CapacityAdmissionEvaluator().Evaluate(p, e);
        var allocated = GC.GetAllocatedBytesForCurrentThread() - baseline;
        Assert.False(result.Accepted); Assert.Equal("capacity:estimated-bytes", result.Result);
        Assert.InRange(allocated, 0, 65_536); // only fixed preflight records; input allocated outside measurement
        output.WriteLine($"AUDIT-ALLOCATION before=867167080 budget=591660032 after={allocated} accepted={result.Accepted}");
    }

    [Theory]
    [InlineData("memory")]
    [InlineData("work")]
    [InlineData("output")]
    public void WholePathRejectsOneBelowDerivedRequirement(string resource)
    {
        var original = CapacityTestData.Admit(); var req = original.Certificate.CloseRequirements;
        var limits = resource switch {
            "memory" => original.Profile.Limits with { EstimatedBytes = req.EstimatedBytes - 1 },
            "work" => original.Profile.Limits with { WorkUnits = req.WorkUnits - 1 },
            _ => original.Profile.Limits with { OutputBytes = req.OutputBytes - 1 }
        };
        var result = new CapacityAdmissionEvaluator().Evaluate(CapacityTestData.Profile(2, limits), original.Certificate.Envelope);
        Assert.False(result.Accepted);
        Assert.True(original.Reduce(new(12), new(1), 0).Next.IsFlat);
    }

    [Fact]
    public void ThirteenByteEvidenceCounterexampleIsRejected()
    {
        var p = CapacityTestData.Profile(limits: CapacityTestData.Limits with { EvidenceBytesPerOperation = 1, EvidenceBytes = 13 });
        var result = new CapacityAdmissionEvaluator().Evaluate(p, CapacityTestData.Envelope());
        Assert.False(result.Accepted); Assert.Equal("capacity:evidence-record-bytes", result.Result);
        var accepted = CapacityTestData.Admit(); var c = accepted.Certificate;
        output.WriteLine($"EVIDENCE old_reserved=13 old_certificate=1474 rejected={result.Result} " +
            $"new_certificate_bytes={Encoding.UTF8.GetByteCount(c.ToCanonicalString(accepted.Profile))} " +
            $"certificate_bound={c.Evidence.CertificateBytes} checkpoint_bound={c.Evidence.CheckpointBytes} " +
            $"operation_bound={c.Evidence.OperationBytes} base_bound={c.Evidence.BaseBytes} total_reserved={c.ReservedEvidenceBytes}");
    }

    [Theory]
    [InlineData(-1)]
    [InlineData(0)]
    [InlineData(1)]
    public void EvidenceRecordQuotaBoundaryUsesDerivedEncodingRequirement(int delta)
    {
        var c = CapacityTestData.Admit().Certificate;
        var p = CapacityTestData.Profile(limits: CapacityTestData.Limits with { EvidenceBytesPerOperation = c.Evidence.OperationBytes + delta });
        var result = new CapacityAdmissionEvaluator().Evaluate(p, c.Envelope);
        Assert.Equal(delta >= 0, result.Accepted);
        if (result.Accepted)
        {
            var encoded = Encoding.UTF8.GetByteCount(result.Certificate!.ToCanonicalString(p));
            Assert.True(encoded <= result.Certificate.Evidence.CertificateBytes);
            Assert.Equal(c.Envelope.RetainedEvidenceBytes + result.Certificate.Evidence.BaseBytes +
                result.Certificate.ReservedOperations * result.Certificate.Evidence.OperationBytes, result.Certificate.ReservedEvidenceBytes);
            Assert.True(result.Certificate.Evidence.BaseBytes >= encoded);
        }
    }

    [Theory]
    [InlineData(0xd800)]
    [InlineData(0xd801)]
    [InlineData(0xdbff)]
    [InlineData(0xdc00)]
    [InlineData(0xdfff)]
    public void UnpairedSurrogatesCannotBecomeProfilesOrIdentifiers(int surrogate)
    {
        var malformed = "assumption-" + new string((char)surrogate, 1);
        Assert.Throws<ArgumentException>(() => new CapacityProfile("unicode", 1, 256, "audit", malformed, CapacityTestData.Limits));
        Assert.Throws<ArgumentException>(() => new CapacityProfile(malformed, 1, 256, "audit", "valid", CapacityTestData.Limits));
        var p = CapacityTestData.Profile();
        Assert.False(new CapacityAdmissionEvaluator().Evaluate(p, CapacityTestData.Envelope() with { ScopeId = malformed }).Accepted);
    }

    [Theory]
    [InlineData("en-US")]
    [InlineData("fa-IR")]
    public void ValidUnicodeProfilesStayDistinctAndTamperingFails(string culture)
    {
        var old = CultureInfo.CurrentCulture;
        try
        {
            CultureInfo.CurrentCulture = CultureInfo.GetCultureInfo(culture);
            var a = new CapacityProfile("unicode", 1, 256, "audit", "فارسی \uFFFD", CapacityTestData.Limits);
            var b = new CapacityProfile("unicode", 1, 256, "audit", "فارسی \U0001F642", CapacityTestData.Limits);
            Assert.NotEqual(a.Hash, b.Hash);
            var e = CapacityTestData.Envelope(); var c = new CapacityAdmissionEvaluator().Evaluate(a, e).Certificate!;
            Assert.False(new CapacityCertificateVerifier(new CapacityProfileRegistry([b])).Verify(c, e).Valid);
            Assert.False(new CapacityCertificateVerifier(new CapacityProfileRegistry([a])).Verify(c with { Digest = b.Hash }, e).Valid);
        }
        finally { CultureInfo.CurrentCulture = old; }
    }

    [Fact]
    public void OversizedTamperedSerializationRejectsWithoutFormattingTheHugeValue()
    {
        var r = CapacityTestData.Admit();
        var huge = BigInteger.One << 1_000_000;
        var tampered = r.Certificate with { ReservedEvidenceBytes = huge };
        var start = GC.GetAllocatedBytesForCurrentThread();
        Assert.Throws<CapacityExceededException>(() => tampered.ToCanonicalString(r.Profile));
        var allocated = GC.GetAllocatedBytesForCurrentThread() - start;
        Assert.True(allocated < 1_000_000); // output upper buffer and fixed fields; never a 300K-digit string
        Assert.False(new CapacityCertificateVerifier(new CapacityProfileRegistry([r.Profile])).Verify(tampered, r.Certificate.Envelope).Valid);
    }

    [Fact]
    public void RecoveryCapacityIsReservedBeforeNewRisk()
    {
        var e = CapacityTestData.Envelope();
        var p = CapacityTestData.Profile(limits: CapacityTestData.Limits with { RecoveryOperations = 12 });
        Assert.Equal("capacity:recovery-operations", new CapacityAdmissionEvaluator().Evaluate(p, e).Result);
    }

    [Fact]
    public void VerificationPreflightsOversizedTrustedFactsBeforeEqualityOrFormatting()
    {
        var r = CapacityTestData.Admit();
        var huge = r.Certificate.Envelope with { ScopeId = new string('a', 32_000_000) };
        var start = GC.GetAllocatedBytesForCurrentThread();
        var result = new CapacityCertificateVerifier(new CapacityProfileRegistry([r.Profile]))
            .Verify(r.Certificate with { Envelope = huge }, huge);
        Assert.False(result.Valid);
        Assert.InRange(GC.GetAllocatedBytesForCurrentThread() - start, 0, 65_536);
        Assert.True(r.Reduce(new(12), new(1), 0).Next.IsFlat);
    }

    [Fact]
    public void LargeProfileMetadataRejectsBeforeHashBufferAllocation()
    {
        var id = new string('a', 32_000_000);
        var limits = CapacityTestData.Limits with { IdentifierBytes = id.Length,
            InputBytes = 70_000_000, OutputBytes = 70_000_000, EstimatedBytes = 591_660_032 };
        var start = GC.GetAllocatedBytesForCurrentThread();
        Assert.Throws<CapacityExceededException>(() => new CapacityProfile(id, 1, 256, "audit", "metadata", limits));
        Assert.InRange(GC.GetAllocatedBytesForCurrentThread() - start, 0, 65_536);
    }

    [Fact]
    public void OversizedGrowthNotionalRejectsBeforeUnmeteredRationalConstruction()
    {
        var r = CapacityTestData.Admit(); var enormous = BigInteger.One << 1_000_000;
        var start = GC.GetAllocatedBytesForCurrentThread();
        var result = r.TryRebase(r.Profile, new(1), new(enormous), new(10), 1);
        Assert.False(result.Accepted); Assert.Equal("capacity:integer-bits", result.Result);
        Assert.InRange(GC.GetAllocatedBytesForCurrentThread() - start, 0, 65_536);
        Assert.True(r.Reduce(new(12), new(1), 0).Next.IsFlat);
    }
}
