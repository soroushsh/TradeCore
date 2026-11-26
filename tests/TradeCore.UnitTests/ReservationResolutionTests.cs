using System.Numerics;
using TradeCore.Application.FinancialArithmetic;
using TradeCore.Application.FinancialArithmetic.Capacity;

namespace TradeCore.UnitTests;

public class ReservationResolutionTests
{
    public static IEnumerable<object[]> Races()
    {
        foreach (var kind in new[] { "partial", "full", "rebase" })
        foreach (var side in new[] { AllocationSide.Long, AllocationSide.Short })
        foreach (var changed in new[] { false, true })
        foreach (var recovered in new[] { false, true })
        foreach (var beforeResolution in new[] { false, true })
            yield return [kind, side, changed, recovered, beforeResolution];
    }

    [Theory]
    [MemberData(nameof(Races))]
    public async Task AtomicResolutionAndReceiptFirstCommitResolveForcedInterleavings(string kind,
        AllocationSide side, bool changed, bool recovered, bool beforeResolution)
    {
        var f = Setup(kind, side, recovered);
        var competitor = changed ? f.Command with { Quantity = f.Command.Quantity + (kind == "full" ? -1 : 1) }
            : f.Command;
        using var barrier = new Barrier(2);
        var gate = new GatedResolution(new DeterministicReservationJournal(f.Backing), barrier, beforeResolution);
        var workerA = new ReservationCoordinator(gate, f.Registry);
        var workerB = new ReservationCoordinator(new DeterministicReservationJournal(f.Backing), f.Registry);
        // Dedicated worker thread avoids relying on thread-pool scheduling to reach the barrier.
        var pending = Task.Factory.StartNew(() => workerA.Consume(f.Root.ScopeId, competitor),
            CancellationToken.None, TaskCreationOptions.LongRunning, TaskScheduler.Default);
        ConsumptionResult winner;
        try
        {
            Rendezvous(barrier); // A has observed absence, or captured a complete old snapshot.
            winner = workerB.Consume(f.Root.ScopeId, f.Command);
            Assert.Equal(ConsumptionStatus.Committed, winner.Status);
        }
        finally { Rendezvous(barrier); } // B commits before A can observe/use the new state.
        var loser = await pending.WaitAsync(TimeSpan.FromSeconds(30));

        Assert.True(gate.AbsentBeforeBarrier);
        Assert.NotNull(gate.Observed);
        if (beforeResolution)
        {
            // Exact audited schedule: absent receipt probe -> B commit -> A reads new version.
            // The authoritative resolution MUST also return B's receipt in that same snapshot.
            Assert.Equal(winner.Receipt!.Next, gate.Observed.State.Checkpoint);
            Assert.Same(winner.Receipt, gate.Observed.Receipt!.Receipt);
        }
        else
        {
            // B commits AFTER the atomic snapshot. Stale candidate reaches receipt-first CAS.
            Assert.Null(gate.Observed.Receipt);
            Assert.Equal(f.Command.ExpectedVersion, gate.Observed.State.Checkpoint.Version);
        }
        Assert.Equal(changed ? ConsumptionStatus.IdempotencyConflict : ConsumptionStatus.Replay, loser.Status);
        if (changed) Assert.Null(loser.Receipt);
        else Assert.Same(winner.Receipt, loser.Receipt);
        Assert.Equal(changed ? ConsumptionStatus.IdempotencyConflict : ConsumptionStatus.Replay,
            workerA.Consume(f.Root.ScopeId, competitor).Status);
        Assert.Same(winner.Receipt, workerB.Consume(f.Root.ScopeId, f.Command).Receipt);
        AssertExactlyOneNewConsumption(f, winner);

        // A genuinely stale NEW key has no receipt and must still return VersionConflict.
        Assert.Equal(ConsumptionStatus.VersionConflict,
            workerA.Consume(f.Root.ScopeId, competitor with { OperationId = "different-key" }).Status);
        Assert.Equal(ConsumptionStatus.Replay,
            workerB.Consume(f.Root.ScopeId, ReservationJournalTests.Reduce(f.P1, "seed", 0, 2)).Status);
        AssertExactlyOneNewConsumption(f, winner);
    }

    [Theory]
    [InlineData("partial", false)]
    [InlineData("partial", true)]
    [InlineData("full", false)]
    [InlineData("full", true)]
    [InlineData("rebase", false)]
    [InlineData("rebase", true)]
    public void LostAcknowledgementRetriesReturnOriginalReceiptIncludingAfterRecovery(string kind, bool recover)
    {
        var f = Setup(kind, AllocationSide.Long, false);
        var failingStore = new DeterministicReservationJournal(f.Backing) {
            Inject = point => { if (point == JournalFault.AfterCommit) throw new SimulatedJournalCrash(); }
        };
        Assert.Throws<SimulatedJournalCrash>(() => new ReservationCoordinator(failingStore, f.Registry)
            .Consume(f.Root.ScopeId, f.Command));
        failingStore.Inject = null;
        var committed = f.Store.Find(f.Root.ScopeId, f.Command.OperationId)!.Receipt;
        if (recover) f = Recover(f);
        var first = new ReservationCoordinator(new DeterministicReservationJournal(f.Backing), f.Registry);
        var second = new ReservationCoordinator(new DeterministicReservationJournal(f.Backing), f.Registry);
        var retry = second.Consume(f.Root.ScopeId, f.Command);
        Assert.Equal(ConsumptionStatus.Replay, retry.Status); Assert.Equal(committed, retry.Receipt);
        Assert.Equal(retry.Receipt, first.Consume(f.Root.ScopeId, f.Command).Receipt);
        Assert.Equal(ConsumptionStatus.IdempotencyConflict,
            second.Consume(f.Root.ScopeId, f.Command with { Quantity = 1 }).Status);
        AssertExactlyOneNewConsumption(f, retry);
    }

