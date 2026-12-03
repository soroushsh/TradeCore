using System.Numerics;
using TradeCore.Application.FinancialArithmetic;
using TradeCore.Application.FinancialArithmetic.Reservations;

namespace TradeCore.UnitTests;

public sealed class EntryAttributionPinRemediationTests
{
    private static readonly DateTimeOffset Origin = EntryEligibilityTests.Origin;
    private static ReservationAmounts A(BigInteger m, BigInteger r, BigInteger l, BigInteger p = default) => new(new(m), new(r), l, p);
    private sealed class Fixture
    {
        internal OfflineReservationBacking Backing;
        internal readonly EntryOrderFacts Order;
        internal readonly ReservationAmounts Grant;
        internal readonly EntryFillFact Fill;
        internal readonly EntryResourceAttribution Attribution;
        internal readonly EntryCancellationEvidence Final;
        internal readonly EntryUnusedAttribution Unused;
        internal readonly BigInteger Scale;
        internal Fixture(bool huge = false)
        {
            Scale = huge ? BigInteger.Pow(10, 80) : 1;
            var identity = EntryEligibilityTests.Identity();
            var receipt = EntryEligibilityTests.Receipt(identity);
            var epoch = new ReservationEpoch(Guid.NewGuid(), Guid.NewGuid(), 1, new('A', 64));
            var domain = new ReservationAccountingDomain(epoch.ProfileId, 1, epoch.ProfileHash);
            Grant = A(101*Scale,79*Scale,53*Scale,37*Scale);
            Backing = new(identity.Owner,A(1000*Scale,900*Scale,800*Scale,700*Scale),AllowedDirections.Both,new(1000*Scale),domain);
            var tx = new OfflineReservationTransaction(Backing);
            Assert.Equal(ReservationStageStatus.Prepared,new ReservationParticipant().Stage(tx,
                new(receipt.OriginOperationId,identity,epoch,0,Guid.Empty,ReservationChangeKind.Admit,Grant)).Status);
            Assert.True(tx.Commit());
            Order = new(receipt,epoch,Guid.NewGuid(),Guid.NewGuid(),new(10));
            Fill = new(Order,Guid.NewGuid(),2,new(4),Origin.AddMinutes(4),Guid.NewGuid());
            Attribution = new(Order,Fill.FillId,Fill.Quantity,Guid.NewGuid(),A(31*Scale,19*Scale,11*Scale));
            Final = new(Order,Guid.NewGuid(),Guid.NewGuid(),EntryCancellationKind.Final,5,Origin.AddMinutes(6),new(4),new(6),new([Fill.FillId]));
            Unused = new(Order,Final.EvidenceId,Guid.NewGuid(),A(43*Scale,29*Scale,17*Scale),A(27*Scale,31*Scale,25*Scale,37*Scale));
        }
        internal EntryLifecycleState? State => Backing.Entries.GetValueOrDefault(Order.Receipt.Identity.ReservationId);
        internal ReservationAccountState Resources => Backing.States[Order.Receipt.Identity.ReservationId];
        internal EntryLifecycleCommand Command(EntryUnusedAttribution? unused = null, EntryCancellationEvidence? proof = null,
            EntryFillFact? fill = null, EntryResourceAttribution? attribution = null) =>
            new(Guid.NewGuid(),Guid.NewGuid(),Guid.NewGuid(),Order,State?.Version ?? 0,State?.Head ?? Guid.Empty,
                Origin.AddMinutes(31),fill,attribution,proof,unused);
        internal EntryLifecycleCommand Complete() => Command(Unused,Final,Fill,Attribution);
        internal EntryLifecycleResult Publish(EntryLifecycleCommand c)
        {
            var tx = new OfflineReservationTransaction(Backing); var result = tx.StageEntry(c);
            Assert.True(result.Status is EntryLifecycleStatus.Staged or EntryLifecycleStatus.Held or EntryLifecycleStatus.Replay);
            Assert.True(tx.Commit()); Conserve(); return result;
        }
        internal EntryUnusedAttribution Alien() => Unused with { CancellationEvidenceId = Guid.NewGuid() };
        internal EntryUnusedAttribution Reclassify(ReservationAmounts? delta = null) => Unused with {
            AttributionRevision = Guid.NewGuid(), ProvenUnused = Unused.ProvenUnused + (delta ?? A(Scale,Scale,Scale)),
            Retained = Unused.Retained - (delta ?? A(Scale,Scale,Scale)) };
        internal void Conserve()
        {
            Assert.Equal(Grant,Resources.Consumed+Resources.Released+Resources.Remaining);
            Assert.True(Resources.Remaining.IsNonnegative); Assert.True(Backing.Available.IsNonnegative);
            Assert.Equal(Grant.ProtectedClose,Resources.Remaining.ProtectedClose);
            Assert.Equal(Grant.Risk.Value,Backing.States.Values.Aggregate(BigInteger.Zero,(s,x)=>s+x.Granted.Risk.Value));
            if(State is {} s) { Assert.Equal(Resources.Consumed,s.Consumed); Assert.Equal(Resources.Released,s.Released); }
        }
    }

