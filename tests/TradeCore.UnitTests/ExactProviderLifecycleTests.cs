using System.Numerics;
using System.Reflection;
using TradeCore.Application.FinancialArithmetic.Capacity;
using TradeCore.Infrastructure.Persistence.ExactNumerics;
using TradeCore.ProviderTests;

namespace TradeCore.UnitTests;

/// <summary>Read-only reflection observes the actual ambient slot and authority in each
/// caller's ExecutionContext. No test repairs state by writing private fields.</summary>
public sealed class ExactProviderLifecycleTests
{
    private static ExactNumericPolicy Policy() => new(new CapacityProfile(
        "provider-lifecycle", 32, 256, "offline-only", "Explicit lifecycle test limits; no production allowance.",
        ExactProviderFixture.Policy().Profile.Limits), 4);

    private static readonly Type OperationType = typeof(ExactProviderOperation);
    private static readonly AsyncLocal<ExactProviderOperation?> Ambient =
        (AsyncLocal<ExactProviderOperation?>)OperationType.GetField("Ambient", BindingFlags.NonPublic | BindingFlags.Static)!.GetValue(null)!;
    private static readonly FieldInfo AuthorityField = OperationType.GetField("authority", BindingFlags.NonPublic | BindingFlags.Instance)!;
    private static readonly FieldInfo DisposedField = OperationType.GetField("disposed", BindingFlags.NonPublic | BindingFlags.Instance)!;
    private static readonly PropertyInfo CurrentProperty = OperationType.GetProperty("Current", BindingFlags.NonPublic | BindingFlags.Static)!;

    private sealed record State(ExactProviderOperation? Ambient, bool Disposed, bool Active,
        object Authority, ResourceRequirements Usage);

    // Must be synchronous: moving observation into an async helper would observe a
    // different context and could conceal the parent/child cleanup defect.
    private static State Read(ExactProviderOperation operation)
    {
        var authority = AuthorityField.GetValue(operation)!;
        var type = authority.GetType();
        var gate = type.GetField("Gate", BindingFlags.NonPublic | BindingFlags.Instance)!.GetValue(authority)!;
        lock (gate)
            return new(Ambient.Value, (bool)DisposedField.GetValue(operation)!,
                (bool)type.GetField("Active", BindingFlags.NonPublic | BindingFlags.Instance)!.GetValue(authority)!,
                authority, operation.Budget.Usage);
    }

    private static void AssertLive(ExactProviderOperation operation)
    {
        var state = Read(operation);
        Assert.Same(operation, state.Ambient); Assert.False(state.Disposed); Assert.True(state.Active);
        Assert.Same(operation, CurrentProperty.GetValue(null));
    }

    private static void AssertNoCurrent()
    {
        var error = Assert.Throws<TargetInvocationException>(() => CurrentProperty.GetValue(null));
        Assert.IsType<InvalidOperationException>(error.InnerException);
    }

    private static ResourceRequirements Opened(ResourceRequirements usage, ExactNumericPolicy p) => usage with {
        Operations = usage.Operations + 1,
        EstimatedBytes = usage.EstimatedBytes + 4096L * p.Profile.Limits.AllocationSafetyFactor,
        WorkUnits = usage.WorkUnits + 4096L * p.Profile.Limits.WorkSafetyFactor
    };
    private static ExactProviderOperation Begin(ExactNumericPolicy p, CapacityOperationBudget b, bool direct)
        => direct ? ExactProviderOperation.Begin(p, b) : p.BeginOperation(b);
    private static Task Independent(Action action)
    {
        using (ExecutionContext.SuppressFlow())
            return Task.Factory.StartNew(action, CancellationToken.None, TaskCreationOptions.LongRunning, TaskScheduler.Default);
    }
    private static void Arrive(Barrier barrier) => Assert.True(barrier.SignalAndWait(TimeSpan.FromSeconds(30)));
    private static void Wait(ManualResetEventSlim signal) => Assert.True(signal.Wait(TimeSpan.FromSeconds(30)));

