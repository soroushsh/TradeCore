using System.Numerics;
using System.Text;

namespace TradeCore.Application.FinancialArithmetic.Capacity;

/// <summary>Trusted offline facts for ONE position epoch, with a fixed multiplier and
/// bounded future price/fee domain. Not client input or proof of market provenance.</summary>
public sealed record AdmissionEnvelope(string ScopeId, MeteredAnchor Anchor, BigInteger TickUnits,
    BigInteger QuantityStepUnits, BigInteger MaximumPriceUnits, BigInteger MultiplierUnits,
    BigInteger MaximumFeeRateUnits, BigInteger MarginUnits, BigInteger WalletUnits,
    BigInteger WalletFundingCapUnits, BigInteger ExistingLiabilityUnits,
    BigInteger HistoricalFeeUnits, BigInteger HistoricalCreditUnits, BigInteger HistoricalDebitUnits,
    BigInteger CounterHighWater, BigInteger CounterLimit, BigInteger RetainedEvidenceBytes = default,
    BigInteger RetainedWorkUnits = default, long RetainedOperations = 0)
{
    internal IEnumerable<BigInteger> Components => [Anchor.Quantity.Value, Anchor.Cost.Numerator,
        Anchor.Cost.Denominator, Anchor.Gross.Numerator, Anchor.Gross.Denominator, TickUnits,
        QuantityStepUnits, MaximumPriceUnits, MultiplierUnits, MaximumFeeRateUnits, MarginUnits,
        WalletUnits, WalletFundingCapUnits, ExistingLiabilityUnits, HistoricalFeeUnits,
        HistoricalCreditUnits, HistoricalDebitUnits, CounterHighWater, CounterLimit, RetainedEvidenceBytes, RetainedWorkUnits];
    internal object[] Fields() => [ScopeId, (int)Anchor.Side, .. Components.Cast<object>(), RetainedOperations];
}

public sealed record EconomicCapacity(BigInteger RemainingSteps, BigInteger ExitNotional,
    BigInteger Fees, BigInteger PositiveGross, BigInteger NegativeGrossAndFees,
    BigInteger Wallet, BigInteger Deficit, BigInteger TotalFees, BigInteger TotalCredits,
    BigInteger TotalDebits, BigInteger AdditionalFunding, BigInteger Settlement,
    BigInteger TransientAvailable, BigInteger JournalGross)
{
    internal object[] Fields() => [RemainingSteps, ExitNotional, Fees,
        PositiveGross, NegativeGrossAndFees, Wallet, Deficit, TotalFees, TotalCredits, TotalDebits,
        AdditionalFunding, Settlement, TransientAvailable, JournalGross];
}

/// <summary>Deterministic evidence, NOT a bearer authorization token. Verify against trusted
/// expected facts and the retained profile registry; a checksum alone proves no authority.</summary>
public sealed record CapacityCertificate(string ProfileId, int ProfileVersion, string ProfileHash,
    AdmissionEnvelope Envelope, EconomicCapacity Economic, ResourceRequirements CloseRequirements,
    ResourceRequirements Headroom, ResourceRequirements CreationUsage, BigInteger ReservedOperations,
    BigInteger ReservedWorkUnits, BigInteger ReservedEvidenceBytes, EvidenceRequirements Evidence,
    string CreationResult, string Digest)
{
    internal object[] Fields(bool digest) => [BoundedCanonical.Version, CapacityProfile.Grammar, CapacityProfile.CostModel,
        ProfileId, ProfileVersion, ProfileHash, .. Envelope.Fields(), .. Economic.Fields(),
        .. CloseRequirements.Fields(), .. Headroom.Fields(), .. CreationUsage.Fields(), ReservedOperations,
        ReservedWorkUnits, ReservedEvidenceBytes, Evidence.CertificateBytes, Evidence.CheckpointBytes,
        Evidence.OperationBytes, Evidence.BaseBytes, CreationResult, digest ? Digest : ""];
    public string ToCanonicalString(CapacityProfile profile) => Encode(new(profile)).Text();
    internal CanonicalResult Encode(CapacityOperationBudget budget, bool digest = true)
    {
        var p = budget.Profile;
        if (Envelope.ScopeId.Length > p.Limits.IdentifierBytes) throw new CapacityExceededException("identifier-bytes");
        if (ProfileId != p.Id || ProfileVersion != p.Version || ProfileHash != p.Hash)
            throw new ArgumentException("Certificate profile mismatch.");
        // Re-derive the serializer bound; never trust caller-edited requirements.
        var (proof, evidence) = ResourceProof.Complete(p, Envelope);
        budget.Preflight(BoundedCanonical.Cost(evidence.CertificateBytes, proof.StateBits + 1, p.Limits));
        BoundedCanonical.RequireId(Envelope.ScopeId, p.Limits);
        return BoundedCanonical.Encode(budget, evidence.CertificateBytes, proof.StateBits + 1, () => Fields(digest), hash: !digest);
    }
}

public sealed record AdmissionResult(CapacityCertificate? Certificate, string Result)
{
    public bool Accepted => Certificate is not null;
}
public sealed record CertificateValidation(bool Valid, string Result, CapacityProfile? VerifiedProfile = null);

