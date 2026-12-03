using System.Numerics;
using System.Reflection;
using TradeCore.Application.FinancialArithmetic;
using TradeCore.Application.FinancialArithmetic.Reservations;

namespace TradeCore.UnitTests;

public sealed class EntryCancellationConformanceTests
{
    private static readonly DateTimeOffset Origin = EntryEligibilityTests.Origin;
    private static ReservationAmounts A(BigInteger m, BigInteger r, BigInteger l, BigInteger p = default) => new(new(m), new(r), l, p);
    private sealed class Fixture
    {
        internal readonly OfflineReservationBacking Backing;
        internal readonly EntryOrderFacts Order;
        internal readonly ReservationChange Admission;
        internal readonly ReservationAmounts Grant;
        internal readonly EntryFillFact Fill;
        internal readonly EntryResourceAttribution Attribution;
        internal readonly EntryCancellationEvidence Final;
        internal readonly EntryUnusedAttribution Unused;
        internal Fixture(bool huge = false, ExposureDirection direction = ExposureDirection.Long)
        {
            var n = huge ? BigInteger.Pow(10, 80) : 1;
            var identity = EntryEligibilityTests.Identity() with { Direction = direction };
            var receipt = EntryEligibilityTests.Receipt(identity);
            var epoch = new ReservationEpoch(Guid.NewGuid(), Guid.NewGuid(), 1, new('A', 64));
            var domain = new ReservationAccountingDomain(epoch.ProfileId, 1, epoch.ProfileHash);
            Grant = A(101*n, 79*n, 53*n, 37*n);
            Backing = new(identity.Owner, A(1000*n, 900*n, 800*n, 700*n), AllowedDirections.Both, new(1000*n), domain);
            Admission = new(receipt.OriginOperationId, identity, epoch, 0, Guid.Empty, ReservationChangeKind.Admit, Grant);
            var tx = new OfflineReservationTransaction(Backing);
            Assert.Equal(ReservationStageStatus.Prepared, new ReservationParticipant().Stage(tx, Admission).Status); Assert.True(tx.Commit());
            Order = new(receipt, epoch, Guid.NewGuid(), Guid.NewGuid(), new(10));
            Fill = new(Order, Guid.NewGuid(), 2, new(4), Origin.AddMinutes(4), Guid.NewGuid());
            Attribution = new(Order, Fill.FillId, Fill.Quantity, Guid.NewGuid(), A(31*n, 19*n, 11*n));
            Final = new(Order, Guid.NewGuid(), Guid.NewGuid(), EntryCancellationKind.Final, 5, Origin.AddMinutes(6), new(4), new(6), new([Fill.FillId]));
            Unused = new(Order, Final.EvidenceId, Guid.NewGuid(), A(43*n, 29*n, 17*n), A(27*n, 31*n, 25*n, 37*n));
        }
        internal EntryLifecycleState? State => Backing.Entries.GetValueOrDefault(Order.Receipt.Identity.ReservationId);
        internal ReservationAccountState Resources => Backing.States[Order.Receipt.Identity.ReservationId];
        internal EntryLifecycleCommand Command(EntryFillFact? fill = null, EntryResourceAttribution? attribution = null,
            EntryCancellationEvidence? cancellation = null, EntryUnusedAttribution? unused = null) =>
            new(Guid.NewGuid(), Guid.NewGuid(), Guid.NewGuid(), Order, State?.Version ?? 0, State?.Head ?? Guid.Empty,
                Origin.AddMinutes(31), fill, attribution, cancellation, unused);
        internal EntryLifecycleResult Publish(EntryLifecycleCommand command, EntryLifecycleStatus status = EntryLifecycleStatus.Staged)
        {
            var tx = new OfflineReservationTransaction(Backing); var result = tx.StageEntry(command);
            Assert.Equal(status, result.Status); Assert.True(tx.Commit()); Conserve(); return result;
        }
        internal void Conserve()
        {
            Assert.Equal(Grant, Resources.Remaining + Resources.Consumed + Resources.Released);
            Assert.True(Resources.Remaining.IsNonnegative); Assert.True(Backing.Available.IsNonnegative);
            Assert.Equal(Grant.ProtectedClose, Resources.Remaining.ProtectedClose);
            if (State is { } s) { Assert.Equal(Resources.Consumed, s.Consumed); Assert.Equal(Resources.Released, s.Released); }
        }
        internal EntryLifecycleCommand Complete() => Command(Fill, Attribution, Final, Unused);
    }

    [Theory]
    [InlineData(false)] [InlineData(true)]
    public void T04_ExpiryAndRequestChangeNoResources(bool requestFirst)
    {
        var f = new Fixture(); var available = f.Backing.Available;
        var request = f.Final with { Kind = EntryCancellationKind.Requested };
        f.Publish(f.Command(cancellation: requestFirst ? request : null) with { EvaluationUtc = Origin.AddMinutes(29) });
        f.Publish(f.Command(cancellation: requestFirst ? null : request));
        Assert.Equal(EntryEligibility.Expired, f.State!.Eligibility.Eligibility);
        Assert.Equal(available, f.Backing.Available); Assert.Equal(f.Grant, f.Resources.Remaining);
        Assert.Single(f.Backing.Receipts); Assert.Equal(2, f.Backing.EntryReceipts.Count);
    }

