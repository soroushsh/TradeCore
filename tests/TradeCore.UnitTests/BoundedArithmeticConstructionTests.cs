using System.Numerics;
using TradeCore.Application.FinancialArithmetic.Capacity;
using Xunit.Abstractions;

namespace TradeCore.UnitTests;

public class BoundedArithmeticConstructionTests(ITestOutputHelper output)
{
    [Fact]
    public void BothPublicOverloadsRejectMissingConfiguration()
    {
        Assert.Throws<ArgumentNullException>(() => new BoundedArithmetic((CapacityLimits)null!));
        Assert.Throws<ArgumentNullException>(() => new BoundedArithmetic((CapacityProfile)null!));
    }

    [Theory]
    [InlineData("integer")]
    [InlineData("numerator")]
    [InlineData("denominator")]
    [InlineData("product")]
    [InlineData("gcd")]
    [InlineData("operations")]
    [InlineData("bytes")]
    [InlineData("input")]
    [InlineData("output")]
    [InlineData("work")]
    [InlineData("steps")]
    [InlineData("lifetime")]
    [InlineData("evidence")]
    [InlineData("record")]
    [InlineData("allocation-factor")]
    [InlineData("work-factor")]
    [InlineData("identifier")]
    [InlineData("recovery")]
    public void EveryExplicitLimitRejectsZeroAndNegativeValues(string field)
    {
        foreach (var value in new[] { 0, -1 })
        {
            var l = CapacityTestData.Limits;
            l = field switch {
                "integer" => l with { IntegerBits = value },
                "numerator" => l with { NumeratorBits = value },
                "denominator" => l with { DenominatorBits = value },
                "product" => l with { ProductBits = value },
                "gcd" => l with { GcdSteps = value },
                "operations" => l with { Operations = value },
                "bytes" => l with { EstimatedBytes = value },
                "input" => l with { InputBytes = value },
                "output" => l with { OutputBytes = value },
                "work" => l with { WorkUnits = value },
                "steps" => l with { AllocationSteps = value },
                "lifetime" => l with { LifetimeWorkUnits = value },
                "evidence" => l with { EvidenceBytes = value },
                "record" => l with { EvidenceBytesPerOperation = value },
                "allocation-factor" => l with { AllocationSafetyFactor = value },
                "work-factor" => l with { WorkSafetyFactor = value },
                "identifier" => l with { IdentifierBytes = value },
                "recovery" => l with { RecoveryOperations = value },
                _ => throw new ArgumentException("Unknown test field.")
            };
            Assert.Throws<ArgumentException>(() => new BoundedArithmetic(l));
            Assert.Throws<ArgumentException>(() => CapacityTestData.Profile(limits: l));
        }
    }

    [Theory]
    [InlineData("numerator")]
    [InlineData("denominator")]
    [InlineData("product")]
    [InlineData("recovery")]
    public void InconsistentLimitsAreRejectedDirectly(string field)
    {
        var l = CapacityTestData.Limits;
        l = field switch {
            "numerator" => l with { NumeratorBits = l.IntegerBits + 1 },
            "denominator" => l with { DenominatorBits = l.IntegerBits + 1 },
            "product" => l with { ProductBits = l.IntegerBits + 1 },
            _ => l with { RecoveryOperations = (long)int.MaxValue + 1 }
        };
        Assert.Throws<ArgumentException>(() => new BoundedArithmetic(l));
    }

    [Theory]
    [InlineData(false)]
    [InlineData(true)]
    public void OversizedAggregateLimitsRejectBeforeArithmetic(bool evidence)
    {
        var l = MinimumLimits;
        l = evidence ? l with { EvidenceBytes = 2 } : l with { LifetimeWorkUnits = 2 };
        var error = Assert.Throws<CapacityExceededException>(() => new BoundedArithmetic(l));
        Assert.Equal("profile-budget-bits", error.Resource);
    }

