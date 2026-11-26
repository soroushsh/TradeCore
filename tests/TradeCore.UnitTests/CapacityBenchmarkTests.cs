using System.Diagnostics;
using System.Globalization;
using System.Numerics;
using TradeCore.Application.FinancialArithmetic;
using TradeCore.Application.FinancialArithmetic.Capacity;
using Xunit.Abstractions;

namespace TradeCore.UnitTests;

/// <summary>Reproducible diagnostic benchmarks with warmup and seven sequential same-process
/// observations; statistical independence is not established.
/// No timing assertions, packages, production tuning or financial floating-point arithmetic.</summary>
[Collection("Capacity benchmarks")]
public class CapacityBenchmarkTests(ITestOutputHelper output)
{
    [Theory]
    [InlineData(32)]
    [InlineData(256)]
    [InlineData(512)]
    [InlineData(1024)]
    [InlineData(2048)]
    [InlineData(4096)]
    public void ReproducibleResourceSamples(int bits)
    {
        var profile = CapacityTestData.Profile(k: bits, limits: CapacityTestData.Limits with {
            IntegerBits = 65536, NumeratorBits = 65536, DenominatorBits = 65536, ProductBits = 65536 });
        var n = (BigInteger.One << bits) - 17;
        var d = (BigInteger.One << (bits - 1)) - 1;
        BigInteger f0 = 1, f1 = 1;
        while (f1.GetBitLength() < bits) (f0, f1) = (f1, f0 + f1);
        output.WriteLine($"ENV runtime={Environment.Version} os={Environment.OSVersion.Platform} arch={System.Runtime.InteropServices.RuntimeInformation.ProcessArchitecture} timerFrequency={Stopwatch.Frequency} samples=7 warmup=2 grammar={CapacityProfile.Grammar}");
        Measure("rational", bits, () => {
            var m = new BoundedArithmetic(profile);
            var a = m.Normalize(n, d); var b = m.Normalize(d, n);
            var r = m.Subtract(m.Add(a, b), m.Multiply(a, b));
            Assert.Equal(new Rational(n, d) + new Rational(d, n) - new Rational(1), r);
            return m.Usage;
        });
        Measure("fibonacci-gcd", bits, () => {
            var m = new BoundedArithmetic(profile); Assert.Equal(BigInteger.One, m.Gcd(f0, f1)); return m.Usage;
        });
        foreach (var side in new[] { AllocationSide.Long, AllocationSide.Short })
            Measure("partials-rebase-close-" + side, bits, () => {
                var m = new BoundedArithmetic(profile);
                var a = m.Normalize(n, n - 2);
                var accrued = m.Subtract(m.Multiply(a, new Rational((int)side)), new Rational(1));
                var anchor = new MeteredAnchor(side, new(64), a, accrued);
                m.Validate(anchor);
                for (var i = 1; i <= 16; i++)
                {
                    var allocation = m.Evaluate(anchor, new(i), new(i * n));
                    var residual = m.Decompose(allocation.Gross);
                    Assert.Equal(allocation.Gross, new Rational(residual.Posted.Value) + residual.Residual);
                }
                var next = m.Rebase(anchor, new(16), new(16 * n), new(16), new(n));
                var final = m.Evaluate(next, next.Quantity, new(64 * n));
                Assert.Equal(BigInteger.One, final.Gross.Denominator);
                Assert.Equal(default, m.Decompose(final.Gross).Residual);
                return m.Usage;
            });
    }

    private void Measure(string name, int bits, Func<ResourceRequirements> run)
    {
        for (var i = 0; i < 2; i++) _ = run();
        var elapsed = new long[7]; var allocated = new long[7]; ResourceRequirements usage = null!;
        for (var i = 0; i < elapsed.Length; i++)
        {
            var bytes = GC.GetAllocatedBytesForCurrentThread(); var start = Stopwatch.GetTimestamp();
            usage = run();
            elapsed[i] = Stopwatch.GetTimestamp() - start;
            allocated[i] = GC.GetAllocatedBytesForCurrentThread() - bytes;
        }
        Array.Sort(elapsed); Array.Sort(allocated);
        // Integer microseconds; timings are observations, never financial operands.
        long Micros(long ticks) => checked(ticks * 1_000_000 / Stopwatch.Frequency);
        output.WriteLine(string.Create(CultureInfo.InvariantCulture,
            $"BENCH,{bits},{name},{Micros(elapsed[0])},{Micros(elapsed[3])},{Micros(elapsed[6])},{allocated[0]},{allocated[3]},{allocated[6]},{usage.Operations},{usage.GcdSteps},{usage.EstimatedBytes},{usage.WorkUnits}"));
    }
}

[CollectionDefinition("Capacity benchmarks", DisableParallelization = true)]
public sealed class CapacityBenchmarkCollection;