    [Theory]
    [InlineData(EntryCancellationKind.Requested)] [InlineData(EntryCancellationKind.TransportAcknowledged)]
    [InlineData(EntryCancellationKind.Unknown)] [InlineData(EntryCancellationKind.NotRequested)]
    public void T06_PreliminaryOrMissingProofNeverReleases(EntryCancellationKind kind)
    {
        var f = new Fixture(); var before = f.Backing.Available;
        f.Publish(f.Command(cancellation: kind == EntryCancellationKind.NotRequested ? null : f.Final with { Kind = kind }));
        Assert.Equal(before, f.Backing.Available); Assert.Equal(ReservationAmounts.Zero, f.Resources.Released);
        Assert.Single(f.Backing.Receipts); Assert.Equal(f.Grant, f.Resources.Remaining);
    }

    [Theory]
    [InlineData(ExposureDirection.Long)] [InlineData(ExposureDirection.Short)]
    public void T05_T07_T12_ExactLatePartialFillAndUnusedRelease(ExposureDirection direction)
    {
        var f = new Fixture(true, direction); var before = f.Backing.Available;
        f.Publish(f.Command());
        f.Publish(f.Complete());
        Assert.Equal(EntryEligibility.Expired, f.State!.Eligibility.Eligibility);
        Assert.Single(f.State.Fills); Assert.Equal(f.Attribution.Consumed, f.Resources.Consumed);
        Assert.Equal(f.Unused.ProvenUnused, f.Resources.Released); Assert.Equal(f.Unused.Retained, f.Resources.Remaining);
        Assert.Equal(before + f.Unused.ProvenUnused, f.Backing.Available);
        Assert.Equal(3, f.Backing.Receipts.Count); Assert.NotEqual(f.Final.CancelledQuantity.Value, f.Resources.Released.Logical);
        Assert.Equal(f.Grant.Risk.Value, f.Backing.States.Values.Aggregate(BigInteger.Zero, (sum, x) => sum + x.Granted.Risk.Value));
    }

    [Theory]
    [InlineData(false)] [InlineData(true)]
    public void T09_BothObservationOrdersConverge(bool cancelFirst)
    {
        var f = new Fixture(); var before = f.Backing.Available;
        f.Publish(cancelFirst ? f.Command(cancellation: f.Final, unused: f.Unused) : f.Command(f.Fill, f.Attribution),
            cancelFirst ? EntryLifecycleStatus.Held : EntryLifecycleStatus.Staged);
        Assert.Equal(before, f.Backing.Available); Assert.Equal(ReservationAmounts.Zero, f.Resources.Released);
        f.Publish(cancelFirst ? f.Command(f.Fill, f.Attribution) : f.Command(cancellation: f.Final, unused: f.Unused));
        Assert.Equal(f.Attribution.Consumed, f.Resources.Consumed); Assert.Equal(f.Unused.ProvenUnused, f.Resources.Released);
        Assert.Equal(f.Unused.Retained, f.Resources.Remaining); Assert.Single(f.State!.Fills);
    }

    [Fact]
    public void T08_FifthFillRequiresNewCompleteProof()
    {
        var f = new Fixture(); f.Publish(f.Command(f.Fill, f.Attribution));
        var fifth = f.Fill with { FillId = Guid.NewGuid(), Quantity = new(1), Revision = 4 };
        var attr = f.Attribution with { FillId = fifth.FillId, Quantity = fifth.Quantity, Consumed = A(2, 3, 5) };
        f.Publish(f.Command(fifth, attr)); var before = f.Backing.Available;
        f.Publish(f.Command(cancellation: f.Final, unused: f.Unused), EntryLifecycleStatus.Held);
        Assert.Equal(before, f.Backing.Available); Assert.Equal(ReservationAmounts.Zero, f.Resources.Released);
        var proof = f.Final with { EvidenceId = Guid.NewGuid(), FinalRevision = 6, FilledQuantity = new(5), CancelledQuantity = new(5),
            CoveredFillIds = new([f.Fill.FillId, fifth.FillId]) };
        var unused = f.Unused with { CancellationEvidenceId = proof.EvidenceId, ProvenUnused = f.Unused.ProvenUnused - attr.Consumed };
        f.Publish(f.Command(cancellation: proof, unused: unused));
        Assert.Equal(unused.ProvenUnused, f.Resources.Released); Assert.Equal(f.Attribution.Consumed + attr.Consumed, f.Resources.Consumed);
    }

