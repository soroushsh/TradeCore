using System.Globalization;
using System.Numerics;
using TradeCore.Application.FinancialArithmetic;
using TradeCore.Application.FinancialArithmetic.Capacity;

namespace TradeCore.UnitTests;

public class CapacityProfileTests
{
    [Fact]
    public void MissingInconsistentAndUnsupportedLimitsFailClosed()
    {
        Assert.Throws<ArgumentException>(() => CapacityTestData.Profile(limits: CapacityTestData.Limits with { IntegerBits = 0 }));
        Assert.Throws<ArgumentException>(() => CapacityTestData.Profile(limits: CapacityTestData.Limits with { WorkSafetyFactor = 0 }));
        Assert.Throws<ArgumentException>(() => CapacityTestData.Profile(k: 0));
        Assert.Throws<OverflowException>(() => CapacityTestData.Profile(k: int.MaxValue / 3,
            limits: CapacityTestData.Limits with { IntegerBits = int.MaxValue, NumeratorBits = int.MaxValue, DenominatorBits = int.MaxValue }));
        Assert.Throws<ArgumentException>(() => new CapacityProfile("unsafe\nidentity", 1, 1, "test", "assumptions", CapacityTestData.Limits));
    }

    [Fact]
    public void ProfileHashBindsEveryLimitVersionAndAssumption()
    {
        var p = CapacityTestData.Profile();
        Assert.Equal(p.Hash, CapacityTestData.Profile().Hash);
        Assert.NotEqual(p.Hash, CapacityTestData.Profile(2).Hash);
        Assert.NotEqual(p.Hash, CapacityTestData.Profile(limits: p.Limits with { WorkUnits = p.Limits.WorkUnits - 1 }).Hash);
        Assert.NotEqual(p.Hash, new CapacityProfile(p.Id, p.Version, p.AdmissionAnchorBits, p.CalibrationId,
            p.Assumptions + " revised", p.Limits).Hash);
        Assert.Throws<ArgumentException>(() => new CapacityProfileRegistry([p, CapacityTestData.Profile()]));
    }

    [Theory]
    [InlineData("en-US")]
    [InlineData("fa-IR")]
    public void CertificatesAreDeterministicInvariantAndBounded(string culture)
    {
        var old = CultureInfo.CurrentCulture;
        try
        {
            var p = CapacityTestData.Profile(); var e = CapacityTestData.Envelope();
            var evaluator = new CapacityAdmissionEvaluator(); var expected = evaluator.Evaluate(p, e).Certificate!;
            CultureInfo.CurrentCulture = CultureInfo.GetCultureInfo(culture);
            var actual = evaluator.Evaluate(CapacityTestData.Profile(), e).Certificate!;
            Assert.Equal(expected, actual);
            Assert.Equal(expected.ToCanonicalString(p), actual.ToCanonicalString(p));
            Assert.True(new CapacityCertificateVerifier(new CapacityProfileRegistry([p])).Verify(actual, e).Valid);
            Assert.InRange(System.Text.Encoding.UTF8.GetByteCount(actual.ToCanonicalString(p)), 1, actual.CloseRequirements.OutputBytes);
        }
        finally { CultureInfo.CurrentCulture = old; }
    }

    [Fact]
    public void VerificationRecomputesCertificateAndComparesTrustedFacts()
    {
        var p = CapacityTestData.Profile(); var e = CapacityTestData.Envelope();
        var c = new CapacityAdmissionEvaluator().Evaluate(p, e).Certificate!;
        var verify = new CapacityCertificateVerifier(new CapacityProfileRegistry([p]));
        var changes = new[] {
            c with { Digest = new string('0', 64) }, c with { ProfileHash = new string('0', 64) },
            c with { ReservedWorkUnits = c.ReservedWorkUnits - 1 },
            c with { Economic = c.Economic with { Fees = c.Economic.Fees + 1 } },
            c with { CloseRequirements = c.CloseRequirements with { Operations = 1 } },
            c with { Headroom = c.Headroom with { WorkUnits = 0 } },
            c with { CreationUsage = c.CreationUsage with { Operations = 0 } },
            c with { CreationResult = "trusted" }, c with { ReservedEvidenceBytes = 1 },
            c with { Envelope = e with { ScopeId = "another-epoch" } },
            c with { ProfileVersion = 2 }
        };
        foreach (var changed in changes) Assert.False(verify.Verify(changed, e).Valid);
        Assert.False(verify.Verify(c, e with { WalletUnits = 99 }).Valid);
        Assert.Equal("unsupported-profile", new CapacityCertificateVerifier(new CapacityProfileRegistry([])).Verify(c, e).Result);
        Assert.False(new CapacityCertificateVerifier(new CapacityProfileRegistry([CapacityTestData.Profile(limits:
            p.Limits with { AllocationSteps = 100 })])).Verify(c, e).Valid);
    }