    [Theory]
    [InlineData(0, 2)]
    [InlineData(2, 0)]
    [InlineData(-1, 2)]
    [InlineData(2, -1)]
    [InlineData(0, 0)]
    [InlineData(-1, -1)]
    public void Audited4096BitGcdRejectsInvalidWeightsAtConstruction(int allocationFactor, int workFactor)
    {
        var (a, b) = Fibonacci4096(); // caller-owned operands excluded from the measurement
        var l = CapacityTestData.Limits with { EstimatedBytes = 4096, WorkUnits = 4096,
            AllocationSafetyFactor = allocationFactor, WorkSafetyFactor = workFactor };
        BoundedArithmetic? constructed = null; Exception? failure = null;
        var before = GC.GetAllocatedBytesForCurrentThread();
        try { constructed = new(l); _ = constructed.Gcd(a, b); }
        catch (Exception e) { failure = e; }
        var allocated = GC.GetAllocatedBytesForCurrentThread() - before;
        Assert.IsType<ArgumentException>(failure);
        Assert.Null(constructed); // no arithmetic context or trace was constructed
        Assert.InRange(allocated, 0, 65_536); // diagnostic rejection allocation, not a 4KB physical guarantee
        output.WriteLine($"F1_REJECTION,factors={allocationFactor}/{workFactor},budget=4096,allocated={allocated},constructed=false,historical_invalid_gcd_allocation=2182472");
    }

    [Fact]
    public void ValidWeightsRejectAdversarialGcdBeforeFirstRemainderOrTrace()
    {
        var (a, b) = Fibonacci4096();
        var m = new BoundedArithmetic(CapacityTestData.Limits with { EstimatedBytes = 4096, WorkUnits = 4096 });
        var before = GC.GetAllocatedBytesForCurrentThread();
        var error = Assert.Throws<CapacityExceededException>(() => m.Gcd(a, b));
        var allocated = GC.GetAllocatedBytesForCurrentThread() - before;
        Assert.Equal("estimated-bytes", error.Resource);
        Assert.Empty(m.Trace); Assert.Equal(0, m.Usage.Operations); Assert.Equal(0, m.Usage.GcdSteps);
        Assert.Equal(0, m.Usage.EstimatedBytes); Assert.Equal(0, m.Usage.WorkUnits);
        output.WriteLine($"F1_VALID_WEIGHT_GCD,budget=4096,allocated={allocated},charged=0,gcd_steps=0");
    }

    private static CapacityLimits MinimumLimits => new(1, 1, 1, 1, 1, 1, 256, 1, 1, 1, 1,
        BigInteger.One, BigInteger.One, 1, 1, 1, 1, 1);

    [Fact]
    public void MinimumPrimitiveBudgetsNeedNoProfileHashOrWholeOperationArena()
    {
        var m = new BoundedArithmetic(MinimumLimits);
        Assert.Equal(BigInteger.Zero, m.Add(0, 0));
        Assert.Equal(256, m.Usage.EstimatedBytes); Assert.Equal(1, m.Usage.WorkUnits);
        Assert.Single(m.Trace);
        Assert.Throws<CapacityExceededException>(() => m.Add(0, 0));
        Assert.Single(m.Trace);
        // A positive budget too small for a node is valid configuration, then rejects work.
        var tiny = new BoundedArithmetic(MinimumLimits with { EstimatedBytes = 1 });
        Assert.Throws<CapacityExceededException>(() => tiny.Add(0, 0)); Assert.Empty(tiny.Trace);
    }

    [Theory]
    [InlineData(-1)]
    [InlineData(0)]
    [InlineData(1)]
    public void ExactPositivePrimitiveResourceBoundariesRemainEnforced(int offset)
    {
        // Add(1,0): independently specified 1-bit node = 288 bytes, 2 work units, 1 operation.
        foreach (var resource in new[] { "bytes", "work" })
        {
            var limits = MinimumLimits with { EstimatedBytes = 288, WorkUnits = 2 };
            limits = resource == "bytes" ? limits with { EstimatedBytes = 288 + offset }
                : limits with { WorkUnits = 2 + offset };
            var m = new BoundedArithmetic(limits);
            if (offset < 0)
            {
                Assert.Throws<CapacityExceededException>(() => m.Add(1, 0));
                Assert.Empty(m.Trace); Assert.Equal(0, m.Usage.Operations);
            }
            else
            {
                Assert.Equal(BigInteger.One, m.Add(1, 0)); Assert.Single(m.Trace);
                Assert.Equal(288, m.Usage.EstimatedBytes); Assert.Equal(2, m.Usage.WorkUnits);
            }
        }
    }

    private static (BigInteger, BigInteger) Fibonacci4096()
    {
        BigInteger a = 1, b = 1;
        while (b.GetBitLength() < 4096) (a, b) = (b, a + b);
        return (a, b);
    }
}