    [Theory] [InlineData(false)] [InlineData(true)]
    public async Task ParentDetachesItsOwnStaleAmbientAndReopensTheSameBudget(bool direct)
    {
        var p = Policy(); var budget = new CapacityOperationBudget(p.Profile);
        using var old = Begin(p, budget, direct); AssertLive(old); var before = Read(old);
        var child = await Task.Run(() => {
            AssertLive(old); old.Dispose(); AssertNoCurrent(); return Read(old);
        });
        Assert.Equal(before with { Ambient = null, Disposed = true, Active = false }, child);
        var stale = Read(old);
        Assert.Equal(before with { Disposed = true, Active = false }, stale);
        AssertNoCurrent();
        Assert.Throws<InvalidOperationException>(() => Begin(p, budget, direct));
        Assert.Equal(stale, Read(old)); // Begin does not silently detach or charge a stale context.

        old.Dispose();
        Assert.Equal(stale with { Ambient = null }, Read(old)); AssertNoCurrent();
        using var next = Begin(p, budget, direct); AssertLive(next);
        Assert.NotSame(old, next); Assert.Same(before.Authority, Read(next).Authority);
        Assert.Equal(Opened(before.Usage, p), budget.Usage);
        var successor = Read(next); old.Dispose();
        Assert.Equal(successor, Read(next)); // Old cleanup cannot detach or release the successor.
        next.Dispose();
        Assert.Equal(successor with { Ambient = null, Disposed = true, Active = false }, Read(next));
    }

    [Fact]
    public async Task BorrowingChildLeavesDisposalToParentWithoutChangingOwnership()
    {
        var p = Policy(); var budget = new CapacityOperationBudget(p.Profile);
        using var owner = p.BeginOperation(budget); var before = Read(owner);
        var child = await Task.Run(() => { AssertLive(owner); return Read(owner); });
        Assert.Equal(before, child); Assert.Equal(before, Read(owner));
        owner.Dispose();
        Assert.Equal(before with { Ambient = null, Disposed = true, Active = false }, Read(owner));
    }

    [Theory] [InlineData(1)] [InlineData(64)]
    public void RepeatedSameContextDisposalNeverChargesOrRefundsResources(int repetitions)
    {
        var p = Policy(); var budget = new CapacityOperationBudget(p.Profile);
        using var owner = p.BeginOperation(budget);
        Assert.Equal(BigInteger.One, p.Validate(BigInteger.One)); var before = Read(owner);
        for (var i = 0; i < repetitions; i++)
        {
            owner.Dispose();
            Assert.Equal(before with { Ambient = null, Disposed = true, Active = false }, Read(owner));
            AssertNoCurrent();
        }
    }

    [Theory] [InlineData(false)] [InlineData(true)]
    public void OldDisposalCannotClearAnotherLiveAmbientOrItsAuthority(bool sameBudget)
    {
        var p = Policy(); var oldBudget = new CapacityOperationBudget(p.Profile);
        using var old = p.BeginOperation(oldBudget); old.Dispose(); var oldUsage = oldBudget.Usage;
        var nextBudget = sameBudget ? oldBudget : new CapacityOperationBudget(p.Profile);
        using var next = p.BeginOperation(nextBudget); var before = Read(next);
        old.Dispose(); old.Dispose();
        Assert.Equal(before, Read(next)); AssertLive(next);
        Assert.Equal(sameBudget ? Opened(oldUsage, p) : oldUsage, oldBudget.Usage);
        Assert.Equal(sameBudget, ReferenceEquals(Read(old).Authority, before.Authority));
    }

