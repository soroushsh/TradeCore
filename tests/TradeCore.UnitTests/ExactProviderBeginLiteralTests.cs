using System.Numerics;
using System.Reflection;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Infrastructure;
using Microsoft.EntityFrameworkCore.Storage;
using Npgsql.EntityFrameworkCore.PostgreSQL.Storage.Internal.Mapping;
using TradeCore.Application.FinancialArithmetic.Capacity;
using TradeCore.Infrastructure.Persistence.ExactNumerics;
using TradeCore.ProviderTests;

namespace TradeCore.UnitTests;

#pragma warning disable EF1001 // Verify the actual pinned provider's public dispatch surface.
public sealed class ExactProviderBeginLiteralTests
{
    private static ExactNumericPolicy Policy() => new(new CapacityProfile(
        "provider-followup", 31, 256, "offline-only", "Synthetic limits; no production allowance.",
        ExactProviderFixture.Policy().Profile.Limits), 4);

    // Independent oracle for the documented opening charge, not the implementation's helper.
    private static ResourceRequirements Opening(ExactNumericPolicy p) => new(0, 0, 1, 0,
        4096L * p.Profile.Limits.AllocationSafetyFactor, 4096L * p.Profile.Limits.WorkSafetyFactor, 0, 0);

    private static ExactProviderOperation Begin(ExactNumericPolicy p, CapacityOperationBudget b, bool direct)
        => direct ? ExactProviderOperation.Begin(p, b) : p.BeginOperation(b);

    private static Task Independent(Action action)
    {
        using (ExecutionContext.SuppressFlow())
            return Task.Factory.StartNew(action, CancellationToken.None, TaskCreationOptions.LongRunning, TaskScheduler.Default);
    }

    private static void Arrive(Barrier barrier) => Assert.True(barrier.SignalAndWait(TimeSpan.FromSeconds(30)));
    private static void Wait(ManualResetEventSlim signal) => Assert.True(signal.Wait(TimeSpan.FromSeconds(30)));

    [Theory]
    [InlineData(false)] [InlineData(true)]
    public async Task RepeatedRejectedBeginsCannotSpendTheActiveOwnersRemainingBudget(bool direct)
    {
        var p = Policy(); var b = new CapacityOperationBudget(p.Profile);
        using var owner = Begin(p, b, direct);
        // The original counterexample: only two opening charges remain for work.
        b.ChargeResources(new(0, 0, 0, 0, 0, p.Profile.Limits.WorkUnits - b.Usage.WorkUnits - 16384, 0, 0));
        var before = b.Usage;
        using var start = new Barrier(2);
        var contender = Independent(() => {
            Arrive(start);
            for (var i = 0; i < 64; i++)
            {
                Assert.Throws<InvalidOperationException>(() => Begin(p, b, direct));
                Assert.Equal(before, b.Usage); // Compare every counter, including failed retries.
            }
        });
        Arrive(start); await contender;
        Assert.Equal(before, b.Usage);
        Assert.Equal(BigInteger.One, p.Validate(BigInteger.One));
        Assert.Equal(before.Operations + 1, b.Usage.Operations);
    }

    [Theory]
    [InlineData(2, false)] [InlineData(8, false)] [InlineData(2, true)] [InlineData(8, true)]
    public async Task SimultaneousIndependentBeginsPublishOneOwnerAndOneReservation(int workers, bool direct)
    {
        var p = Policy(); var b = new CapacityOperationBudget(p.Profile);
        using var start = new Barrier(workers + 1);
        using var decided = new CountdownEvent(workers);
        using var release = new ManualResetEventSlim();
        var accepted = 0; var rejected = 0;
        var tasks = Enumerable.Range(0, workers).Select(_ => Independent(() => {
            ExactProviderOperation? owner = null;
            try
            {
                Arrive(start);
                try { owner = Begin(p, b, direct); Interlocked.Increment(ref accepted); }
                catch (InvalidOperationException) { Interlocked.Increment(ref rejected); }
            }
            finally
            {
                decided.Signal();
                try { Wait(release); } finally { owner?.Dispose(); }
            }
        })).ToArray();
        try
        {
            Arrive(start); Assert.True(decided.Wait(TimeSpan.FromSeconds(30)));
            Assert.Equal(1, accepted); Assert.Equal(workers - 1, rejected);
            Assert.Equal(Opening(p), b.Usage);
            // Winner is still held, so this rejection is independent of scheduling.
            var before = b.Usage;
            Assert.Throws<InvalidOperationException>(() => Begin(p, b, direct));
            Assert.Equal(before, b.Usage);
        }
        finally { release.Set(); await Task.WhenAll(tasks); }
        using var nextOwner = Begin(p, b, direct);
        var cost = Opening(p);
        Assert.Equal(cost with { Operations = 2, EstimatedBytes = 2 * cost.EstimatedBytes, WorkUnits = 2 * cost.WorkUnits }, b.Usage);
    }