public interface ICapacityAdmissionEvaluator
{
    AdmissionResult Evaluate(CapacityProfile profile, AdmissionEnvelope envelope);
}
public interface ICapacityCertificateVerifier
{
    CertificateValidation Verify(CapacityCertificate certificate, AdmissionEnvelope expected);
}

/// <summary>Analytical proof over all step-aligned subdivisions, not sampling of future prices.
/// No persistence, production admission, shared-account locking or authorization is performed.</summary>
public sealed class CapacityAdmissionEvaluator : ICapacityAdmissionEvaluator
{
    private static readonly BigInteger V = BigInteger.Pow(10, 28);
    private static readonly BigInteger M = (BigInteger.One << 96) - 1;
    public AdmissionResult Evaluate(CapacityProfile profile, AdmissionEnvelope envelope)
        => Evaluate(profile, envelope, new(profile));
    internal AdmissionResult Evaluate(CapacityProfile profile, AdmissionEnvelope envelope, CapacityOperationBudget budget)
    {
        try { return new(Create(profile, envelope, budget), "accepted-offline-v2"); }
        catch (CapacityExceededException e) { return new(null, "capacity:" + e.Resource); }
        catch (OverflowException) { return new(null, "unsupported-cost-model-range"); }
        catch (ArgumentException) { return new(null, "invalid-envelope"); }
    }

