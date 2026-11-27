using TradeCore.Application.FinancialArithmetic.Capacity;

namespace TradeCore.Infrastructure.Persistence.ExactNumerics;

/// <summary>Versioned conservative logical reservations, not a CLR allocator/latency promise.
/// Native NUMERIC decode is prepaid for PostgreSQL's full integral range, not trusted row data.
/// Socket buffers, server execution, JIT/model compilation and native memory remain framework
/// owned and require deployment calibration; no production close certificate is implied.</summary>
internal static class ExactProviderCosts
{
    // NUMERIC's maximum integral decimal digits=131072. 332193/100000 > log2(10).
    internal const int NativeReceiveBits = 435_413;

    internal static ResourceRequirements Component(int bits, CapacityLimits limits)
        => new(0, 0, 1, 0, checked((512L + 4L * bits) * limits.AllocationSafetyFactor),
            checked((512L + 4L * bits) * limits.WorkSafetyFactor), 0, 0);

    internal static ResourceRequirements Codec(int bits, long input, long output, CapacityLimits limits)
        => new(0, 0, 1, 0,
            checked((65536L + 32L * (input + output) + (long)bits * bits / 2) * limits.AllocationSafetyFactor),
            checked((65536L + 32L * (input + output) + (long)bits * bits) * limits.WorkSafetyFactor), input, output);

    internal static ResourceRequirements Native(int bits, CapacityLimits limits)
        => new(0, 0, 1, 0,
            checked((65536L + 32L * bits + (long)bits * bits / 2) * limits.AllocationSafetyFactor),
            checked((65536L + 32L * bits + (long)bits * bits) * limits.WorkSafetyFactor),
            // NUMERIC transports base-10000 digits (two bytes each), not base-256 limbs.
            checked(16L + 2L * ((BoundedCanonical.DecimalDigitsUpperBound(bits) + 3L) / 4)), 0);

    internal static ResourceRequirements Normalize(int bits, CapacityLimits limits)
    {
        var gcd = checked(2L * bits + 1);
        var nodes = checked(gcd + 16);
        return new(0, 0, nodes, gcd,
            checked(nodes * (256L + 32L * ((bits + 7L) / 8)) * limits.AllocationSafetyFactor),
            checked(nodes * (1L + (long)bits * bits) * limits.WorkSafetyFactor), 0, 0);
    }
}