    [Fact]
    public void B1_R01_ExactThreeCommandPostReleaseReproduction()
    {
        var f = new Fixture(); f.Publish(f.Complete()); var before = f.Backing.Available;
        Assert.Equal(A(43,29,17),f.Resources.Released); Assert.Equal(A(27,31,25,37),f.Resources.Remaining);
        Assert.Equal(EntryLifecycleStatus.Held,f.Publish(f.Command(f.Alien())).Status);
        var attempted = f.Publish(f.Command(f.Reclassify()));
        // Assert actual published financial state first: this fails with (44,30,18,0) before correction.
        Assert.Equal(A(43,29,17),f.Resources.Released);
        Assert.Equal(A(27,31,25,37),f.Resources.Remaining); Assert.Equal(before,f.Backing.Available);
        Assert.Equal(f.Unused,f.State!.Unused); Assert.True(f.State.ReconciliationRequired);
        Assert.Equal(EntryLifecycleStatus.Held,attempted.Status); Assert.Equal(3,f.Backing.Receipts.Count);
    }

    private static void AssertPinned(Fixture f, ReservationAmounts available)
    {
        Assert.Equal(f.Unused,f.State!.Unused); Assert.Contains(f.Unused,f.State.ValidatedUnusedHistory);
        Assert.Equal(f.Attribution.Consumed,f.Resources.Consumed); Assert.Equal(f.Unused.ProvenUnused,f.Resources.Released);
        Assert.Equal(f.Unused.Retained,f.Resources.Remaining); Assert.Equal(available,f.Backing.Available);
        Assert.True(f.State.ReconciliationRequired); Assert.False(f.State.CanEnter); f.Conserve();
    }

    [Fact]
    public void B1_R02_ValidatedZeroReleasePinCannotBeErasedBeforeFinancialEffects()
    {
        var f = new Fixture(); var before = f.Backing.Available;
        var proof = f.Final with { FilledQuantity = new(0),CancelledQuantity = new(10),CoveredFillIds = new([]) };
        var pin = f.Unused with { ProvenUnused = ReservationAmounts.Zero,Retained = f.Grant };
        Assert.Equal(EntryLifecycleStatus.Staged,f.Publish(f.Command(pin,proof)).Status);
        Assert.Equal(pin,f.State!.Unused); Assert.Single(f.Backing.Receipts);
        f.Publish(f.Command(pin with { CancellationEvidenceId = Guid.NewGuid() }));
        var attempt = pin with { AttributionRevision = Guid.NewGuid(),ProvenUnused = A(1,2,3),Retained = f.Grant-A(1,2,3) };
        Assert.Equal(EntryLifecycleStatus.Held,f.Publish(f.Command(attempt)).Status);
        Assert.Equal(pin,f.State.Unused); Assert.Equal(f.Grant,f.Resources.Remaining);
        Assert.Equal(ReservationAmounts.Zero,f.Resources.Released); Assert.Equal(before,f.Backing.Available);
        Assert.True(f.State.PermanentHold); Assert.Equal(3,f.State.UnusedObservations.Count); Assert.Single(f.Backing.Receipts);
    }

    [Fact]
    public void B1_R03_MultipleUnrelatedCandidatesAndMetadataCannotClearHold()
    {
        var f = new Fixture(); f.Publish(f.Complete()); var before = f.Backing.Available;
        for(var i=0;i<3;i++) Assert.Equal(EntryLifecycleStatus.Held,f.Publish(f.Command(f.Alien())).Status);
        Assert.Equal(EntryLifecycleStatus.Held,f.Publish(f.Command()).Status);
        Assert.Equal(EntryLifecycleStatus.Held,f.Publish(f.Command(f.Unused)).Status);
        Assert.Equal(EntryLifecycleStatus.Held,f.Publish(f.Command(f.Reclassify())).Status);
        Assert.Equal(5,f.State!.UnusedObservations.Count); AssertPinned(f,before);
    }