    [Theory] [InlineData(2)] [InlineData(8)]
    public async Task ConcurrentInheritedChildrenEachDetachWithoutChangingSharedUsage(int workers)
    {
        var p = Policy(); var budget = new CapacityOperationBudget(p.Profile);
        using var owner = p.BeginOperation(budget); var before = Read(owner);
        using var captured = new Barrier(workers + 1);
        // Flow is intentionally inherited here. Every child captures O before any disposal.
        var tasks = Enumerable.Range(0, workers).Select(_ => Task.Factory.StartNew(() => {
            AssertLive(owner); Arrive(captured);
            owner.Dispose(); owner.Dispose();
            Assert.Equal(before with { Ambient = null, Disposed = true, Active = false }, Read(owner));
            AssertNoCurrent();
        }, CancellationToken.None, TaskCreationOptions.LongRunning, TaskScheduler.Default)).ToArray();
        try { Arrive(captured); }
        finally { await Task.WhenAll(tasks); }
        Assert.Equal(before with { Disposed = true, Active = false }, Read(owner));
        owner.Dispose();
        Assert.Equal(before with { Ambient = null, Disposed = true, Active = false }, Read(owner));
    }

    private sealed class ChildFailureException : Exception { }

    [Theory] [InlineData("normal")] [InlineData("exception")] [InlineData("cancellation")]
    public async Task ChildFinallyCleanupPreservesParentRecoveryAndEveryResourceCounter(string outcome)
    {
        var p = Policy(); var budget = new CapacityOperationBudget(p.Profile);
        using var owner = p.BeginOperation(budget); var before = Read(owner);
        using var cancellation = new CancellationTokenSource();
        var entered = new TaskCompletionSource(TaskCreationOptions.RunContinuationsAsynchronously);
        var proceed = new TaskCompletionSource(TaskCreationOptions.RunContinuationsAsynchronously);
        State? childCleanup = null;
        // Do not pass a scheduling cancellation token: this delegate must enter its finally.
        var child = Task.Run(async () => {
            try
            {
                AssertLive(owner); entered.SetResult(); await proceed.Task;
                if (outcome == "exception") throw new ChildFailureException();
                if (outcome == "cancellation") cancellation.Token.ThrowIfCancellationRequested();
            }
            finally { owner.Dispose(); childCleanup = Read(owner); }
        });
        try
        {
            await entered.Task.WaitAsync(TimeSpan.FromSeconds(30));
            if (outcome == "cancellation") cancellation.Cancel();
            proceed.SetResult();
            if (outcome == "exception") await Assert.ThrowsAsync<ChildFailureException>(() => child);
            else if (outcome == "cancellation")
            {
                var error = await Assert.ThrowsAnyAsync<OperationCanceledException>(() => child);
                Assert.Equal(cancellation.Token, error.CancellationToken); Assert.True(child.IsCanceled);
            }
            else await child;
        }
        finally
        {
            // A readiness failure must not strand a late-starting child at its gate.
            proceed.TrySetResult();
            try { await child.WaitAsync(TimeSpan.FromSeconds(30)); }
            catch (ChildFailureException) when (outcome == "exception") { }
            catch (OperationCanceledException) when (outcome == "cancellation") { }
        }
        Assert.Equal(before with { Ambient = null, Disposed = true, Active = false }, childCleanup);
        Assert.Equal(before with { Disposed = true, Active = false }, Read(owner));
        owner.Dispose();
        Assert.Equal(before with { Ambient = null, Disposed = true, Active = false }, Read(owner));
        using var recovered = p.BeginOperation(budget); AssertLive(recovered);
        Assert.Equal(Opened(before.Usage, p), budget.Usage);
    }

    [Fact]
    public async Task CancellationBeforeSchedulingDoesNotRunChildDisposal()
    {
        var p = Policy(); var budget = new CapacityOperationBudget(p.Profile);
        using var owner = p.BeginOperation(budget); var before = Read(owner);
        using var cancellation = new CancellationTokenSource(); cancellation.Cancel(); var executed = 0;
        var child = Task.Run(() => {
            try { Interlocked.Increment(ref executed); }
            finally { owner.Dispose(); }
        }, cancellation.Token);
        await Assert.ThrowsAnyAsync<OperationCanceledException>(() => child);
        Assert.Equal(0, executed); Assert.True(child.IsCanceled);
        Assert.Equal(before, Read(owner)); AssertLive(owner);
        var unused = new CapacityOperationBudget(p.Profile); var untouched = unused.Usage;
        Assert.Throws<InvalidOperationException>(() => p.BeginOperation(unused));
        Assert.Equal(before, Read(owner)); Assert.Equal(untouched, unused.Usage);
        owner.Dispose();
        Assert.Equal(before with { Ambient = null, Disposed = true, Active = false }, Read(owner));
    }

