using System.Runtime.CompilerServices;
using TradeCore.Application.FinancialArithmetic.Capacity;

[assembly: InternalsVisibleTo("TradeCore.UnitTests")]

namespace TradeCore.Application.FinancialArithmetic.Reservations;

/// <summary>Mission-specific logical ceilings, not production calibration or physical memory guarantees.
/// Callers may only tighten them. Peaks and cumulative byte visits are independent dimensions.</summary>
public sealed record OwnedRecoveryLimits(
    long WorkUnits, long InputBytes, long ComparedBytes, long CopiedBytes, long TemporaryBytes,
    int Events, int Receipts, int Effects, int ProfileCandidates, int OracleCalls, int OracleRecords,
    int IdentifierBytes, int CanonicalBytes, int IntegerBits, int FinalRecords)
{
    public static OwnedRecoveryLimits Maximum { get; } = new(
        1L << 50, 1L << 50, 1L << 44, 1L << 34, 1L << 34,
        64, 64, 64, 8, 1, 64, 128, 1 << 20, 4096, 1);

    internal void Validate()
    {
        var m = Maximum;
        if (WorkUnits < 0 || WorkUnits > m.WorkUnits || InputBytes < 0 || InputBytes > m.InputBytes ||
            ComparedBytes < 0 || ComparedBytes > m.ComparedBytes || CopiedBytes < 0 || CopiedBytes > m.CopiedBytes ||
            TemporaryBytes < 0 || TemporaryBytes > m.TemporaryBytes ||
            Events < 0 || Events > m.Events || Receipts < 0 || Receipts > m.Receipts ||
            Effects < 0 || Effects > m.Effects || ProfileCandidates < 0 || ProfileCandidates > m.ProfileCandidates ||
            OracleCalls < 0 || OracleCalls > m.OracleCalls || OracleRecords < 0 || OracleRecords > m.OracleRecords ||
            IdentifierBytes < 0 || IdentifierBytes > m.IdentifierBytes ||
            CanonicalBytes < 0 || CanonicalBytes > m.CanonicalBytes ||
            IntegerBits < 1 || IntegerBits > m.IntegerBits || FinalRecords < 0 || FinalRecords > m.FinalRecords)
            throw new ArgumentException("Unsupported owned recovery limits.");
    }
}

public readonly record struct OwnedRecoveryUsage(long WorkUnits = 0, long InputBytes = 0, long ComparedBytes = 0,
    long CopiedBytes = 0, long TemporaryBytes = 0, long PeakTemporaryBytes = 0,
    long Events = 0, long Receipts = 0, long Effects = 0, long ProfileCandidates = 0,
    long OracleCalls = 0, long OracleRecords = 0, long FinalRecords = 0);

/// <summary>Isolated per invocation; never returned. Charges are conservative byte-visit reservations.
/// An unsuccessful transition changes no counters. All temporary arenas remain reserved until return,
/// providing a conservative simultaneous-live upper bound without pretending to measure the CLR.</summary>
internal sealed class OwnedRecoveryBudget(OwnedRecoveryLimits limits)
{
    internal OwnedRecoveryUsage Usage { get; private set; } = new();
    internal OwnedRecoveryLimits Limits { get; } = limits;

    internal void Charge(long work = 0, long input = 0, long compared = 0, long copied = 0,
        long temporary = 0, long events = 0, long receipts = 0, long effects = 0,
        long profiles = 0, long calls = 0, long records = 0, long final = 0)
    {
        if (work < 0 || input < 0 || compared < 0 || copied < 0 || temporary < 0 ||
            events < 0 || receipts < 0 || effects < 0 || profiles < 0 || calls < 0 || records < 0 || final < 0)
            throw new ArgumentOutOfRangeException(nameof(work));
        checked
        {
            var u = Usage;
            var live = u.TemporaryBytes + temporary;
            var n = new OwnedRecoveryUsage(u.WorkUnits + work, u.InputBytes + input, u.ComparedBytes + compared,
                u.CopiedBytes + copied, live, Math.Max(u.PeakTemporaryBytes, live),
                u.Events + events, u.Receipts + receipts, u.Effects + effects,
                u.ProfileCandidates + profiles, u.OracleCalls + calls, u.OracleRecords + records, u.FinalRecords + final);
            if (n.WorkUnits > Limits.WorkUnits || n.InputBytes > Limits.InputBytes ||
                n.ComparedBytes > Limits.ComparedBytes || n.CopiedBytes > Limits.CopiedBytes ||
                n.PeakTemporaryBytes > Limits.TemporaryBytes || n.Events > Limits.Events ||
                n.Receipts > Limits.Receipts || n.Effects > Limits.Effects ||
                n.ProfileCandidates > Limits.ProfileCandidates || n.OracleCalls > Limits.OracleCalls ||
                n.OracleRecords > Limits.OracleRecords || n.FinalRecords > Limits.FinalRecords)
                throw new CapacityExceededException("owned-recovery-budget");
            Usage = n;
        }
    }

    // Existing numeric/codec logical models bound primitive work and scratch. Count every modeled
    // byte visit conservatively as at most one per primitive work unit, in addition to materialized bytes.
    internal void Native(ResourceRequirements r) => Charge(
        work: checked(257 + r.WorkUnits), input: checked(256 + r.WorkUnits + r.EstimatedBytes),
        compared: r.WorkUnits, copied: checked(256 + r.EstimatedBytes), temporary: checked(256 + r.EstimatedBytes));

    internal void Visit(long leaves) => Charge(work: checked(1 + leaves),
        copied: checked(256 * leaves), temporary: checked(256 * leaves));

    internal void Bytes(long bytes) => Charge(work: checked(1 + bytes), input: bytes);
    internal void Compare(long bytes) => Charge(work: checked(1 + bytes), input: bytes, compared: bytes);
    internal void Copy(long bytes) => Charge(work: checked(1 + bytes), input: bytes, copied: bytes, temporary: bytes);
}
