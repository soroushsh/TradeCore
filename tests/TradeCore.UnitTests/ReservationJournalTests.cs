using System.Collections.Immutable;
using System.Numerics;
using System.Text;
using TradeCore.Application.FinancialArithmetic;
using TradeCore.Application.FinancialArithmetic.Capacity;

namespace TradeCore.UnitTests;

public class ReservationJournalTests
{
    internal static ReservationCommand Reduce(CapacityProfile p, string id, BigInteger version, int quantity = 1)
        => new(id, version, ReservationAction.Reduce, p.Id, p.Version, quantity, 1, 1, 0, 0);
    private static (DeterministicReservationJournal Store, ReservationCoordinator Service, CloseReservation Initial,
        CapacityProfileRegistry Registry, DeterministicReservationBacking Backing) Setup(AllocationSide side = AllocationSide.Long)
    {
        var r = CapacityTestData.Admit(envelope: CapacityTestData.Envelope(side));
        var registry = new CapacityProfileRegistry([r.Profile]); var backing = new DeterministicReservationBacking(16);
        var store = new DeterministicReservationJournal(backing); var service = new ReservationCoordinator(store, registry);
        Assert.True(service.Initialize(r.Certificate, r.Certificate.Envelope));
        return (store, service, r, registry, backing);
    }

    [Theory]
    [InlineData(AllocationSide.Long)]
    [InlineData(AllocationSide.Short)]
    public void RestartRecoversConsumedQuantityFeesDeficitAndIdempotentReceipts(AllocationSide side)
    {
        var (store, service, r, registry, _) = Setup(side); var scope = r.Certificate.Envelope.ScopeId;
        var command = Reduce(r.Profile, "partial", 0, 3);
        var first = service.Consume(scope, command); Assert.Equal(ConsumptionStatus.Committed, first.Status);
        var image = store.Export(scope, new(r.Profile)); var head = DeterministicReservationJournal.Head(store.Read(scope));
        var fresh = new DeterministicReservationJournal(new(16));
        fresh.Recover(image, r.Certificate.Envelope, head, registry);
        var restarted = new ReservationCoordinator(fresh, registry);
        Assert.Equal(store.Read(scope), fresh.Read(scope)); Assert.Equal(new BigInteger(3), fresh.Read(scope).Checkpoint.ClosedQuantity);
        Assert.Equal(ConsumptionStatus.Replay, restarted.Consume(scope, command).Status);
        var final = restarted.Consume(scope, Reduce(r.Profile, "final", 1, 9));
        Assert.Equal(ConsumptionStatus.Committed, final.Status);
        Assert.Equal(new BigInteger(12), final.Receipt!.Next.ClosedQuantity);
        Assert.Equal(new BigInteger(2), final.Receipt.Next.Version);
    }

    [Fact]
    public async Task IndependentWorkersCannotCommitDuplicateOrOverlappingCloses()
    {
        var (store, _, r, registry, backing) = Setup(); var scope = r.Certificate.Envelope.ScopeId;
        using var start = new ManualResetEventSlim(false);
        var workers = Enumerable.Range(0, 24).Select(i => Task.Run(() => {
            var worker = new ReservationCoordinator(new DeterministicReservationJournal(backing), registry);
            start.Wait(); return worker.Consume(scope, Reduce(r.Profile, "worker-" + i, 0, 12));
        })).ToArray();
        start.Set(); var results = await Task.WhenAll(workers);
        Assert.Single(results, x => x.Status == ConsumptionStatus.Committed);
        Assert.Equal(23, results.Count(x => x.Status == ConsumptionStatus.VersionConflict));
        Assert.Equal(new BigInteger(12), store.Read(scope).Checkpoint.ClosedQuantity);
        Assert.Equal(1, store.Read(scope).Checkpoint.TotalOperations);
    }

    [Fact]
    public async Task ConcurrentSameOperationReturnsOneCommitAndIdenticalReplays()
    {
        var (store, _, r, registry, backing) = Setup(); var scope = r.Certificate.Envelope.ScopeId;
        var command = Reduce(r.Profile, "same", 0, 12);
        var results = await Task.WhenAll(Enumerable.Range(0, 32).Select(_ => Task.Run(() =>
            new ReservationCoordinator(new DeterministicReservationJournal(backing), registry).Consume(scope, command))));
        Assert.Single(results, x => x.Status == ConsumptionStatus.Committed);
        Assert.Equal(31, results.Count(x => x.Status == ConsumptionStatus.Replay));
        Assert.All(results, x => Assert.Equal(results[0].Receipt, x.Receipt));
        Assert.Equal(1, store.Read(scope).Checkpoint.TotalOperations);
    }