    public static IEnumerable<object[]> OpeningBoundaries()
    {
        foreach (var resource in new[] { "memory", "work", "operations", "nodes" })
            foreach (var offset in new[] { -1, 0, 1 })
                yield return new object[] { resource, offset };
    }

    [Theory] [MemberData(nameof(OpeningBoundaries))]
    public void OpeningReservationHasExactBoundariesAndFailurePublishesNoOwner(string resource, int offset)
    {
        var original = Policy();
        // Separate operation and node ceilings so both failure paths are exercised.
        var limits = original.Profile.Limits with { WorkUnits = 100000000000000,
            AllocationSteps = resource == "operations" ? 30000000 : 1000000 };
        var p = new ExactNumericPolicy(new CapacityProfile("provider-begin-boundary", 31, 256,
            "offline-only", "Synthetic boundary only.", limits), 4);
        var b = new CapacityOperationBudget(p.Profile); var cost = Opening(p);
        b.ChargeResources(resource switch {
            "memory" => new(0, 0, 0, 0, limits.EstimatedBytes - cost.EstimatedBytes - offset, 0, 0, 0),
            "work" => new(0, 0, 0, 0, 0, limits.WorkUnits - cost.WorkUnits - offset, 0, 0),
            _ => new(0, 0, (resource == "nodes" ? limits.AllocationSteps : limits.Operations) - 1 - offset, 0, 0, 0, 0, 0)
        });
        var before = b.Usage;
        if (offset < 0)
        {
            Assert.Throws<CapacityExceededException>(() => p.BeginOperation(b)); Assert.Equal(before, b.Usage);
            Assert.Throws<CapacityExceededException>(() => ExactProviderOperation.Begin(p, b)); Assert.Equal(before, b.Usage);
            // A failed Begin installed neither an ambient operation nor an active owner.
            using var recovered = p.BeginOperation(new CapacityOperationBudget(p.Profile));
            Assert.Equal(Opening(p), recovered.Budget.Usage);
        }
        else
        {
            using var owner = p.BeginOperation(b);
            Assert.Equal(before with { Operations = before.Operations + 1,
                EstimatedBytes = before.EstimatedBytes + cost.EstimatedBytes,
                WorkUnits = before.WorkUnits + cost.WorkUnits }, b.Usage);
        }
    }

    [Fact]
    public void OpeningCounterOverflowDoesNotPublishOwnershipOrPartialCounters()
    {
        var p = Policy(); var b = new CapacityOperationBudget(p.Profile);
        b.ChargeResources(new(0, 0, 0, 0, 0, long.MaxValue, 0, 0)); var before = b.Usage;
        Assert.Throws<OverflowException>(() => p.BeginOperation(b)); Assert.Equal(before, b.Usage);
        Assert.Throws<OverflowException>(() => ExactProviderOperation.Begin(p, b)); Assert.Equal(before, b.Usage);
        using var recovered = p.BeginOperation(new CapacityOperationBudget(p.Profile));
        Assert.Equal(Opening(p), recovered.Budget.Usage);
    }