    [Theory]
    [InlineData("missing")] [InlineData("revision")] [InlineData("amount")] [InlineData("proof")] [InlineData("order")]
    public void B1_R04_MissingIncompleteOrMismatchedCandidatePreservesPin(string kind)
    {
        var f = new Fixture(); f.Publish(f.Complete()); var before = f.Backing.Available;
        var candidate = kind switch {
            "missing" => null, "revision" => f.Unused with { AttributionRevision = Guid.Empty },
            "amount" => f.Unused with { ProvenUnused = null! }, "proof" => f.Alien(),
            _ => f.Unused with { Order = f.Order with { OrderGeneration = Guid.NewGuid() } } };
        var result = f.Publish(f.Command(candidate));
        Assert.Equal(f.Unused,f.State!.Unused); Assert.Equal(before,f.Backing.Available);
        Assert.Equal(f.Unused.ProvenUnused,f.Resources.Released); Assert.Single(f.State.ValidatedUnusedHistory);
        if(candidate is not null) {
            Assert.Equal(EntryLifecycleStatus.Held,result.Status); Assert.Contains(candidate,f.State.UnusedObservations);
            Assert.Equal(EntryLifecycleStatus.Held,f.Publish(f.Command()).Status); AssertPinned(f,before);
        }
    }

    [Fact]
    public void B1_R05_RevisionChangeAfterHeldCommandCannotBypassHistory()
    {
        var f = new Fixture(); f.Publish(f.Complete()); var before = f.Backing.Available;
        f.Publish(f.Command(f.Alien()));
        f.Publish(f.Command(f.Unused with { AttributionRevision = Guid.NewGuid() }));
        Assert.True(f.State!.PermanentHold); f.Publish(f.Command(f.Reclassify())); AssertPinned(f,before);
        Assert.Single(f.State.ValidatedUnusedHistory);
    }

    [Fact]
    public void B1_R06_ReconstructedImmutableStateAndReplayRetainCanonicalHistory()
    {
        var f = new Fixture(); var complete = f.Complete(); f.Publish(complete); f.Publish(f.Command(f.Alien()));
        var old = f.Backing; var before = old.Available; var state = f.State!;
        f.Backing = new(old.Owner,old.Available,old.Directions,old.ParentRiskCeiling,old.AccountingDomain) {
            Version = old.Version,Fence = old.Fence,States = new(old.States),Receipts = new(old.Receipts),
            Entries = new(old.Entries),EntryReceipts = new(old.EntryReceipts) };
        f.Backing.Entries[f.Order.Receipt.Identity.ReservationId] = state with {
            Unused = state.Unused! with { }, UnusedObservations = new(state.UnusedObservations),
            ValidatedUnusedHistory = new(state.ValidatedUnusedHistory) };
        Assert.Equal(EntryLifecycleStatus.Replay,f.Publish(complete).Status);
        Assert.Equal(state,f.State); Assert.Equal(EntryLifecycleStatus.Held,f.Publish(f.Command(f.Reclassify())).Status);
        AssertPinned(f,before); Assert.Equal(2,old.EntryReceipts.Count);
    }

    [Theory]
    [InlineData(1,0,0)] [InlineData(0,2,0)] [InlineData(0,0,3)] [InlineData(1,2,3)]
    public void B1_R07_IndependentAndUnequalDimensionsCannotBeReclassified(int m,int r,int l)
    {
        var f = new Fixture(); f.Publish(f.Complete()); var before = f.Backing.Available;
        f.Publish(f.Command(f.Alien())); f.Publish(f.Command(f.Reclassify(A(m,r,l)))); AssertPinned(f,before);
    }

    [Fact]
    public void B1_R08_LargeExactValuesPreserveAllNativeUnits()
    {
        var f = new Fixture(true); f.Publish(f.Complete()); var before = f.Backing.Available;
        f.Publish(f.Command(f.Alien())); f.Publish(f.Command(f.Reclassify(A(1,2,3))));
        Assert.Equal(BigInteger.Pow(10,80)*43,f.Resources.Released.Margin.Value); AssertPinned(f,before);
    }

    [Fact]
    public void B1_R09_ProtectedCloseNeverBecomesReleaseAuthority()
    {
        var f = new Fixture(); f.Publish(f.Complete()); var before = f.Backing.Available;
        f.Publish(f.Command(f.Alien()));
        f.Publish(f.Command(f.Reclassify(A(0,0,0,1))));
        Assert.Equal(new BigInteger(37),f.Resources.Remaining.ProtectedClose);
        Assert.Equal(BigInteger.Zero,f.Resources.Released.ProtectedClose); AssertPinned(f,before);
    }