    [Theory] [InlineData(false)] [InlineData(true)]
    public async Task StaleParentCleanupDoesNotReleaseAnIndependentSuccessor(bool sameBudget)
    {
        var p = Policy(); var oldBudget = new CapacityOperationBudget(p.Profile);
        using var old = p.BeginOperation(oldBudget); var initial = Read(old);
        await Task.Run(() => old.Dispose());
        Assert.Equal(initial with { Disposed = true, Active = false }, Read(old));
        var nextBudget = sameBudget ? oldBudget : new CapacityOperationBudget(p.Profile);
        using var ready = new Barrier(2); using var release = new ManualResetEventSlim();
        var worker = Independent(() => {
            Assert.Null(Ambient.Value);
            using var next = p.BeginOperation(nextBudget); var live = Read(next);
            AssertLive(next); Assert.Equal(sameBudget, ReferenceEquals(initial.Authority, live.Authority));
            try { Arrive(ready); Wait(release); Assert.Equal(live, Read(next)); AssertLive(next); }
            finally { next.Dispose(); }
            Assert.Equal(live with { Ambient = null, Disposed = true, Active = false }, Read(next));
        });
        try
        {
            Arrive(ready); var before = Read(old); var nextUsage = nextBudget.Usage;
            Assert.True(sameBudget ? before.Active : !before.Active);
            old.Dispose();
            Assert.Equal(before with { Ambient = null }, Read(old));
            Assert.Equal(nextUsage, nextBudget.Usage); AssertNoCurrent();
            Assert.Throws<InvalidOperationException>(() => p.BeginOperation(nextBudget));
            Assert.Equal(before with { Ambient = null }, Read(old));
            Assert.Equal(nextUsage, nextBudget.Usage); Assert.Null(Ambient.Value);
        }
        finally { release.Set(); await worker; }
        var prior = nextBudget.Usage;
        using var recovered = p.BeginOperation(nextBudget); AssertLive(recovered);
        Assert.Equal(Opened(prior, p), nextBudget.Usage);
    }

    [Fact]
    public async Task CleanupDoesNotRefundExhaustedCapacityOrPublishAFailedReplacement()
    {
        var p = Policy(); var budget = new CapacityOperationBudget(p.Profile);
        using var old = p.BeginOperation(budget);
        budget.ChargeResources(new(0, 0, 0, 0, 0, long.MaxValue - budget.Usage.WorkUnits, 0, 0));
        var before = Read(old);
        await Task.Run(() => old.Dispose()); old.Dispose();
        Assert.Equal(before with { Ambient = null, Disposed = true, Active = false }, Read(old));
        Assert.Throws<OverflowException>(() => p.BeginOperation(budget));
        Assert.Equal(before with { Ambient = null, Disposed = true, Active = false }, Read(old));
        AssertNoCurrent();
    }

    [Fact]
    public async Task CapturedCancellationCallbackDetachesOnlyItsOwnExecutionContext()
    {
        var p = Policy(); var budget = new CapacityOperationBudget(p.Profile);
        using var old = p.BeginOperation(budget); var before = Read(old);
        using var cancellation = new CancellationTokenSource(); State? callbackState = null;
        using var registration = cancellation.Token.Register(() => {
            AssertLive(old); old.Dispose(); callbackState = Read(old); AssertNoCurrent();
        });
        await Independent(() => { Assert.Null(Ambient.Value); cancellation.Cancel(); Assert.Null(Ambient.Value); });
        Assert.Equal(before with { Ambient = null, Disposed = true, Active = false }, callbackState);
        Assert.Equal(before with { Disposed = true, Active = false }, Read(old));
        old.Dispose();
        Assert.Equal(before with { Ambient = null, Disposed = true, Active = false }, Read(old));
    }
}