    [Theory]
    [InlineData("missing")] [InlineData("quantity")] [InlineData("duplicateIds")] [InlineData("staleFillRevision")]
    [InlineData("effectiveBeforeFill")] [InlineData("cancelQuantity")] [InlineData("revision")]
    public void T10_IncompleteFinalEvidenceHolds(string field)
    {
        var f = new Fixture(); var proof = field switch {
            "missing" => f.Final with { CoveredFillIds = new([]) }, "quantity" => f.Final with { FilledQuantity = new(3) },
            "duplicateIds" => f.Final with { CoveredFillIds = new([f.Fill.FillId, f.Fill.FillId]) },
            "staleFillRevision" => f.Final with { FinalRevision = 1 },
            "effectiveBeforeFill" => f.Final with { EffectiveUtc = Origin.AddMinutes(3) },
            "revision" => f.Final with { FinalRevision = 0 }, _ => f.Final with { CancelledQuantity = new(7) } };
        var before = f.Backing.Available;
        f.Publish(f.Complete() with { Cancellation = proof }, EntryLifecycleStatus.Held);
        Assert.Equal(before, f.Backing.Available); Assert.Equal(f.Grant, f.Resources.Remaining);
        Assert.Single(f.State!.Fills); Assert.Single(f.State.CancellationEvidence); Assert.Single(f.Backing.Receipts);
    }

    [Theory]
    [InlineData("missing")] [InlineData("negative")] [InlineData("protected")] [InlineData("overlarge")]
    [InlineData("quantity")] [InlineData("revision")] [InlineData("spentMix")] [InlineData("retained")]
    [InlineData("profile")] [InlineData("epoch")] [InlineData("fillProtected")] [InlineData("overlap")]
    public void T11_InvalidAttributionRetainsObservationsWithoutPosting(string field)
    {
        var f = new Fixture(); var command = f.Complete();
        command = field switch {
            "missing" => command with { Attribution = null },
            "negative" => command with { Attribution = f.Attribution with { Consumed = A(-1, 19, 11) } },
            "protected" => command with { Unused = f.Unused with { ProvenUnused = A(43,29,17,1), Retained = A(27,31,25,36) } },
            "overlarge" => command with { Attribution = f.Attribution with { Consumed = A(102,19,11) } },
            "quantity" => command with { Attribution = f.Attribution with { Quantity = new(5) } },
            "revision" => command with { Unused = f.Unused with { AttributionRevision = Guid.Empty } },
            "spentMix" => command with { Unused = f.Unused with { ProvenUnused = f.Unused.ProvenUnused + f.Attribution.Consumed } },
            "profile" => command with { Attribution = f.Attribution with { Order = f.Order with { Epoch = f.Order.Epoch with { ProfileHash = new('B',64) } } } },
            "epoch" => command with { Unused = f.Unused with { Order = f.Order with { Epoch = f.Order.Epoch with { EpochId = Guid.NewGuid() } } } },
            "fillProtected" => command with { Attribution = f.Attribution with { Consumed = A(31,19,11,1) } },
            "overlap" => command with { Unused = f.Unused with { Retained = f.Unused.Retained + f.Unused.ProvenUnused } },
            _ => command with { Unused = f.Unused with { Retained = A(26,31,25,37) } } };
        var before = f.Backing.Available; f.Publish(command, EntryLifecycleStatus.Held);
        Assert.Single(f.State!.Fills); Assert.Equal(ReservationAmounts.Zero, f.Resources.Consumed);
        Assert.Equal(ReservationAmounts.Zero, f.Resources.Released); Assert.Equal(before, f.Backing.Available);
        Assert.Equal(EntryLifecycleStatus.Held, f.Backing.EntryReceipts[command.OperationId].Outcome);
    }

    [Theory]
    [InlineData("owner")] [InlineData("account")] [InlineData("venue")] [InlineData("order")] [InlineData("generation")]
    [InlineData("epoch")] [InlineData("profile")] [InlineData("version")] [InlineData("hash")]
    [InlineData("source")] [InlineData("parent")] [InlineData("stage")]
    public void T03_T10_T11_AlienFactsRejectBeforeMutation(string field)
    {
        var f = new Fixture(); var id = f.Order.Receipt.Identity; var order = f.Order;
        order = field switch {
            "order" => order with { OrderId = Guid.NewGuid() }, "generation" => order with { OrderGeneration = Guid.NewGuid() },
            "epoch" => order with { Epoch = order.Epoch with { EpochId = Guid.NewGuid() } },
            "profile" => order with { Epoch = order.Epoch with { ProfileId = Guid.NewGuid() } },
            "version" => order with { Epoch = order.Epoch with { ProfileVersion = 2 } },
            "hash" => order with { Epoch = order.Epoch with { ProfileHash = new('B',64) } }, _ => order };
        id = field switch {
            "owner" => id with { Owner = id.Owner with { UserId = Guid.NewGuid() } },
            "account" => id with { Owner = id.Owner with { AccountId = Guid.NewGuid() } },
            "venue" => id with { Owner = id.Owner with { VenueAccountId = Guid.NewGuid() } },
            "source" => id with { Signal = id.Signal with { SourceId = Guid.NewGuid() } },
            "parent" => id with { ParentTradeId = Guid.NewGuid() }, "stage" => id with { StageId = Guid.NewGuid() }, _ => id };
        if (id != f.Order.Receipt.Identity) order = order with { Receipt = EntryEligibilityTests.Receipt(id) };
        var command = f.Complete() with { Fill = f.Fill with { Order = order } };
        var tx = new OfflineReservationTransaction(f.Backing); var result = tx.StageEntry(command);
        Assert.Equal(EntryLifecycleStatus.Rejected, result.Status); Assert.True(tx.Commit());
        Assert.Empty(f.Backing.Entries); Assert.Empty(f.Backing.EntryReceipts); Assert.Single(f.Backing.Receipts); f.Conserve();
    }