    [Fact]
    public void B1_R10_HeldReceiptsNeverPublishFinancialSuccessOrEffectReceipts()
    {
        var f = new Fixture(); f.Publish(f.Complete()); var before = f.Backing.Available;
        var accountVersion = f.Backing.Version; var resourceVersion = f.Resources.Version;
        foreach(var c in new[]{f.Command(f.Alien())}) {
            Assert.Equal(EntryLifecycleStatus.Held,f.Publish(c).Status);
            Assert.Equal(EntryLifecycleStatus.Held,f.Backing.EntryReceipts[c.OperationId].Outcome);
            Assert.False(f.Backing.Receipts.ContainsKey(c.ConsumeOperationId)); Assert.False(f.Backing.Receipts.ContainsKey(c.ReleaseOperationId));
        }
        var attempt = f.Command(f.Reclassify()); Assert.Equal(EntryLifecycleStatus.Held,f.Publish(attempt).Status);
        Assert.False(f.Backing.Receipts.ContainsKey(attempt.ReleaseOperationId)); Assert.Equal(resourceVersion,f.Resources.Version);
        Assert.Equal(accountVersion+2,f.Backing.Version); Assert.Equal(3,f.Backing.Receipts.Count); AssertPinned(f,before);
    }

    [Fact]
    public void B1_R11_OriginalReplayIsReceiptFirstAndChangedPayloadConflicts()
    {
        var f = new Fixture(); var c = f.Complete(); f.Publish(c); f.Publish(f.Command(f.Alien()));
        var before = f.Backing.Available; var version = f.Backing.Version; var state = f.State;
        Assert.Equal(EntryLifecycleStatus.Replay,f.Publish(c).Status); Assert.Equal(version,f.Backing.Version);
        var tx = new OfflineReservationTransaction(f.Backing);
        Assert.Equal(EntryLifecycleStatus.Conflict,tx.StageEntry(c with { Unused = f.Reclassify() }).Status); Assert.True(tx.Commit());
        Assert.Equal(state,f.State); AssertPinned(f,before);
    }

    [Fact]
    public void B1_R12_DelayedAttributionAndNewerCompleteProofRemainUsable()
    {
        var f = new Fixture();
        Assert.Equal(EntryLifecycleStatus.Held,f.Publish(f.Command(f.Unused,f.Final)).Status);
        Assert.Null(f.State!.Unused); Assert.Empty(f.State.ValidatedUnusedHistory);
        Assert.Equal(EntryLifecycleStatus.Held,f.Publish(f.Command(fill:f.Fill)).Status);
        Assert.Equal(EntryLifecycleStatus.Staged,f.Publish(f.Command(attribution:f.Attribution)).Status);
        Assert.Equal(f.Unused,f.State.Unused); Assert.False(f.State.ReconciliationRequired);
        var g = new Fixture(); g.Publish(g.Command(fill:g.Fill,attribution:g.Attribution));
        var fifth = g.Fill with { FillId=Guid.NewGuid(),Quantity=new(1),Revision=4 };
        var allocation = g.Attribution with { FillId=fifth.FillId,Quantity=fifth.Quantity,Consumed=A(2,3,5) };
        g.Publish(g.Command(fill:fifth,attribution:allocation));
        Assert.Equal(EntryLifecycleStatus.Held,g.Publish(g.Command(g.Unused,g.Final)).Status);
        var proof = g.Final with { EvidenceId=Guid.NewGuid(),FinalRevision=6,FilledQuantity=new(5),CancelledQuantity=new(5),CoveredFillIds=new([g.Fill.FillId,fifth.FillId]) };
        var unused = g.Unused with { CancellationEvidenceId=proof.EvidenceId,ProvenUnused=g.Unused.ProvenUnused-allocation.Consumed };
        Assert.Equal(EntryLifecycleStatus.Staged,g.Publish(g.Command(unused,proof)).Status);
        Assert.Equal(unused,g.State!.Unused); Assert.Equal(unused.ProvenUnused,g.Resources.Released);
        Assert.Equal(2,g.State.UnusedObservations.Count); Assert.False(g.State.ReconciliationRequired); g.Conserve();
        Assert.Equal(g.Unused,Assert.Single(g.State.UnusedSupersessions).Observation);
        Assert.Equal(EntryLifecycleStatus.Staged,g.Publish(g.Command()).Status);
        Assert.Equal(unused,g.State.Unused); Assert.Equal(unused.ProvenUnused,g.Resources.Released);
    }

