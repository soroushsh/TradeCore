using System.Globalization;
using System.Numerics;
using System.Security.Cryptography;
using System.Text;

namespace TradeCore.Application.FinancialArithmetic.Capacity;

/// <summary>Caller-selected limits, never production defaults. Memory/work are conservative
/// logical model units, not CLR allocator or wall-clock guarantees.</summary>
public sealed record CapacityLimits(
    int IntegerBits, int NumeratorBits, int DenominatorBits, int ProductBits,
    long GcdSteps, long Operations, long EstimatedBytes, long InputBytes, long OutputBytes,
    long WorkUnits, long AllocationSteps, BigInteger LifetimeWorkUnits,
    BigInteger EvidenceBytes, long EvidenceBytesPerOperation, int AllocationSafetyFactor,
    int WorkSafetyFactor, int IdentifierBytes, long RecoveryOperations)
{
    // Common to every public arithmetic/profile construction path. This performs only
    // scalar/bit-length checks: primitive-only budgets need no profile codec or arena.
    internal void Validate()
    {
        if (IntegerBits <= 0 || NumeratorBits <= 0 || DenominatorBits <= 0 || ProductBits <= 0 ||
            NumeratorBits > IntegerBits || DenominatorBits > IntegerBits || ProductBits > IntegerBits ||
            GcdSteps <= 0 || Operations <= 0 || EstimatedBytes <= 0 || InputBytes <= 0 || OutputBytes <= 0 ||
            WorkUnits <= 0 || AllocationSteps <= 0 || LifetimeWorkUnits.Sign <= 0 || EvidenceBytes.Sign <= 0 ||
            EvidenceBytesPerOperation <= 0 || AllocationSafetyFactor <= 0 || WorkSafetyFactor <= 0 ||
            IdentifierBytes <= 0 || RecoveryOperations <= 0 || RecoveryOperations > int.MaxValue)
            throw new ArgumentException("Every resource limit must be explicit and internally consistent.");
        if (LifetimeWorkUnits.GetBitLength() > IntegerBits || EvidenceBytes.GetBitLength() > IntegerBits)
            throw new CapacityExceededException("profile-budget-bits");
    }
}

/// <summary>Immutable identity of both limits and their explicit calibration assumptions.
/// Retain every admitted version until its reservations are exhausted.</summary>
public sealed class CapacityProfile
{
    public const string Grammar = "linear-usdt-fixed-anchor-v1";
    public const string CostModel = "euclid-and-canonical-complete-v2";
    public string Id { get; }
    public int Version { get; }
    public int AdmissionAnchorBits { get; }
    public string CalibrationId { get; }
    public string Assumptions { get; }
    public CapacityLimits Limits { get; }
    public string Hash { get; }