    [Fact]
    public void T13_ReplayPrecedesCurrentVersionTimeAndDirectionAndPayloadConflicts()
    {
        var f = new Fixture(); var command = f.Complete(); var original = f.Publish(command).Receipt;
        f.Publish(f.Command()); f.Backing.Directions = AllowedDirections.ShortOnly;
        var count = f.Backing.Receipts.Count; var available = f.Backing.Available;
        var tx = new OfflineReservationTransaction(f.Backing);
        Assert.Same(original, tx.StageEntry(command).Receipt);
        Assert.Equal(EntryLifecycleStatus.Conflict, tx.StageEntry(command with { EvaluationUtc = Origin.AddDays(1) }).Status);
        Assert.True(tx.Commit()); Assert.Equal(count, f.Backing.Receipts.Count); Assert.Equal(available, f.Backing.Available);
        f.Publish(f.Command(f.Fill, f.Attribution, f.Final, f.Unused));
        Assert.Equal(count, f.Backing.Receipts.Count); Assert.Equal(available, f.Backing.Available); Assert.Single(f.State!.Fills);
    }

    [Theory]
    [InlineData(false)] [InlineData(true)]
    public async Task T14_ForcedFillCancelCompetitionAndFreshRetry(bool cancelWins)
    {
        var f = new Fixture(); var fill = f.Command(f.Fill, f.Attribution); var cancel = f.Command(cancellation: f.Final, unused: f.Unused);
        var first = new OfflineReservationTransaction(f.Backing); var second = new OfflineReservationTransaction(f.Backing);
        using var staged = new Barrier(2); using var winnerDone = new ManualResetEventSlim();
        var winner = Task.Run(() => { var r = first.StageEntry(cancelWins ? cancel : fill); Assert.NotNull(r.Receipt);
            Assert.True(staged.SignalAndWait(TimeSpan.FromSeconds(10))); Assert.True(first.Commit()); winnerDone.Set(); });
        var loser = Task.Run(() => { Assert.NotNull(second.StageEntry(cancelWins ? fill : cancel).Receipt);
            Assert.True(staged.SignalAndWait(TimeSpan.FromSeconds(10))); Assert.True(winnerDone.Wait(TimeSpan.FromSeconds(10))); Assert.False(second.Commit()); });
        await Task.WhenAll(winner, loser);
        f.Publish(f.Command(cancelWins ? f.Fill : null, cancelWins ? f.Attribution : null,
            cancelWins ? null : f.Final, cancelWins ? null : f.Unused));
        Assert.Equal(f.Unused.ProvenUnused, f.Resources.Released); Assert.Equal(f.Attribution.Consumed, f.Resources.Consumed);
        Assert.Equal(2, f.Backing.EntryReceipts.Count); f.Conserve();
    }

    [Fact]
    public async Task T14_MetadataOnlyPublicationContendsOnAccountCas()
    {
        var f = new Fixture(); var a = new OfflineReservationTransaction(f.Backing); var b = new OfflineReservationTransaction(f.Backing);
        var before = f.Backing.Version;
        using var staged = new Barrier(2); using var winnerDone = new ManualResetEventSlim();
        await Task.WhenAll(Task.Run(() => { a.StageEntry(f.Command()); Assert.True(staged.SignalAndWait(TimeSpan.FromSeconds(10)));
                Assert.True(a.Commit()); winnerDone.Set(); }),
            Task.Run(() => { b.StageEntry(f.Command()); Assert.True(staged.SignalAndWait(TimeSpan.FromSeconds(10)));
                Assert.True(winnerDone.Wait(TimeSpan.FromSeconds(10))); Assert.False(b.Commit()); }));
        Assert.Equal(before+1, f.Backing.Version); Assert.Single(f.Backing.EntryReceipts); Assert.Single(f.Backing.Receipts); f.Conserve();
    }

    [Theory]
    [InlineData("State")] [InlineData("Receipt")] [InlineData("Availability")] [InlineData("EntryState")]
    [InlineData("EntryReceipt")] [InlineData("otherParticipant")]
    public void T15_EveryPartialMutationRollsBackWholeCaller(string failAt)
    {
        var f = new Fixture(); var before = f.Backing.Available; var states = f.Backing.States; var receipts = f.Backing.Receipts;
        var command = f.Complete(); var tx = new OfflineReservationTransaction(f.Backing) { FinancialMarker = true };
        tx.AfterStageMutation = mutation => { if (mutation.ToString() == failAt) throw new InvalidOperationException("injected"); };
        if (failAt == "otherParticipant") { tx.StageEntry(command); Assert.Throws<InvalidOperationException>(() => tx.Commit(() => throw new InvalidOperationException("other"))); }
        else { Assert.Throws<InvalidOperationException>(() => tx.StageEntry(command)); Assert.False(tx.Commit()); }
        Assert.Same(states, f.Backing.States); Assert.Same(receipts, f.Backing.Receipts); Assert.Empty(f.Backing.EntryReceipts);
        Assert.Empty(f.Backing.Entries); Assert.Equal(before, f.Backing.Available); Assert.False(f.Backing.FinancialMarker);
        Assert.Equal(f.Grant, f.Resources.Remaining); f.Publish(command); Assert.Equal(3, f.Backing.Receipts.Count);
    }