    [Theory]
    [InlineData(false)]
    [InlineData(true)]
    public void CrashRecoveryDistinguishesUncommittedWorkFromLostCommittedResponse(bool afterCommit)
    {
        var (store, service, r, registry, _) = Setup(); var scope = r.Certificate.Envelope.ScopeId;
        store.Inject = point => { if ((point == JournalFault.AfterCommit) == afterCommit) throw new SimulatedJournalCrash(); };
        var command = Reduce(r.Profile, "crash", 0, 4);
        Assert.Throws<SimulatedJournalCrash>(() => service.Consume(scope, command));
        store.Inject = null;
        Assert.Equal(afterCommit ? 1 : 0, store.Read(scope).Checkpoint.TotalOperations);
        var image = store.Export(scope, new(r.Profile)); var head = DeterministicReservationJournal.Head(store.Read(scope));
        var restartedStore = new DeterministicReservationJournal(new(16));
        restartedStore.Recover(image, r.Certificate.Envelope, head, registry);
        var retry = new ReservationCoordinator(restartedStore, registry).Consume(scope, command);
        Assert.Equal(afterCommit ? ConsumptionStatus.Replay : ConsumptionStatus.Committed, retry.Status);
        Assert.Equal(new BigInteger(4), restartedStore.Read(scope).Checkpoint.ClosedQuantity);
        Assert.Equal(1, restartedStore.Read(scope).Checkpoint.TotalOperations);
    }

    [Fact]
    public void RebaseIsAtomicRetainsOldReceiptAndSurvivesRestartWithNewProfile()
    {
        var p1 = CapacityTestData.Profile(); var p2 = CapacityTestData.Profile(2);
        var e = CapacityTestData.Envelope() with { WalletUnits = BigInteger.Pow(10, 80), WalletFundingCapUnits = BigInteger.Pow(10, 100) };
        var r = CapacityTestData.Admit(p1, e); var registry = new CapacityProfileRegistry([p1, p2]);
        var store = new DeterministicReservationJournal(new(16)); var service = new ReservationCoordinator(store, registry);
        Assert.True(service.Initialize(r.Certificate, e));
        var first = Reduce(p1, "first", 0, 2); Assert.Equal(ConsumptionStatus.Committed, service.Consume(e.ScopeId, first).Status);
        var growth = new ReservationCommand("growth", 1, ReservationAction.Rebase, p2.Id, p2.Version, 2, 0, 0, 17, 10);
        Assert.Equal(ConsumptionStatus.Committed, service.Consume(e.ScopeId, growth).Status);
        Assert.Equal(ConsumptionStatus.Replay, service.Consume(e.ScopeId, first).Status);
        var grown = store.Read(e.ScopeId); Assert.Equal(p2.Hash, grown.Certificate.ProfileHash);
        Assert.True(grown.Certificate.Envelope.RetainedEvidenceBytes.Sign > 0);
        var image = store.Export(e.ScopeId, new(p2)); var restored = new DeterministicReservationJournal(new(16));
        restored.Recover(image, e, DeterministicReservationJournal.Head(grown), registry);
        var restarted = new ReservationCoordinator(restored, registry);
        Assert.Equal(ConsumptionStatus.Replay, restarted.Consume(e.ScopeId, growth).Status);
        var close = restarted.Consume(e.ScopeId, Reduce(p2, "close", 2, 12));
        Assert.Equal(ConsumptionStatus.Committed, close.Status); Assert.Equal(new BigInteger(12), close.Receipt!.Next.ClosedQuantity);
        Assert.Equal(3, restored.Read(e.ScopeId).Checkpoint.TotalOperations);
    }

    [Fact]
    public void CorruptTruncatedDuplicateOrStaleImagesCannotResetConsumption()
    {
        var (store, service, r, registry, _) = Setup(); var e = r.Certificate.Envelope;
        Assert.Equal(ConsumptionStatus.Committed, service.Consume(e.ScopeId, Reduce(r.Profile, "part", 0, 2)).Status);
        var image = store.Export(e.ScopeId, new(r.Profile)); var head = DeterministicReservationJournal.Head(store.Read(e.ScopeId));
        var entry = image.Events[0];
        var images = new[] {
            image with { Events = [] }, image with { Events = [entry, entry] },
            image with { Origin = image.Origin with { Checkpoint = image.Origin.Checkpoint with { Wallet = 10000 } } },
            image with { Events = [entry with { Receipt = entry.Receipt with { Next = entry.Receipt.Next with { ClosedQuantity = 0 } } }] },
            image with { Events = [entry with { CanonicalEvidence = entry.CanonicalEvidence + "x" }] },
            image with { Events = [entry with { NextCertificate = entry.NextCertificate with { Digest = "tampered" } }] }
        };
        foreach (var corrupt in images) Assert.Throws<ArgumentException>(() => ReservationRecovery.Recover(corrupt, e, head, registry));
        Assert.Throws<ArgumentException>(() => ReservationRecovery.Recover(image, e, head with { Version = 0 }, registry));
        Assert.Throws<ArgumentException>(() => ReservationRecovery.Recover(image, e with { WalletUnits = 99 }, head, registry));
        Assert.Throws<ArgumentException>(() => ReservationRecovery.Recover(image, e, head, new CapacityProfileRegistry([])));
        Assert.Equal(ConsumptionStatus.Committed, service.Consume(e.ScopeId, Reduce(r.Profile, "finish", 1, 10)).Status);
    }