    [Fact]
    public async Task InheritedContextRejectsNestedBeginWithoutChargingEitherBudget()
    {
        var p = Policy(); var active = new CapacityOperationBudget(p.Profile); var other = new CapacityOperationBudget(p.Profile);
        using var owner = p.BeginOperation(active); var before = active.Usage; var untouched = other.Usage;
        await Task.Run(() => {
            Assert.Throws<InvalidOperationException>(() => p.BeginOperation(active));
            Assert.Throws<InvalidOperationException>(() => ExactProviderOperation.Begin(p, other));
            Assert.Equal(before, active.Usage); Assert.Equal(untouched, other.Usage);
            Assert.Equal(BigInteger.One, p.Validate(BigInteger.One)); // Shared continuations retain authority.
        });
        Assert.Equal(before.Operations + 1, active.Usage.Operations); Assert.Equal(untouched, other.Usage);
    }

    [Fact]
    public async Task IndependentBudgetsCanRemainActiveConcurrently()
    {
        var p = Policy(); var budgets = new[] { new CapacityOperationBudget(p.Profile), new CapacityOperationBudget(p.Profile) };
        using var ready = new Barrier(3); using var release = new ManualResetEventSlim();
        var tasks = budgets.Select(b => Independent(() => {
            using var owner = p.BeginOperation(b); Arrive(ready); Wait(release);
            Assert.Equal(BigInteger.One, p.Validate(BigInteger.One));
        })).ToArray();
        try
        {
            Arrive(ready);
            Assert.All(budgets, b => Assert.Equal(Opening(p), b.Usage));
            using var third = p.BeginOperation(new CapacityOperationBudget(p.Profile));
            Assert.Equal(Opening(p), third.Budget.Usage);
        }
        finally { release.Set(); await Task.WhenAll(tasks); }
        Assert.All(budgets, b => Assert.Equal(2, b.Usage.Operations));
    }

    [Fact]
    public async Task DisposingAnOldOwnerCannotReleaseItsSuccessor()
    {
        var p = Policy(); var b = new CapacityOperationBudget(p.Profile); var old = p.BeginOperation(b); old.Dispose();
        using var ready = new Barrier(2); using var release = new ManualResetEventSlim();
        var worker = Independent(() => { using var successor = p.BeginOperation(b); Arrive(ready); Wait(release); });
        try
        {
            Arrive(ready); var before = b.Usage; old.Dispose();
            Assert.Throws<InvalidOperationException>(() => p.BeginOperation(b)); Assert.Equal(before, b.Usage);
        }
        finally { release.Set(); await worker; }
        using var final = p.BeginOperation(b); Assert.Equal(3, b.Usage.Operations);
    }

    [Theory] [InlineData("null-policy")] [InlineData("null-budget")] [InlineData("profile")]
    public void InvalidBeginArgumentsDoNotChargeOrInstallAnOperation(string mode)
    {
        var p = Policy(); var b = new CapacityOperationBudget(p.Profile); var before = b.Usage;
        if (mode == "null-policy") Assert.Throws<ArgumentNullException>(() => ExactProviderOperation.Begin(null!, b));
        else if (mode == "null-budget") Assert.Throws<ArgumentNullException>(() => p.BeginOperation(null!));
        else Assert.Throws<InvalidOperationException>(() => ExactProviderFixture.Policy().BeginOperation(b));
        Assert.Equal(before, b.Usage);
        using var recovered = p.BeginOperation(b); Assert.Equal(Opening(p), b.Usage);
    }

    private static readonly Type[] Collections = [typeof(BigInteger[]), typeof(BigInteger?[]), typeof(List<BigInteger>), typeof(List<BigInteger?>)];

    public static IEnumerable<object[]> ArrayNullPaths()
    {
        foreach (var type in Collections)
            foreach (var path in new[] { "model", "provider" })
                foreach (var remaining in new[] { 3, 4, 5 })
                    yield return new object[] { type, path, remaining };
    }