    [Theory]
    [InlineData("entryStage")] [InlineData("reservationStage")] [InlineData("resolve")] [InlineData("commit")]
    [InlineData("rollback")] [InlineData("fact")]
    public void T16_ReentryRejectsAndCannotPublish(string operation)
    {
        var f = new Fixture(); var tx = new OfflineReservationTransaction(f.Backing); var command = f.Complete(); var invoked = false;
        tx.AfterStageMutation = mutation => {
            if (mutation != OfflineStageMutation.EntryState) return;
            invoked = true;
            switch (operation) {
                case "entryStage": tx.StageEntry(command); break;
                case "reservationStage": new ReservationParticipant().Stage(tx, f.Admission); break;
                case "resolve": tx.ResolveEntry(f.Order, command.OperationId); break;
                case "commit": tx.Commit(); break; case "rollback": tx.Rollback(); break; default: tx.FinancialMarker = true; break;
            }
        };
        Assert.Throws<InvalidOperationException>(() => tx.StageEntry(command)); Assert.True(invoked); Assert.False(tx.Commit());
        Assert.Empty(f.Backing.Entries); Assert.Empty(f.Backing.EntryReceipts); Assert.Equal(f.Grant, f.Resources.Remaining); f.Conserve();
    }

    [Theory]
    [InlineData("fence")] [InlineData("localVersion")] [InlineData("lifecycleVersion")]
    public void T16_StalePreparedPlansCannotPublish(string change)
    {
        var f = new Fixture(); var tx = new OfflineReservationTransaction(f.Backing); var command = f.Complete();
        var plan = EntryLifecyclePlan.Prepare(tx.ResolveEntry(f.Order, command.OperationId), command).Plan!;
        if (change == "fence") f.Backing.Fence++;
        else tx.StageEntry(f.Command());
        var result = tx.StageEntry(plan); Assert.Contains(result.Status, new[] { EntryLifecycleStatus.Rejected, EntryLifecycleStatus.Conflict });
        tx.Rollback(); Assert.Empty(f.Backing.Entries); Assert.Single(f.Backing.Receipts); Assert.Equal(f.Grant, f.Resources.Remaining);
        Assert.Empty(typeof(EntryLifecyclePlan).GetConstructors());
    }

    [Fact]
    public void T16_DetachedPublicationAndInputCollectionsCannotMutateHistory()
    {
        var f = new Fixture(); var ids = new[] { f.Fill.FillId }; var proof = f.Final with { CoveredFillIds = new(ids) };
        ids[0] = Guid.NewGuid(); Assert.Equal(f.Fill.FillId, proof.CoveredFillIds[0]);
        var retained = f.Backing.Entries; var retainedReceipts = f.Backing.EntryReceipts;
        f.Publish(f.Complete() with { Cancellation = proof }); retained.Clear(); retainedReceipts.Clear();
        Assert.Single(f.Backing.Entries); Assert.Single(f.Backing.EntryReceipts); Assert.Single(f.State!.Fills);
        Assert.All(typeof(EntryLifecyclePlan).GetProperties(), p => Assert.Null(p.SetMethod));
    }

    [Fact]
    public void T17_ReleasedResourcesDoNotRecycleLifetimeParentGrant()
    {
        var f = new Fixture(); f.Publish(f.Complete()); f.Backing.ParentRiskCeiling = f.Grant.Risk;
        var second = f.Admission with { OperationId = Guid.NewGuid(), Identity = f.Admission.Identity with { StageId = Guid.NewGuid(), ReservationId = Guid.NewGuid() }, Amounts = A(1,1,1,1) };
        var tx = new OfflineReservationTransaction(f.Backing);
        Assert.Equal("parent-risk", new ReservationParticipant().Stage(tx, second).Reason); tx.Rollback();
        Assert.Single(f.Backing.States); Assert.Equal(f.Unused.ProvenUnused, f.Resources.Released); f.Conserve();
    }

    [Fact]
    public void T18_ReconstructedFactsReplayAndContradictionAfterReleaseLatchesHold()
    {
        var f = new Fixture(); var command = f.Complete(); f.Publish(command); var before = f.Backing.Available;
        var copy = command with { Cancellation = f.Final with { CoveredFillIds = new(f.Final.CoveredFillIds) } };
        var tx = new OfflineReservationTransaction(f.Backing); Assert.Equal(EntryLifecycleStatus.Replay, tx.StageEntry(copy).Status); tx.Rollback();
        var extra = f.Fill with { FillId = Guid.NewGuid(), Quantity = new(1), Revision = 4 };
        f.Publish(f.Command(extra), EntryLifecycleStatus.Held);
        Assert.True(f.State!.PermanentHold); Assert.Equal(2, f.State.Fills.Count);
        Assert.Equal(before, f.Backing.Available); Assert.Equal(f.Attribution.Consumed, f.Resources.Consumed);
        Assert.Equal(f.Unused.ProvenUnused, f.Resources.Released);
        f.Publish(f.Command(), EntryLifecycleStatus.Held); Assert.True(f.State.PermanentHold); f.Conserve();
    }

