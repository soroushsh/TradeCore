using System.Diagnostics;
using System.Globalization;
using System.Numerics;
using Xunit.Abstractions;

namespace TradeCore.UnitTests;

[Collection("Capacity benchmarks")]
public class CapacityPathBenchmarkTests(ITestOutputHelper output)
{
    [Theory]
    [InlineData("realistic", 512)]
    [InlineData("realistic", 513)]
    [InlineData("adversarial", 256)]
    [InlineData("adversarial", 512)]
    [InlineData("adversarial", 1024)]
    [InlineData("adversarial", 2048)]
    [InlineData("adversarial", 4096)]
    [InlineData("adversarial", 4095)]
    public void FullPathAllocationAndTiming(string kind, int bits)
    {
        for (var i = 0; i < 2; i++) _ = CapacityPathWorkload.Run(kind, bits);
        var times = new long[9]; var allocations = new long[9]; CapacityPathWorkload.Result result = null!;
        for (var i = 0; i < times.Length; i++)
        {
            var startBytes = GC.GetAllocatedBytesForCurrentThread(); var start = Stopwatch.GetTimestamp();
            result = CapacityPathWorkload.Run(kind, bits);
            times[i] = Stopwatch.GetTimestamp() - start;
            allocations[i] = GC.GetAllocatedBytesForCurrentThread() - startBytes;
            Assert.True(allocations[i] <= result.EstimatedBytes);
            output.WriteLine(string.Create(CultureInfo.InvariantCulture,
                $"SAMPLE,{kind},{bits},{i + 1},{times[i]},{allocations[i]}"));
        }
        Array.Sort(times); Array.Sort(allocations);
        var variance = Variance(times); var allocationVariance = Variance(allocations);
        long Us(long ticks) => checked(ticks * 1_000_000 / Stopwatch.Frequency);
        output.WriteLine(string.Create(CultureInfo.InvariantCulture,
            $"PATH,{kind},{bits},9,{Us(times[0])},{Us(times[4])},{Us(times[8])},{variance},{allocations[0]},{allocations[4]},{allocations[8]},{allocationVariance},{result.EstimatedBytes},{result.WorkUnits},{result.ActualEvidenceBytes}"));
        output.WriteLine($"ENV runtime={Environment.Version} arch={System.Runtime.InteropServices.RuntimeInformation.ProcessArchitecture} frequency={Stopwatch.Frequency} warmup=2 samples=9; sequential same-process observations; live-managed-heap-peak=unmeasured; isolated harness reports OS lifetime working-set high-water only.");
    }

    // Floor only once, after exact population variance; no truncated intermediate mean.
    private static BigInteger Variance(long[] values)
    {
        var n = new BigInteger(values.Length);
        var sum = values.Aggregate(BigInteger.Zero, (s, x) => s + x);
        return values.Aggregate(BigInteger.Zero, (s, x) => s + BigInteger.Pow(n * x - sum, 2)) / BigInteger.Pow(n, 3);
    }
}
