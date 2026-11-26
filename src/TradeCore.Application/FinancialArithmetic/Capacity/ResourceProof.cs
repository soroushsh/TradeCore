using System.Numerics;

namespace TradeCore.Application.FinancialArithmetic.Capacity;

/// <summary>Deterministic upper requirements for the supported straight-line grammar.
/// Not measurements, PostgreSQL reservations or physical preallocation.</summary>
public sealed record ResourceRequirements(int StateBits, int IntermediateBits, long Operations,
    long GcdSteps, long EstimatedBytes, long WorkUnits, long InputBytes, long OutputBytes)
{
    internal object[] Fields() => [StateBits, IntermediateBits, Operations,
        GcdSteps, EstimatedBytes, WorkUnits, InputBytes, OutputBytes];
}

internal static class ResourceProof
{
    // Complete graph allowance: <=24 normalizations, <=512 other primitive/marker nodes,
    // including checkpoint validation before consumption.
    // Euclid takes <=2*b+1 remainder steps: in every two steps magnitude at least halves.
    internal static ResourceRequirements ForBits(int b, CapacityLimits limits)
    {
        checked
        {
            var gcd = 24L * (2L * b + 1);
            var operations = 512L + gcd + 24L * 3; // normalize marker + two exact divisions
            var bytes = operations * NodeBytes(b, limits.AllocationSafetyFactor);
            var work = operations * NodeWork(b, limits.WorkSafetyFactor);
            // Decimal digit count <= binary bit count; canonical component strings include sign.
            return new(b, b, operations, gcd, bytes, work, 4096L + 64L * (b + 2L), 8192L + 96L * (b + 2L));
        }
    }
    internal static long NodeBytes(int bits, int factor) => checked((256L + 32L * ((bits + 7L) / 8)) * factor);
    internal static long NodeWork(int bits, int factor) => checked((1L + (long)bits * bits) * factor);
    internal static (ResourceRequirements Proof, EvidenceRequirements Evidence) Complete(CapacityProfile p, AdmissionEnvelope e)
    {
        var h = checked(2 * p.AdmissionAnchorBits + 857);
        var s = Math.Max(h, 256);
        foreach (var value in new[] { e.HistoricalFeeUnits, e.HistoricalCreditUnits, e.HistoricalDebitUnits,
                     e.RetainedEvidenceBytes, e.RetainedWorkUnits })
            s = Math.Max(s, checked((int)value.GetBitLength() + 3));
        var w = checked(2 * s + 2);
        var numeric = ForBits(w, p.Limits) with { StateBits = s };
        var evidence = EvidenceRequirements.Derive(p, e, s);
        var codec = BoundedCanonical.Cost(Math.Max(evidence.OperationBytes, evidence.CertificateBytes), s + 1, p.Limits);
        // At most 16 codec passes across admission+verification, request/receipt/checkpoint,
        // rebase certificate and response; bounded index allowance covers <=64 AVL levels.
        var total = numeric with { Operations = checked(numeric.Operations + 32),
            EstimatedBytes = checked(numeric.EstimatedBytes + 16 * codec.EstimatedBytes + IndexCost(p).EstimatedBytes),
            WorkUnits = checked(numeric.WorkUnits + 16 * codec.WorkUnits + IndexCost(p).WorkUnits),
            InputBytes = checked(4096L + 64L * (w + 2L) + e.ScopeId.Length + p.Limits.IdentifierBytes),
            OutputBytes = Math.Max(evidence.OperationBytes, evidence.CertificateBytes) };
        return (total, evidence);
    }
    internal static ResourceRequirements IndexCost(CapacityProfile p) => new(0, 0, 1, 0,
        checked((65536L + 128L * p.Limits.IdentifierBytes) * p.Limits.AllocationSafetyFactor),
        checked((65536L + 512L * p.Limits.IdentifierBytes) * p.Limits.WorkSafetyFactor), 0, 0);
    internal static void Fits(ResourceRequirements r, CapacityLimits l)
    {
        if (r.IntermediateBits > l.IntegerBits) throw new CapacityExceededException("integer-bits");
        if (r.IntermediateBits > l.ProductBits) throw new CapacityExceededException("product-bits");
        if (r.StateBits > l.NumeratorBits) throw new CapacityExceededException("numerator-bits");
        if (r.StateBits > l.DenominatorBits) throw new CapacityExceededException("denominator-bits");
        if (r.Operations > l.Operations) throw new CapacityExceededException("operations");
        if (r.GcdSteps > l.GcdSteps) throw new CapacityExceededException("gcd-steps");
        if (r.EstimatedBytes > l.EstimatedBytes) throw new CapacityExceededException("estimated-bytes");
        if (r.WorkUnits > l.WorkUnits) throw new CapacityExceededException("work-units");
        if (r.InputBytes > l.InputBytes) throw new CapacityExceededException("input-bytes");
        if (r.OutputBytes > l.OutputBytes) throw new CapacityExceededException("output-bytes");
    }
}