    private static CapacityCertificate Create(CapacityProfile p, AdmissionEnvelope e, CapacityOperationBudget budget)
    {
        ArgumentNullException.ThrowIfNull(e); ArgumentNullException.ThrowIfNull(e.ScopeId); ArgumentNullException.ThrowIfNull(e.Anchor);
        if (e.ScopeId.Length > p.Limits.IdentifierBytes) throw new CapacityExceededException("identifier-bytes");
        // Complete preflight depends only on lengths/bit sizes: no scanning, formatting,
        // hash or large buffer exists yet. Reject the old 32M-ID workload here.
        var (proof, evidenceRequirement) = ResourceProof.Complete(p, e);
        budget.PrepareWholeOperation(proof);
        if (evidenceRequirement.OperationBytes > p.Limits.EvidenceBytesPerOperation)
            throw new CapacityExceededException("evidence-record-bytes");
        BoundedCanonical.RequireId(e.ScopeId, p.Limits);
        // Preexisting in-memory inputs must fit BEFORE canonical formatting/BigInteger arithmetic.
        foreach (var value in e.Components)
            if (value.GetBitLength() + (value.Sign < 0 ? 1L : 0L) > p.Limits.IntegerBits)
                throw new CapacityExceededException("integer-bits");
        var m = new BoundedArithmetic(p, budget);
        foreach (var value in new[] { e.Anchor.Cost.Numerator, e.Anchor.Cost.Denominator,
                     e.Anchor.Gross.Numerator, e.Anchor.Gross.Denominator })
            if (m.MeasureBits(value) > p.AdmissionAnchorBits)
                throw new CapacityExceededException("admission-anchor-bits");
        m.Validate(e.Anchor);
        if (e.TickUnits.Sign <= 0 || e.TickUnits > e.MaximumPriceUnits || e.TickUnits > M * V || e.QuantityStepUnits.Sign <= 0 ||
            e.MaximumPriceUnits.Sign <= 0 || e.MaximumPriceUnits > 3 * M * V ||
            e.Anchor.Quantity.Value > M * V || e.MultiplierUnits.Sign <= 0 || e.MultiplierUnits > M * V ||
            e.MaximumFeeRateUnits.Sign < 0 || e.MaximumFeeRateUnits >= V ||
            e.WalletFundingCapUnits.Sign <= 0 || e.WalletFundingCapUnits > M * BigInteger.Pow(10, 112) ||
            e.WalletUnits.Sign < 0 || e.WalletUnits > e.WalletFundingCapUnits ||
            e.MarginUnits.Sign < 0 || e.MarginUnits > e.WalletUnits || !e.ExistingLiabilityUnits.IsZero ||
            e.HistoricalFeeUnits.Sign < 0 || e.HistoricalCreditUnits.Sign < 0 || e.HistoricalDebitUnits.Sign < 0 ||
            e.CounterHighWater.Sign < 0 || e.CounterLimit.Sign <= 0 || e.CounterLimit.GetBitLength() > 256 ||
            e.RetainedEvidenceBytes.Sign < 0 || e.RetainedWorkUnits.Sign < 0 || e.RetainedOperations < 0)
            throw new ArgumentException("Envelope is outside the reviewed linear-USDT domain.");
        var division = m.Divide(e.Anchor.Quantity.Value, e.QuantityStepUnits);
        var steps = division.Quotient;
        if (!division.Remainder.IsZero || steps.Sign <= 0) throw new ArgumentException("Quantity is not step aligned.");
        if (steps > p.Limits.AllocationSteps) throw new CapacityExceededException("allocation-steps");
        if (steps + e.RetainedOperations + 1 > p.Limits.RecoveryOperations)
            throw new CapacityExceededException("recovery-operations");
        // One protected future administrative slot is modeled, not executable in this stage.
        var reservedOperations = m.Add(steps, 1);
        if (m.Add(e.CounterHighWater, reservedOperations) > e.CounterLimit)
            throw new CapacityExceededException("protected-counter-space");
        var x = m.Notional(e.MaximumPriceUnits, e.Anchor.Quantity.Value, e.MultiplierUnits).Value;
        var f = m.Fee(e.MaximumPriceUnits, e.Anchor.Quantity.Value, e.MultiplierUnits, e.MaximumFeeRateUnits).Value;
        var a = m.Ceiling(e.Anchor.Cost.Numerator, e.Anchor.Cost.Denominator);
        var g = m.Add(e.Anchor.Side == AllocationSide.Long ? x : a, steps);
        var d = m.Add(m.Add(e.Anchor.Side == AllocationSide.Long ? a : x, steps), f);
        var wallet = m.Add(e.WalletFundingCapUnits, g);
        var deficit = m.Add(e.ExistingLiabilityUnits, d);
        var funding = m.Add(m.Add(e.WalletFundingCapUnits, e.ExistingLiabilityUnits), m.Multiply(d, 2));
        var settlement = m.Add(e.ExistingLiabilityUnits, d);
        var transient = m.Add(m.Add(wallet, deficit), e.WalletFundingCapUnits);
        var journal = m.Add(m.Add(m.Add(e.MarginUnits, g), d), m.Add(funding, settlement));
        var economics = new EconomicCapacity(steps, x, f, g, d, wallet, deficit,
            m.Add(e.HistoricalFeeUnits, f), m.Add(e.HistoricalCreditUnits, g),
            m.Add(e.HistoricalDebitUnits, d), funding, settlement, transient, journal);
        var work = m.Add(e.RetainedWorkUnits, m.Multiply(m.Add(reservedOperations, 1), proof.WorkUnits));
        var evidence = m.Add(e.RetainedEvidenceBytes, m.Add(evidenceRequirement.BaseBytes,
            m.Multiply(reservedOperations, evidenceRequirement.OperationBytes)));
        if (work > p.Limits.LifetimeWorkUnits) throw new CapacityExceededException("lifetime-work");
        if (evidence > p.Limits.EvidenceBytes) throw new CapacityExceededException("evidence-bytes");
        var headroom = new ResourceRequirements(Math.Min(p.Limits.NumeratorBits, p.Limits.DenominatorBits) - proof.StateBits,
            Math.Min(p.Limits.IntegerBits, p.Limits.ProductBits) - proof.IntermediateBits, p.Limits.Operations - proof.Operations,
            p.Limits.GcdSteps - proof.GcdSteps, p.Limits.EstimatedBytes - proof.EstimatedBytes,
            p.Limits.WorkUnits - proof.WorkUnits, p.Limits.InputBytes - proof.InputBytes,
            p.Limits.OutputBytes - proof.OutputBytes);
        var certificate = new CapacityCertificate(p.Id, p.Version, p.Hash, e, economics, proof, headroom,
            CapacityOperationBudget.Sum(m.Usage, MultiplyCodecCost(p, evidenceRequirement.CertificateBytes, proof.StateBits + 1, 2)),
            reservedOperations, work, evidence, evidenceRequirement, "accepted-offline-v2", "");
        certificate = certificate with { Digest = certificate.Encode(budget, digest: false).Hash };
        _ = certificate.Encode(budget);
        return certificate;
    }
    private static ResourceRequirements MultiplyCodecCost(CapacityProfile p, long bytes, int bits, int count)
    {
        var cost = BoundedCanonical.Cost(bytes, bits, p.Limits);
        return cost with { Operations = cost.Operations * count, EstimatedBytes = checked(cost.EstimatedBytes * count),
            WorkUnits = checked(cost.WorkUnits * count) };
    }
}

public sealed class CapacityCertificateVerifier(ICapacityProfileRegistry registry) : ICapacityCertificateVerifier
{
    public CertificateValidation Verify(CapacityCertificate certificate, AdmissionEnvelope expected)
        => Verify(certificate, expected, null);
    internal CertificateValidation Verify(CapacityCertificate certificate, AdmissionEnvelope expected, CapacityOperationBudget? budget)
    {
        var p = registry.Find(certificate.ProfileId, certificate.ProfileVersion);
        if (p is null) return new(false, "unsupported-profile");
        if (!string.Equals(p.Hash, certificate.ProfileHash, StringComparison.Ordinal)) return new(false, "profile-hash");
        // Recompute every bound and digest. No trust in caller-provided requirements/headroom.
        // Preflight trusted facts BEFORE structural equality can scan long strings/components.
        var recomputed = new CapacityAdmissionEvaluator().Evaluate(p, expected, budget ?? new(p));
        if (!recomputed.Accepted) return new(false, "unsupported-expected-envelope");
        if (certificate.Envelope != expected) return new(false, "trusted-envelope-mismatch");
        return recomputed.Certificate == certificate
            ? new(true, "verified-offline-v2", p) : new(false, "certificate-mismatch");
    }
}