    [Theory]
    [InlineData(false)] [InlineData(true)]
    public void T10_AlteredFillAndOverfillAreRetainedInPermanentHold(bool overfill)
    {
        var f = new Fixture(); f.Publish(f.Command(f.Fill, f.Attribution));
        var changed = f.Fill with { FillId = overfill ? Guid.NewGuid() : f.Fill.FillId, Quantity = new(11) };
        f.Publish(f.Command(changed), EntryLifecycleStatus.Held);
        Assert.True(f.State!.PermanentHold); Assert.Equal(2, f.State.Fills.Count);
        Assert.Equal(f.Attribution.Consumed, f.Resources.Consumed); Assert.Equal(ReservationAmounts.Zero, f.Resources.Released); f.Conserve();
    }

    [Fact]
    public void T12_NonproportionalFillPartitionsConserveSameExactGrant()
    {
        var f = new Fixture(true); var original = f.Attribution.Consumed;
        var first = f.Fill with { Quantity = new(1) };
        var second = f.Fill with { FillId = Guid.NewGuid(), Quantity = new(3), Revision = 3 };
        var a = f.Attribution with { Quantity = first.Quantity, Consumed = A(7,3,2) };
        var b = f.Attribution with { FillId = second.FillId, Quantity = second.Quantity, Consumed = original - a.Consumed };
        f.Publish(f.Command(first, a)); f.Publish(f.Command(second, b));
        var proof = f.Final with { CoveredFillIds = new([first.FillId, second.FillId]) };
        f.Publish(f.Command(cancellation: proof, unused: f.Unused));
        Assert.Equal(original, f.Resources.Consumed); Assert.Equal(f.Unused.ProvenUnused, f.Resources.Released);
        Assert.Equal(f.Unused.Retained, f.Resources.Remaining); Assert.Equal(2, f.State!.Fills.Count); f.Conserve();
    }

    [Theory]
    [InlineData("State")] [InlineData("Receipt")] [InlineData("Availability")]
    public void T15_FailureInsideSecondFinancialEffectRollsBackEarlierConsumption(string mutation)
    {
        var f = new Fixture(); var tx = new OfflineReservationTransaction(f.Backing); var seen = 0;
        tx.AfterStageMutation = point => { if (point.ToString() == mutation && ++seen == 2) throw new InvalidOperationException("second effect"); };
        Assert.Throws<InvalidOperationException>(() => tx.StageEntry(f.Complete())); Assert.Equal(2, seen); Assert.False(tx.Commit());
        Assert.Single(f.Backing.Receipts); Assert.Empty(f.Backing.EntryReceipts); Assert.Empty(f.Backing.Entries);
        Assert.Equal(f.Grant, f.Resources.Remaining); f.Conserve();
    }

    [Theory]
    [InlineData("entryStage")] [InlineData("reservationStage")] [InlineData("resolve")]
    [InlineData("commit")] [InlineData("rollback")] [InlineData("fact")]
    public void T16_ValidationReentryAbortsWholeCaller(string operation)
    {
        var f = new Fixture(); var tx = new OfflineReservationTransaction(f.Backing); var c = f.Complete(); tx.StageEntry(c);
        Assert.Throws<InvalidOperationException>(() => tx.Commit(() => {
            switch(operation) {
                case "entryStage": tx.StageEntry(c); break;
                case "reservationStage": new ReservationParticipant().Stage(tx, f.Admission); break;
                case "resolve": tx.ResolveEntry(f.Order, c.OperationId); break;
                case "commit": tx.Commit(); break; case "rollback": tx.Rollback(); break; default: tx.FinancialMarker = true; break;
            }
        }));
        Assert.Empty(f.Backing.Entries); Assert.Empty(f.Backing.EntryReceipts); Assert.Single(f.Backing.Receipts);
        Assert.Equal(f.Grant, f.Resources.Remaining); Assert.Throws<InvalidOperationException>(() => tx.StageEntry(c)); f.Conserve();
    }

    [Fact]
    public void T18_ChangedFinalEvidenceIsRetainedAfterReleaseWithoutRepair()
    {
        var f = new Fixture(); f.Publish(f.Complete()); var before = f.Backing.Available;
        var revised = f.Final with { EvidenceId = Guid.NewGuid(), FinalRevision = 6, FilledQuantity = new(5), CancelledQuantity = new(5) };
        f.Publish(f.Command(cancellation: revised), EntryLifecycleStatus.Held);
        Assert.True(f.State!.PermanentHold); Assert.Equal(2, f.State.CancellationEvidence.Count);
        Assert.Equal(before, f.Backing.Available); Assert.Equal(f.Unused.ProvenUnused, f.Resources.Released); f.Conserve();
    }