    [Fact]
    public void EvidenceSlotsCoverActualRecordsAndDuplicateRetriesConsumeNothing()
    {
        var (store, service, r, _, _) = Setup(); var scope = r.Certificate.Envelope.ScopeId;
        for (var i = 0; i < 12; i++)
        {
            var cmd = Reduce(r.Profile, "step-" + i, i); var result = service.Consume(scope, cmd);
            Assert.Equal(ConsumptionStatus.Committed, result.Status);
            var beforeReplay = store.Read(scope);
            Assert.Equal(ConsumptionStatus.Replay, service.Consume(scope, cmd).Status);
            Assert.Equal(beforeReplay, store.Read(scope));
        }
        var image = store.Export(scope, new(r.Profile));
        var actual = Encoding.UTF8.GetByteCount(image.Origin.CanonicalCertificate);
        BigInteger sum = actual + Encoding.UTF8.GetByteCount(image.Origin.CanonicalCheckpoint);
        foreach (var entry in image.Events)
        {
            var bytes = Encoding.UTF8.GetByteCount(entry.CanonicalEvidence);
            Assert.True(bytes <= entry.NextCertificate.Evidence.OperationBytes); sum += bytes;
        }
        Assert.True(sum <= store.Read(scope).Checkpoint.EvidenceCharged);
        Assert.True(store.Read(scope).Checkpoint.EvidenceCharged <= r.Certificate.ReservedEvidenceBytes);
        Assert.True(store.Read(scope).Checkpoint.WorkCharged <= r.Certificate.ReservedWorkUnits);
    }

    [Fact]
    public void FailedGrowthConflictingKeysAndUnknownScopeCannotConsumeOldReservation()
    {
        var (store, service, r, _, _) = Setup(); var scope = r.Certificate.Envelope.ScopeId;
        var invalid = new ReservationCommand("bad-growth", 0, ReservationAction.Rebase, r.Profile.Id, r.Profile.Version,
            BigInteger.One << 1000, 0, 0, 1, 0);
        Assert.Equal(ConsumptionStatus.Rejected, service.Consume(scope, invalid).Status);
        Assert.Equal(0, store.Read(scope).Checkpoint.TotalOperations);
        var cmd = Reduce(r.Profile, "key", 0, 2);
        Assert.Equal(ConsumptionStatus.Committed, service.Consume(scope, cmd).Status);
        Assert.Equal(ConsumptionStatus.IdempotencyConflict, service.Consume(scope, cmd with { Quantity = 3 }).Status);
        Assert.Equal(ConsumptionStatus.Rejected, service.Consume("missing", cmd).Status);
        Assert.False(service.Initialize(r.Certificate, r.Certificate.Envelope)); // no implicit reset
        Assert.Equal(ConsumptionStatus.Committed, service.Consume(scope, Reduce(r.Profile, "last", 1, 10)).Status);
    }

    [Fact]
    public void StricterUpgradeCannotInvalidateRecoveredHistoricalClose()
    {
        var (store, service, r, _, _) = Setup(); var e = r.Certificate.Envelope;
        Assert.Equal(ConsumptionStatus.Committed, service.Consume(e.ScopeId, Reduce(r.Profile, "partial", 0, 3)).Status);
        var newer = CapacityTestData.Profile(2, r.Profile.Limits with { AllocationSteps = 1 });
        var registry = new CapacityProfileRegistry([r.Profile, newer]);
        var upgraded = new ReservationCoordinator(store, registry);
        var before = store.Read(e.ScopeId);
        var growth = new ReservationCommand("rejected-upgrade", 1, ReservationAction.Rebase,
            newer.Id, newer.Version, 1, 0, 0, 1, 0);
        Assert.Equal(ConsumptionStatus.Rejected, upgraded.Consume(e.ScopeId, growth).Status);
        Assert.Equal(before, store.Read(e.ScopeId));
        var recovered = new DeterministicReservationJournal(new(16));
        recovered.Recover(store.Export(e.ScopeId, new(r.Profile)), e, DeterministicReservationJournal.Head(before), registry);
        var close = new ReservationCoordinator(recovered, registry).Consume(e.ScopeId, Reduce(r.Profile, "close", 1, 9));
        Assert.Equal(ConsumptionStatus.Committed, close.Status);
        Assert.Equal(r.Profile.Hash, recovered.Read(e.ScopeId).Certificate.ProfileHash);
    }