    [Theory]
    [InlineData("account")] [InlineData("fence")] [InlineData("lifecycle")]
    public void B1_R13_StaleAccountFenceOrLifecycleCannotPublish(string kind)
    {
        var f = new Fixture(); f.Publish(f.Complete()); var before=f.Backing.Available;
        var stale=new OfflineReservationTransaction(f.Backing); var c=f.Command(f.Alien());
        f.Publish(f.Command()); var state=f.State;
        if(kind=="account") { stale.StageEntry(c); Assert.False(stale.Commit()); }
        else if(kind=="fence") { f.Backing.Fence++; Assert.Equal(EntryLifecycleStatus.Rejected,stale.StageEntry(c).Status); Assert.False(stale.Commit()); }
        else { var tx=new OfflineReservationTransaction(f.Backing); Assert.Equal(EntryLifecycleStatus.Conflict,tx.StageEntry(c).Status); Assert.True(tx.Commit()); }
        Assert.Equal(state,f.State); Assert.Equal(f.Unused,f.State!.Unused); Assert.Equal(before,f.Backing.Available); Assert.Equal(3,f.Backing.Receipts.Count);
    }

    [Theory]
    [InlineData("state")] [InlineData("receipt")] [InlineData("validation")]
    public void B1_R14_StagingOrPublicationFailureRollsBackWholeCaller(string failure)
    {
        var f=new Fixture(); f.Publish(f.Complete()); var state=f.State; var before=f.Backing.Available; var version=f.Backing.Version;
        var tx=new OfflineReservationTransaction(f.Backing) { FinancialMarker=true };
        if(failure=="validation") { tx.StageEntry(f.Command(f.Alien())); Assert.Throws<InvalidOperationException>(()=>tx.Commit(()=>throw new InvalidOperationException("injected"))); }
        else {
            tx.AfterStageMutation=point=> { if(point==(failure=="state"?OfflineStageMutation.EntryState:OfflineStageMutation.EntryReceipt)) throw new InvalidOperationException("injected"); };
            Assert.Throws<InvalidOperationException>(()=>tx.StageEntry(f.Command(f.Alien()))); Assert.False(tx.Commit());
        }
        Assert.False(f.Backing.FinancialMarker); Assert.Equal(state,f.State); Assert.Equal(version,f.Backing.Version);
        Assert.Equal(before,f.Backing.Available); Assert.Equal(f.Unused,f.State!.Unused); Assert.Single(f.Backing.EntryReceipts); Assert.Equal(3,f.Backing.Receipts.Count);
    }

    [Theory]
    [InlineData("rawEffect")] [InlineData("tamperedPlan")] [InlineData("postStageTamper")]
    public void B1_R15_BalancedTotalsCannotAuthorizeInconsistentHistory(string path)
    {
        var f=new Fixture(); f.Publish(f.Complete()); var state=f.State; var before=f.Backing.Available;
        var tx=new OfflineReservationTransaction(f.Backing); var c=f.Command(f.Alien());
        var plan=EntryLifecyclePlan.Prepare(tx.ResolveEntry(f.Order,c.OperationId),c).Plan!;
        if(path is "tamperedPlan" or "postStageTamper") {
            if(path=="postStageTamper") Assert.Equal(EntryLifecycleStatus.Held,tx.StageEntry(plan).Status);
            // Same financial totals with a forged canonical pin: independent Stage must recompute provenance.
            var field=typeof(EntryLifecyclePlan).GetField("<Next>k__BackingField",System.Reflection.BindingFlags.Instance|System.Reflection.BindingFlags.NonPublic)!;
            field.SetValue(plan,plan.Next with { Unused=f.Reclassify() });
            if(path=="postStageTamper") Assert.Throws<InvalidOperationException>(()=>tx.Commit());
            else { Assert.Equal(EntryLifecycleStatus.Conflict,tx.StageEntry(plan).Status); Assert.True(tx.Commit()); }
        } else {
            Assert.Equal(EntryLifecycleStatus.Held,tx.StageEntry(plan).Status);
            var resource=f.Resources;
            var effect=new ReservationChange(Guid.NewGuid(),f.Order.Receipt.Identity,f.Order.Epoch,resource.Version,resource.Head,ReservationChangeKind.ReleaseUnused,A(1,1,1));
            tx.ReleaseAuthority=UnusedReleaseAuthority.ConfirmedEntryRemainder;
            Assert.Equal(ReservationStageStatus.Prepared,new ReservationParticipant().Stage(tx,effect).Status);
            Assert.Throws<InvalidOperationException>(()=>tx.Commit());
        }
        Assert.Equal(state,f.State); Assert.Equal(before,f.Backing.Available); Assert.Equal(f.Unused,f.State!.Unused); Assert.Equal(3,f.Backing.Receipts.Count); f.Conserve();
    }
}