    public static IEnumerable<object[]> LimitNames => new[] { "integer", "numerator", "denominator", "product",
        "gcd", "operations", "memory", "input", "output", "work", "allocations", "lifetime", "evidence", "counter" }
        .Select(s => new object[] { s });

    [Theory]
    [MemberData(nameof(LimitNames))]
    public void AdmissionChecksExactRequirementAndOneBelowAndAbove(string name)
    {
        var p = CapacityTestData.Profile(); var e = CapacityTestData.Envelope();
        var c = new CapacityAdmissionEvaluator().Evaluate(p, e).Certificate!;
        var r = c.CloseRequirements;
        foreach (var delta in new[] { -1, 0, 1 })
        {
            var l = p.Limits; var env = e;
            l = name switch {
                "integer" => l with { IntegerBits = r.IntermediateBits + delta, ProductBits = r.IntermediateBits + delta,
                    NumeratorBits = r.StateBits, DenominatorBits = r.StateBits },
                "numerator" => l with { NumeratorBits = r.StateBits + delta },
                "denominator" => l with { DenominatorBits = r.StateBits + delta },
                "product" => l with { ProductBits = r.IntermediateBits + delta },
                "gcd" => l with { GcdSteps = r.GcdSteps + delta },
                "operations" => l with { Operations = r.Operations + delta },
                "memory" => l with { EstimatedBytes = r.EstimatedBytes + delta },
                "input" => l with { InputBytes = r.InputBytes + delta },
                "output" => l with { OutputBytes = r.OutputBytes + delta },
                "work" => l with { WorkUnits = r.WorkUnits + delta },
                "allocations" => l with { AllocationSteps = (long)c.Economic.RemainingSteps + delta },
                "lifetime" => l with { LifetimeWorkUnits = c.ReservedWorkUnits + delta },
                "evidence" => l with { EvidenceBytes = c.ReservedEvidenceBytes + delta },
                _ => l
            };
            if (name == "counter") env = env with { CounterLimit = c.ReservedOperations + delta };
            var result = new CapacityAdmissionEvaluator().Evaluate(CapacityTestData.Profile(limits: l), env);
            Assert.Equal(delta >= 0, result.Accepted);
        }
    }

    [Fact]
    public void InvalidDomainOrMissingCloseSpaceRejectsNewRisk()
    {
        var p = CapacityTestData.Profile(); var e = CapacityTestData.Envelope();
        var invalid = new[] { e with { QuantityStepUnits = 5 }, e with { TickUnits = 0 },
            e with { MaximumFeeRateUnits = CapacityTestData.V }, e with { ExistingLiabilityUnits = 1 },
            e with { WalletUnits = 1001 }, e with { CounterHighWater = e.CounterLimit },
            e with { Anchor = e.Anchor with { Cost = new Rational(BigInteger.One << 256) } },
            e with { MaximumPriceUnits = BigInteger.One << 30000 },
            e with { ScopeId = new string('x', (int)p.Limits.InputBytes + 1) } };
        foreach (var bad in invalid) Assert.False(new CapacityAdmissionEvaluator().Evaluate(p, bad).Accepted);
    }

    [Theory]
    [InlineData(1)]
    [InlineData(-1)]
    public void AdmissionAnchorMagnitudeBoundaryIsExactForEitherSign(int sign)
    {
        var p = CapacityTestData.Profile(); var e = CapacityTestData.Envelope();
        var max = (BigInteger.One << p.AdmissionAnchorBits) - 1;
        foreach (var delta in new[] { -1, 0, 1 })
        {
            var facts = e with { Anchor = e.Anchor with { Gross = new Rational(sign * (max + delta)) } };
            var result = new CapacityAdmissionEvaluator().Evaluate(p, facts);
            Assert.Equal(delta <= 0, result.Accepted);
            if (result.Accepted)
                Assert.True(CloseReservation.RestoreInitial(result.Certificate!, facts, new CapacityProfileRegistry([p]))
                    .Reduce(facts.Anchor.Quantity, new(1), 0).Next.IsFlat);
        }
    }
}