    private static RelationalTypeMapping Mapping(ExactProbeContext db, Type collection)
        => db.GetService<IRelationalTypeMappingSource>().FindMapping(collection)!;
    private static string Null(RelationalTypeMapping m, string path)
        => path == "model" ? m.GenerateSqlLiteral(null) : m.GenerateProviderValueSqlLiteral(null);
    private static RelationalTypeMapping[] Clones(RelationalTypeMapping m)
        => [m, m.Clone(), m.WithStoreTypeAndSize("numeric[]", null), m.WithPrecisionAndScale(null, null)];

    [Theory] [MemberData(nameof(ArrayNullPaths))]
    public void EverySupportedArrayNullPathAndCloneUsesOneAtomicFourByteCharge(Type collection, string path, int remaining)
    {
        var p = Policy();
        using var db = new ExactProbeContext(new DbContextOptionsBuilder().UseNpgsql().Options, p);
        var mapping = Mapping(db, collection);
        foreach (var clone in Clones(mapping))
        {
            using var op = ExactProviderFixture.Operation(p);
            op.Budget.ChargeResources(new(0, 0, 0, 0, 0, 0, 0, p.Profile.Limits.OutputBytes - remaining));
            var before = op.Budget.Usage;
            if (remaining < 4)
            {
                Assert.Throws<CapacityExceededException>(() => Null(clone, path)); Assert.Equal(before, op.Budget.Usage);
            }
            else
            {
                Assert.Equal("NULL", Null(clone, path));
                // Codec(0,0,4): exact logical reservation, independently derived.
                Assert.Equal(before with { Operations = before.Operations + 1, OutputBytes = before.OutputBytes + 4,
                    EstimatedBytes = before.EstimatedBytes + 65664L * p.Profile.Limits.AllocationSafetyFactor,
                    WorkUnits = before.WorkUnits + 65664L * p.Profile.Limits.WorkSafetyFactor }, op.Budget.Usage);
            }
        }
    }

    [Theory]
    [InlineData(0)] [InlineData(1)] [InlineData(2)] [InlineData(3)]
    public void PinnedArrayMappingHasNoInheritedEmbeddedLiteralEntryPoint(int shape)
    {
        var p = Policy(); using var db = new ExactProbeContext(new DbContextOptionsBuilder().UseNpgsql().Options, p);
        foreach (var mapping in Clones(Mapping(db, Collections[shape])))
        {
            Assert.False(mapping is NpgsqlTypeMapping);
            Assert.Null(mapping.GetType().GetMethod("GenerateEmbeddedSqlLiteral"));
            Assert.Null(mapping.GetType().GetMethod("GenerateEmbeddedProviderValueSqlLiteral"));
            var methods = mapping.GetType().GetMethods(BindingFlags.Public | BindingFlags.Instance)
                .Where(m => m.Name.Contains("SqlLiteral", StringComparison.Ordinal)).Select(m => m.Name).Distinct().Order().ToArray();
            Assert.Equal(new[] { "GenerateProviderValueSqlLiteral", "GenerateSqlLiteral" }, methods);
        }
    }

    [Theory] [InlineData(0)] [InlineData(1)] [InlineData(2)] [InlineData(3)]
    public void ArrayNullPathsRejectMissingAndDisposedScopesWithoutChangingCounters(int shape)
    {
        var p = Policy(); using var db = new ExactProbeContext(new DbContextOptionsBuilder().UseNpgsql().Options, p);
        var b = new CapacityOperationBudget(p.Profile); var initial = b.Usage;
        var clones = Clones(Mapping(db, Collections[shape]));
        foreach (var mapping in clones)
        {
            Assert.Throws<InvalidOperationException>(() => Null(mapping, "model"));
            Assert.Throws<InvalidOperationException>(() => Null(mapping, "provider"));
        }
        Assert.Equal(initial, b.Usage);
        using (p.BeginOperation(b)) Assert.Equal("NULL", Null(clones[0], "model"));
        var after = b.Usage;
        foreach (var mapping in clones)
        {
            Assert.Throws<InvalidOperationException>(() => Null(mapping, "model"));
            Assert.Throws<InvalidOperationException>(() => Null(mapping, "provider"));
        }
        Assert.Equal(after, b.Usage);
    }
}
#pragma warning restore EF1001