    private static void AssertExactlyOneNewConsumption(Fixture f, ConsumptionResult winner)
    {
        var current = f.Store.Read(f.Root.ScopeId);
        Assert.Equal(2, current.Checkpoint.TotalOperations); Assert.Equal(new BigInteger(2), current.Checkpoint.Version);
        Assert.Equal(winner.Receipt!.Next, current.Checkpoint);
        if (f.Command.Action == ReservationAction.Rebase)
        {
            Assert.Equal(f.P2.Hash, current.Certificate.ProfileHash);
            Assert.Equal(BigInteger.Zero, current.Checkpoint.ClosedQuantity);
            Assert.Equal(new BigInteger(12), current.Certificate.Envelope.Anchor.Quantity.Value);
        }
        else Assert.Equal(2 + f.Command.Quantity, current.Checkpoint.ClosedQuantity);
        var events = f.Store.Export(f.Root.ScopeId, new(current.Certificate.ProfileVersion == 1 ? f.P1 : f.P2)).Events;
        Assert.Equal(2, events.Length);
        Assert.Single(events, e => e.Command.OperationId == f.Command.OperationId);
    }

    private sealed record Fixture(DeterministicReservationBacking Backing, DeterministicReservationJournal Store,
        CapacityProfile P1, CapacityProfile P2, CapacityProfileRegistry Registry, AdmissionEnvelope Root,
        ReservationCommand Command);

    private static Fixture Setup(string kind, AllocationSide side, bool recovered)
    {
        var p1 = CapacityTestData.Profile(); var p2 = CapacityTestData.Profile(2);
        var root = CapacityTestData.Envelope(side) with { WalletUnits = BigInteger.Pow(10, 80),
            WalletFundingCapUnits = BigInteger.Pow(10, 100) };
        var initial = CapacityTestData.Admit(p1, root);
        var backing = new DeterministicReservationBacking(16); var store = new DeterministicReservationJournal(backing);
        var registry = new CapacityProfileRegistry([p1, p2]); var worker = new ReservationCoordinator(store, registry);
        Assert.True(worker.Initialize(initial.Certificate, root));
        Assert.Equal(ConsumptionStatus.Committed,
            worker.Consume(root.ScopeId, ReservationJournalTests.Reduce(p1, "seed", 0, 2)).Status);
        var command = kind == "rebase" ? new ReservationCommand("competing", 1, ReservationAction.Rebase,
            p2.Id, p2.Version, 2, 0, 0, 17, 10)
            : ReservationJournalTests.Reduce(p1, "competing", 1, kind == "full" ? 10 : 3);
        var f = new Fixture(backing, store, p1, p2, registry, root, command);
        return recovered ? Recover(f) : f;
    }

    private static Fixture Recover(Fixture f)
    {
        var state = f.Store.Read(f.Root.ScopeId);
        var image = f.Store.Export(f.Root.ScopeId, new(state.Certificate.ProfileVersion == 1 ? f.P1 : f.P2));
        var backing = new DeterministicReservationBacking(16); var store = new DeterministicReservationJournal(backing);
        store.Recover(image, f.Root, DeterministicReservationJournal.Head(state), f.Registry);
        Assert.Equal(state, store.Read(f.Root.ScopeId));
        return f with { Backing = backing, Store = store };
    }

    private static void Rendezvous(Barrier barrier)
    {
        if (!barrier.SignalAndWait(TimeSpan.FromSeconds(15)))
            throw new TimeoutException("Deterministic race barrier was not reached.");
    }

    /// <summary>Only pauses OUTSIDE the provider lock. The optional Find is an observational
    /// probe recreating the audited absence; the coordinator relies solely on atomic Resolve.</summary>
    private sealed class GatedResolution(IReservationJournal inner, Barrier barrier, bool beforeResolution)
        : IReservationJournal
    {
        private int gated;
        internal bool AbsentBeforeBarrier { get; private set; }
        internal ReservationResolution? Observed { get; private set; }
        public bool Initialize(ReservationOrigin origin) => inner.Initialize(origin);
        public ReservationState Read(string scopeId) => inner.Read(scopeId);
        public ReservationEvent? Find(string scopeId, string operationId) => inner.Find(scopeId, operationId);
        public ConsumptionResult TryCommit(ReservationCommit commit) => inner.TryCommit(commit);
        public ReservationResolution Resolve(string scopeId, string operationId)
        {
            if (Interlocked.Exchange(ref gated, 1) != 0) return inner.Resolve(scopeId, operationId);
            if (beforeResolution)
            {
                AbsentBeforeBarrier = inner.Find(scopeId, operationId) is null;
                Rendezvous(barrier); Rendezvous(barrier);
                return Observed = inner.Resolve(scopeId, operationId);
            }
            Observed = inner.Resolve(scopeId, operationId);
            AbsentBeforeBarrier = Observed.Receipt is null;
            Rendezvous(barrier); Rendezvous(barrier);
            return Observed;
        }
    }
}