    [Fact]
    public void T11_PinnedUnusedRevisionCannotReclassifyRetainedResources()
    {
        var f = new Fixture(); f.Publish(f.Complete()); var before = f.Backing.Available;
        var changed = f.Unused with { AttributionRevision = Guid.NewGuid(), ProvenUnused = f.Unused.ProvenUnused + A(1,1,1), Retained = f.Unused.Retained - A(1,1,1) };
        f.Publish(f.Command(unused: changed), EntryLifecycleStatus.Held);
        Assert.True(f.State!.PermanentHold); Assert.Equal(before, f.Backing.Available); Assert.Equal(f.Unused.ProvenUnused, f.Resources.Released); f.Conserve();
    }

    [Fact]
    public void T16_UnrelatedFinancialEffectsAfterLifecycleStagingCannotPublishInconsistentHistory()
    {
        var f = new Fixture(); var tx = new OfflineReservationTransaction(f.Backing); tx.StageEntry(f.Command());
        var change = f.Admission with { OperationId = Guid.NewGuid(), ExpectedVersion = f.Resources.Version,
            ExpectedHead = f.Resources.Head, Kind = ReservationChangeKind.Consume, Amounts = A(1,2,3) };
        Assert.Equal(ReservationStageStatus.Prepared, new ReservationParticipant().Stage(tx, change).Status);
        Assert.Throws<InvalidOperationException>(() => tx.Commit());
        Assert.Empty(f.Backing.Entries); Assert.Single(f.Backing.Receipts); Assert.Equal(f.Grant, f.Resources.Remaining); f.Conserve();
    }

    [Fact]
    public void T05_MissingAttributionAndBackwardClockRetainFillUntilExactAttributionArrives()
    {
        var f = new Fixture(); f.Publish(f.Command());
        f.Publish(f.Command(f.Fill) with { EvaluationUtc = Origin.AddMinutes(2) }, EntryLifecycleStatus.Held);
        Assert.Single(f.State!.Fills); Assert.Equal(EntryEligibility.HeldInvalidChronology, f.State.Eligibility.Eligibility);
        Assert.False(f.State.CanEnter); Assert.Equal(ReservationAmounts.Zero, f.Resources.Consumed);
        f.Publish(f.Command(attribution: f.Attribution)); Assert.Single(f.State.Fills);
        Assert.Equal(f.Attribution.Consumed, f.Resources.Consumed); Assert.True(f.State.Eligibility.ExpirationLatched); f.Conserve();
    }

    [Fact]
    public void T13_UnusedEffectIdsRemainReservedAcrossMetadataOnlyCommands()
    {
        var f = new Fixture(); var c = f.Command(); f.Publish(c);
        var conflict = f.Command(f.Fill,f.Attribution) with { ConsumeOperationId = c.ConsumeOperationId };
        var tx = new OfflineReservationTransaction(f.Backing);
        Assert.Equal(EntryLifecycleStatus.Conflict, tx.StageEntry(conflict).Status); tx.Rollback();
        Assert.Single(f.Backing.EntryReceipts); Assert.Single(f.Backing.Receipts); f.Conserve();
    }

    [Fact]
    public void T18_ReconstructedCallerSnapshotRetainsOriginalReceiptsAndAccounting()
    {
        var f = new Fixture(); var command = f.Complete(); f.Publish(command);
        var old = f.Backing;
        var reconstructed = new OfflineReservationBacking(old.Owner, old.Available, old.Directions, old.ParentRiskCeiling, old.AccountingDomain)
        {
            Version = old.Version, Fence = old.Fence, States = new(old.States), Receipts = new(old.Receipts),
            Entries = new(old.Entries), EntryReceipts = new(old.EntryReceipts)
        };
        var tx = new OfflineReservationTransaction(reconstructed);
        var result = tx.StageEntry(command with { Order = f.Order with { Receipt = f.Order.Receipt with { } },
            Cancellation = f.Final with { CoveredFillIds = new(f.Final.CoveredFillIds) } });
        Assert.Equal(EntryLifecycleStatus.Replay, result.Status); Assert.True(tx.Commit());
        var state = reconstructed.Entries[f.Order.Receipt.Identity.ReservationId];
        Assert.Equal(Origin, state.Eligibility.Receipt.ReceivedUtc); Assert.Equal(Origin.AddMinutes(30), state.Eligibility.Receipt.DeadlineUtc);
        Assert.Equal(f.Fill, Assert.Single(state.Fills)); Assert.Equal(new QuantityUnits(6), Assert.Single(state.CancellationEvidence).CancelledQuantity);
        Assert.Equal(f.Attribution.Consumed, state.Consumed); Assert.Equal(f.Unused.ProvenUnused, state.Released);
        Assert.Equal(f.Grant.ProtectedClose, reconstructed.States[f.Order.Receipt.Identity.ReservationId].Remaining.ProtectedClose);
        Assert.Equal(old.Available, reconstructed.Available); Assert.Equal(3, reconstructed.Receipts.Count); Assert.Single(reconstructed.EntryReceipts);
    }