    public CapacityProfile(string id, int version, int admissionAnchorBits, string calibrationId,
        string assumptions, CapacityLimits limits)
    {
        ArgumentNullException.ThrowIfNull(assumptions); ArgumentNullException.ThrowIfNull(limits);
        ArgumentNullException.ThrowIfNull(id); ArgumentNullException.ThrowIfNull(calibrationId);
        limits.Validate();
        if (id.Length > limits.IdentifierBytes || calibrationId.Length > limits.IdentifierBytes)
            throw new CapacityExceededException("identifier-bytes");
        if (version <= 0 || admissionAnchorBits <= 0 || assumptions.Length == 0)
            throw new ArgumentException("Explicit version, anchor bound and calibration assumptions are required.");
        if (admissionAnchorBits > limits.NumeratorBits || admissionAnchorBits > limits.DenominatorBits)
            throw new ArgumentException("Every resource limit must be explicit and internally consistent.");
        // Bound metadata before encoding or hashing. Profiles are trusted configuration, not wire DTOs.
        if (3L * assumptions.Length + (long)id.Length + calibrationId.Length + 1024L +
            limits.LifetimeWorkUnits.GetBitLength() + limits.EvidenceBytes.GetBitLength() > limits.InputBytes)
            throw new CapacityExceededException("profile-metadata");
        // This implementation deliberately uses checked Int64 trace counters. Reject unsupported models.
        _ = ResourceProof.ForBits(checked(2 * (checked(2 * admissionAnchorBits + 857)) + 2), limits);
        Id = id; Version = version; AdmissionAnchorBits = admissionAnchorBits;
        CalibrationId = calibrationId; Assumptions = assumptions; Limits = limits;
        var bits = Math.Max(64, Math.Max(CapacityEncoding.MagnitudeBits(limits.LifetimeWorkUnits), CapacityEncoding.MagnitudeBits(limits.EvidenceBytes)));
        var bytes = checked(4096L + id.Length + calibrationId.Length + 3L * assumptions.Length + 64L * BoundedCanonical.DecimalDigitsUpperBound(bits));
        ResourceProof.Fits(BoundedCanonical.Cost(bytes, bits + 1, limits), limits);
        BoundedCanonical.RequireId(id, limits); BoundedCanonical.RequireId(calibrationId, limits);
        if (assumptions.Any(char.IsControl)) throw new ArgumentException("Control characters are unsupported.");
        // Strict Unicode validation and all formatting/hashing occur AFTER the codec budget check.
        Hash = BoundedCanonical.Encode(limits, null, bytes, bits + 1, Fields, true).Hash;
    }

    internal object[] Fields() => [BoundedCanonical.Version, Grammar, CostModel, Id, Version, AdmissionAnchorBits,
        CalibrationId, Assumptions, Limits.IntegerBits, Limits.NumeratorBits, Limits.DenominatorBits,
        Limits.ProductBits, Limits.GcdSteps, Limits.Operations, Limits.EstimatedBytes, Limits.InputBytes,
        Limits.OutputBytes, Limits.WorkUnits, Limits.AllocationSteps, Limits.LifetimeWorkUnits,
        Limits.EvidenceBytes, Limits.EvidenceBytesPerOperation, Limits.AllocationSafetyFactor, Limits.WorkSafetyFactor,
        Limits.IdentifierBytes, Limits.RecoveryOperations];
}

/// <summary>A resource rejection returns no approximate financial result. No raw inputs are echoed.</summary>
public sealed class CapacityExceededException(string resource) : ArithmeticException("Exact capacity exhausted: " + resource)
{
    public string Resource { get; } = resource;
}

internal static class CapacityEncoding
{
    internal static void RequireId(string value)
    {
        ArgumentNullException.ThrowIfNull(value);
        if (value.Length == 0 || value.Any(c => !char.IsAsciiLetterOrDigit(c) && c is not ('.' or '_' or '-')))
            throw new ArgumentException("A nonempty ASCII identifier is required.");
    }
    // GetBitLength for negative powers of two differs; use magnitude without allocating Abs.
    internal static int MagnitudeBits(BigInteger value) => checked((int)(value.Sign < 0 ? (-value).GetBitLength() : value.GetBitLength()));
}

/// <summary>Append-only in-memory registry; no API removes or reinterprets an admitted profile.</summary>
public interface ICapacityProfileRegistry
{
    CapacityProfile? Find(string id, int version);
}

public sealed class CapacityProfileRegistry : ICapacityProfileRegistry
{
    private readonly IReadOnlyDictionary<(string, int), CapacityProfile> profiles;
    private readonly int maximumIdLength;
    public CapacityProfileRegistry(IEnumerable<CapacityProfile> profiles)
    {
        var copy = new Dictionary<(string, int), CapacityProfile>();
        foreach (var profile in profiles)
            if (!copy.TryAdd((profile.Id, profile.Version), profile))
                throw new ArgumentException("Duplicate immutable profile identity.");
        this.profiles = copy;
        maximumIdLength = copy.Count == 0 ? 0 : copy.Keys.Max(k => k.Item1.Length);
    }
    public CapacityProfile? Find(string id, int version) => id is null || id.Length > maximumIdLength ? null : profiles.GetValueOrDefault((id, version));
}