    [Fact]
    public void InvalidProviderCheckpointCannotAuthorizeAnotherConsumption()
    {
        var (store, service, r, registry, _) = Setup(); var scope = r.Certificate.Envelope.ScopeId;
        Assert.Equal(ConsumptionStatus.Committed, service.Consume(scope, Reduce(r.Profile, "partial", 0, 3)).Status);
        var current = store.Read(scope);
        var corrupted = new CorruptingRead(store, current with {
            Checkpoint = current.Checkpoint with { ClosedQuantity = 0, Fees = 0 }
        });
        Assert.Equal(ConsumptionStatus.Rejected, new ReservationCoordinator(corrupted, registry)
            .Consume(scope, Reduce(r.Profile, "invalid", 1, 12)).Status);
        Assert.Equal(current, store.Read(scope));
        Assert.Equal(ConsumptionStatus.Committed, service.Consume(scope, Reduce(r.Profile, "valid", 1, 9)).Status);
    }

    private sealed class CorruptingRead(IReservationJournal inner, ReservationState corrupt) : IReservationJournal
    {
        public bool Initialize(ReservationOrigin origin) => inner.Initialize(origin);
        public ReservationState Read(string scopeId) => corrupt;
        public ReservationEvent? Find(string scopeId, string operationId) => inner.Find(scopeId, operationId);
        public ReservationResolution Resolve(string scopeId, string operationId)
            => inner.Resolve(scopeId, operationId) with { State = corrupt };
        public ConsumptionResult TryCommit(ReservationCommit commit) => throw new InvalidOperationException("Must reject before commit.");
    }

    [Theory]
    [InlineData(false)]
    [InlineData(true)]
    public void RebaseCrashCannotPublishOnlyCertificateOrOnlyConsumedState(bool afterCommit)
    {
        var p1 = CapacityTestData.Profile(); var p2 = CapacityTestData.Profile(2);
        var e = CapacityTestData.Envelope() with { WalletUnits = BigInteger.Pow(10, 80), WalletFundingCapUnits = BigInteger.Pow(10, 100) };
        var r = CapacityTestData.Admit(p1, e); var registry = new CapacityProfileRegistry([p1, p2]);
        var store = new DeterministicReservationJournal(new(16)); var service = new ReservationCoordinator(store, registry);
        Assert.True(service.Initialize(r.Certificate, e));
        Assert.Equal(ConsumptionStatus.Committed, service.Consume(e.ScopeId, Reduce(p1, "partial", 0, 2)).Status);
        var before = store.Read(e.ScopeId);
        store.Inject = point => { if ((point == JournalFault.AfterCommit) == afterCommit) throw new SimulatedJournalCrash(); };
        var growth = new ReservationCommand("growth", 1, ReservationAction.Rebase, p2.Id, p2.Version, 2, 0, 0, 17, 10);
        Assert.Throws<SimulatedJournalCrash>(() => service.Consume(e.ScopeId, growth));
        store.Inject = null;
        if (!afterCommit) Assert.Equal(before, store.Read(e.ScopeId));
        var image = store.Export(e.ScopeId, new(p2));
        var restored = new DeterministicReservationJournal(new(16));
        restored.Recover(image, e, DeterministicReservationJournal.Head(store.Read(e.ScopeId)), registry);
        var retry = new ReservationCoordinator(restored, registry).Consume(e.ScopeId, growth);
        Assert.Equal(afterCommit ? ConsumptionStatus.Replay : ConsumptionStatus.Committed, retry.Status);
        Assert.Equal(p2.Hash, restored.Read(e.ScopeId).Certificate.ProfileHash);
        Assert.Equal(new BigInteger(2), restored.Read(e.ScopeId).Checkpoint.Version);
        Assert.Equal(ConsumptionStatus.Committed, new ReservationCoordinator(restored, registry)
            .Consume(e.ScopeId, Reduce(p2, "close", 2, 12)).Status);
    }
}