    [Theory]
    [InlineData("missingPosition")] [InlineData("leaseTimeout")] [InlineData("flatFlag")]
    public void T06_LocalAbsenceTimeoutAndFlatFlagsCannotEstablishCancellation(string claim)
    {
        var f = new Fixture(); var tx = new OfflineReservationTransaction(f.Backing)
        { HasDependentExposure = claim != "missingPosition", ReleaseAuthority = UnusedReleaseAuthority.ConfirmedFlat };
        var c = f.Command(unused: f.Unused); var result = tx.StageEntry(c);
        Assert.Equal(EntryLifecycleStatus.Held, result.Status); Assert.True(tx.Commit());
        Assert.Single(f.Backing.Receipts); Assert.Equal(f.Grant, f.Resources.Remaining);
        Assert.Equal(ReservationAmounts.Zero, f.Resources.Released); Assert.Null(f.State!.CancellationEvidence.FirstOrDefault()); f.Conserve();
    }

    [Fact]
    public void T10_StaleProofAfterNewerIncompleteProofCannotRelease()
    {
        var f = new Fixture();
        var latest = f.Final with { EvidenceId = Guid.NewGuid(), FinalRevision = 9, FilledQuantity = new(5), CancelledQuantity = new(5) };
        f.Publish(f.Command(f.Fill, f.Attribution, latest), EntryLifecycleStatus.Held);
        f.Publish(f.Command(cancellation: f.Final, unused: f.Unused), EntryLifecycleStatus.Held);
        Assert.Equal(2, f.State!.CancellationEvidence.Count); Assert.Equal(f.Grant, f.Resources.Remaining); Assert.Single(f.Backing.Receipts); f.Conserve();
    }

    [Fact]
    public void T16_AccountChangeAfterPreparationAndFenceChangeAfterStagingLosePublication()
    {
        var f = new Fixture(); var stale = new OfflineReservationTransaction(f.Backing); var command = f.Complete();
        var plan = EntryLifecyclePlan.Prepare(stale.ResolveEntry(f.Order, command.OperationId), command).Plan!;
        f.Publish(f.Command());
        Assert.Equal(EntryLifecycleStatus.Staged, stale.StageEntry(plan).Status); Assert.False(stale.Commit());
        Assert.Equal(f.Grant, f.Resources.Remaining); Assert.Single(f.Backing.EntryReceipts);
        var fenced = new OfflineReservationTransaction(f.Backing); fenced.StageEntry(f.Complete()); f.Backing.Fence++;
        Assert.False(fenced.Commit()); Assert.Equal(f.Grant, f.Resources.Remaining); Assert.Single(f.Backing.EntryReceipts); f.Conserve();
    }

    [Fact]
    public void T05_ExecutionAfterExpiryAndCancellationRequestStillConsumesExactlyOnce()
    {
        var f = new Fixture();
        f.Publish(f.Command(cancellation: f.Final with { Kind = EntryCancellationKind.Requested, EvidenceId = Guid.NewGuid() }) with { EvaluationUtc = Origin.AddMinutes(29) });
        f.Publish(f.Command());
        var late = f.Fill with { ExecutedUtc = Origin.AddMinutes(32) };
        var proof = f.Final with { EffectiveUtc = Origin.AddMinutes(40) };
        f.Publish(f.Command(late, f.Attribution, proof, f.Unused) with { EvaluationUtc = Origin.AddMinutes(41) });
        Assert.Equal(late, Assert.Single(f.State!.Fills)); Assert.False(f.State.CanEnter);
        Assert.Equal(f.Attribution.Consumed, f.Resources.Consumed); Assert.Equal(f.Unused.ProvenUnused, f.Resources.Released);
        f.Publish(f.Command(late, f.Attribution)); Assert.Equal(3, f.Backing.Receipts.Count); f.Conserve();
    }

    [Fact]
    public void T11_AlteredDuplicateAttributionCannotConsumeAgain()
    {
        var f = new Fixture(); f.Publish(f.Command(f.Fill,f.Attribution));
        f.Publish(f.Command(attribution: f.Attribution with { AttributionRevision = Guid.NewGuid(), Consumed = A(32,20,12) }), EntryLifecycleStatus.Held);
        Assert.True(f.State!.PermanentHold); Assert.Equal(2, f.State.Attributions.Count);
        Assert.Equal(f.Attribution.Consumed, f.Resources.Consumed); Assert.Equal(ReservationAmounts.Zero, f.Resources.Released);
        Assert.Equal(2, f.Backing.Receipts.Count); f.Conserve();
    }

    [Fact]
    public void T10_ContradictoryFinalRevisionRetainsBothFactsAndReleasesNothing()
    {
        var f = new Fixture(); f.Publish(f.Command(cancellation: f.Final), EntryLifecycleStatus.Held);
        var contradictory = f.Final with { EvidenceId = Guid.NewGuid(), FilledQuantity = new(5), CancelledQuantity = new(5) };
        f.Publish(f.Command(f.Fill,f.Attribution,contradictory,f.Unused), EntryLifecycleStatus.Held);
        Assert.True(f.State!.PermanentHold); Assert.Equal(2, f.State.CancellationEvidence.Count);
        Assert.Single(f.State.Fills); Assert.Equal(f.Grant, f.Resources.Remaining); Assert.Single(f.Backing.Receipts); f.Conserve();
    }
}
