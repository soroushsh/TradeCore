using System.Numerics;
using System.Reflection;
using TradeCore.Application.FinancialArithmetic;
using TradeCore.Application.FinancialArithmetic.Capacity;
using TradeCore.Application.FinancialArithmetic.Reservations;

namespace TradeCore.UnitTests;

public sealed class EntryProfileSuccessorTests
{
    private static ReservationAmounts A(BigInteger m, BigInteger r, BigInteger l, BigInteger p = default) => new(new(m), new(r), l, p);
    // Fault/lookup adapter only; the production registry remains the existing immutable registry.
    private sealed class RegistryView(Func<string, int, CapacityProfile?> lookup) : ICapacityProfileRegistry
    { public CapacityProfile? Find(string id, int version) => lookup(id, version); }
    private sealed record Saved(EntryLifecycleState Entry, ReservationAccountState Resource,
        ReservationAmounts Available, BigInteger Version, int EntryReceipts, int Effects, bool Marker);
    private sealed class Fixture
    {
        internal OfflineReservationBacking Backing;
        internal readonly CapacityProfile Profile = CapacityTestData.Profile(2);
        internal readonly ICapacityProfileRegistry Registry;
        internal readonly EntryOrderFacts Order;
        internal readonly EntryFillFact Fill;
        internal readonly EntryResourceAttribution Attribution;
        internal readonly EntryCancellationEvidence Proof;
        internal readonly EntryUnusedAttribution Unused;
        internal readonly EntryLifecycleCommand Original;
        internal readonly ReservationAccountState OriginalResource;
        internal readonly ReservationAmounts OriginalAvailable;
        internal EntryLifecycleState State => Backing.Entries[Order.Receipt.Identity.ReservationId];
        internal ReservationAccountState Resource => Backing.States[Order.Receipt.Identity.ReservationId];
        internal Fixture(bool huge = false, ExposureDirection direction = ExposureDirection.Long)
        {
            Registry = new CapacityProfileRegistry([Profile, CapacityTestData.Profile(3)]);
            var n = huge ? BigInteger.Pow(10, 80) : BigInteger.One;
            var identity = EntryEligibilityTests.Identity() with { Direction = direction };
            var receipt = EntryEligibilityTests.Receipt(identity);
            var epoch = new ReservationEpoch(Guid.NewGuid(), Guid.NewGuid(), Profile.Version, Profile.Hash);
            var grant = A(101*n,79*n,53*n,37*n);
            Backing = new(identity.Owner,A(1000*n,900*n,800*n,700*n),AllowedDirections.Both,new(1000*n),
                new(epoch.ProfileId,epoch.ProfileVersion,epoch.ProfileHash));
            var tx = new OfflineReservationTransaction(Backing);
            Assert.Equal(ReservationStageStatus.Prepared,new ReservationParticipant().Stage(tx,
                new(receipt.OriginOperationId,identity,epoch,0,Guid.Empty,ReservationChangeKind.Admit,grant)).Status);
            Assert.True(tx.Commit());
            Order = new(receipt,epoch,Guid.NewGuid(),Guid.NewGuid(),new(10));
            Fill = new(Order,Guid.NewGuid(),2,new(4),EntryEligibilityTests.Origin.AddMinutes(4),Guid.NewGuid());
            Attribution = new(Order,Fill.FillId,Fill.Quantity,Guid.NewGuid(),A(31*n,19*n,11*n));
            Proof = new(Order,Guid.NewGuid(),Guid.NewGuid(),EntryCancellationKind.Final,5,
                EntryEligibilityTests.Origin.AddMinutes(6),new(4),new(6),new([Fill.FillId]));
            Unused = new(Order,Proof.EvidenceId,Guid.NewGuid(),A(43*n,29*n,17*n),A(27*n,31*n,25*n,37*n));
            Original = new(Guid.NewGuid(),Guid.NewGuid(),Guid.NewGuid(),Order,0,Guid.Empty,
                EntryEligibilityTests.Origin.AddMinutes(31),Fill,Attribution,Proof,Unused);
            tx = new(Backing);
            Assert.Equal(EntryLifecycleStatus.Staged,tx.StageEntry(Original).Status); Assert.True(tx.Commit());
            OriginalResource = Resource; OriginalAvailable = Backing.Available;
        }
        internal OfflineReservationTransaction Transaction() => new(Backing,Registry);
        internal EntryLifecycleCommand Command() => new(Guid.NewGuid(),Guid.NewGuid(),Guid.NewGuid(),Order,
            State.Version,State.Head,EntryEligibilityTests.Origin.AddMinutes(40),ProfileHistory:
                new(Profile.Id,Order,Order.Epoch,State.Version,State.Head,Resource.Remaining));
        internal Saved Save() => new(State,Resource,Backing.Available,Backing.Version,Backing.EntryReceipts.Count,
            Backing.Receipts.Count,Backing.FinancialMarker);
        internal void Unchanged(Saved s)
        {
            Assert.Equal(s.Entry,State); Assert.Equal(s.Resource,Resource); Assert.Equal(s.Available,Backing.Available);
            Assert.Equal(s.Version,Backing.Version); Assert.Equal(s.EntryReceipts,Backing.EntryReceipts.Count);
            Assert.Equal(s.Effects,Backing.Receipts.Count); Assert.Equal(s.Marker,Backing.FinancialMarker); Financial();
        }
        internal void Financial()
        {
            Assert.Equal(OriginalResource,Resource); Assert.Equal(OriginalAvailable,Backing.Available);
            Assert.Equal(Resource.Granted,Resource.Consumed+Resource.Released+Resource.Remaining);
            Assert.Equal(Resource.Granted,Attribution.Consumed+Unused.ProvenUnused+Unused.Retained);
            Assert.Equal(Resource.Granted.ProtectedClose,Resource.Remaining.ProtectedClose);
            Assert.Equal(BigInteger.Zero,Resource.Consumed.ProtectedClose); Assert.Equal(BigInteger.Zero,Resource.Released.ProtectedClose);
            Assert.Equal(Resource.Granted.Risk.Value,Backing.States.Values.Aggregate(BigInteger.Zero,(s,x)=>s+x.Granted.Risk.Value));
            Assert.Equal(Unused,State.Unused); Assert.Equal(new[]{Unused},State.ValidatedUnusedHistory);
            Assert.Equal(3,Backing.Receipts.Count); Assert.True(Backing.Available.IsNonnegative);
        }
        internal EntryLifecycleResult Publish(EntryLifecycleCommand c)
        {
            var tx=Transaction();var result=tx.StageProfileSuccessor(c);
            Assert.True(result.Status is EntryLifecycleStatus.Staged or EntryLifecycleStatus.Held or EntryLifecycleStatus.Replay);
            Assert.True(tx.Commit());Financial();return result;
        }
    }

    [Theory]
    [InlineData(ExposureDirection.Long)] [InlineData(ExposureDirection.Short)]
    public void SP01_ExactOriginalProfileContinuesWithoutReplacement(ExposureDirection direction)
    {
        var f=new Fixture(direction:direction);var before=f.Save();var c=f.Command();
        var result=f.Publish(c);
        Assert.Equal(EntryLifecycleStatus.Staged,result.Status);Assert.Equal(c.ProfileHistory,result.Receipt!.Request.ProfileHistory);
        Assert.Equal(before.Entry with {Version=before.Entry.Version+1,Head=c.OperationId,Eligibility=f.State.Eligibility},f.State);
        Assert.Equal(before.Version+1,f.Backing.Version);Assert.Equal(before.EntryReceipts+1,f.Backing.EntryReceipts.Count);
        Assert.Equal(2,f.State.Order.Epoch.ProfileVersion);Assert.Equal(f.Profile.Hash,f.State.Order.Epoch.ProfileHash);
    }

    [Theory]
    [InlineData(false)] [InlineData(true)]
    public void SP02_MissingHistoricalProfileCannotPublish(bool registryPresent)
    {
        var f=new Fixture();var before=f.Save();var tx=new OfflineReservationTransaction(f.Backing,
            registryPresent?new CapacityProfileRegistry([]):null);
        Assert.Equal(EntryLifecycleStatus.Rejected,tx.StageProfileSuccessor(f.Command()).Status);
        Assert.True(tx.Commit());f.Unchanged(before);
    }

    [Theory]
    [InlineData("evidence")] [InlineData("returned")]
    public void SP03_StaleVersionCannotSubstituteHistoricalProfile(string path)
    {
        var f=new Fixture();var before=f.Save();var c=f.Command();
        var registry=path=="returned"?new RegistryView((_,_)=>CapacityTestData.Profile(1)):(ICapacityProfileRegistry)f.Registry;
        if(path=="evidence")c=c with {ProfileHistory=c.ProfileHistory! with {Epoch=f.Order.Epoch with {ProfileVersion=1}}};
        var tx=new OfflineReservationTransaction(f.Backing,registry);
        Assert.Equal(EntryLifecycleStatus.Rejected,tx.StageProfileSuccessor(c).Status);Assert.True(tx.Commit());f.Unchanged(before);
    }

    [Theory]
    [InlineData("key")] [InlineData("identity")] [InlineData("hash")]
    public void SP04_ConflictingIdentityOrChangedCanonicalProfileCannotPublish(string path)
    {
        var f=new Fixture();var before=f.Save();var c=f.Command();var p=f.Profile;
        var changed=new CapacityProfile(path=="identity"?"other-profile":p.Id,p.Version,p.AdmissionAnchorBits,p.CalibrationId,
            p.Assumptions, path=="hash"?p.Limits with {WorkUnits=p.Limits.WorkUnits-1}:p.Limits);
        ICapacityProfileRegistry registry=new RegistryView((_,_)=>changed);
        if(path=="key") {c=c with {ProfileHistory=c.ProfileHistory! with {CapacityProfileId="other-profile"}};registry=f.Registry;}
        var tx=new OfflineReservationTransaction(f.Backing,registry);
        Assert.Equal(EntryLifecycleStatus.Rejected,tx.StageProfileSuccessor(c).Status);Assert.True(tx.Commit());f.Unchanged(before);
    }

    [Theory]
    [InlineData("epoch")] [InlineData("profile")] [InlineData("hash")]
    public void SP05_ContradictoryEpochEvidenceCannotPublish(string field)
    {
        var f=new Fixture();var before=f.Save();var c=f.Command();var e=f.Order.Epoch;
        e=field switch {"epoch"=>e with {EpochId=Guid.NewGuid()},"profile"=>e with {ProfileId=Guid.NewGuid()},
            _=>e with {ProfileHash=new('A',64)}};
        var tx=f.Transaction();Assert.Equal(EntryLifecycleStatus.Rejected,tx.StageProfileSuccessor(c with {
            ProfileHistory=c.ProfileHistory! with {Epoch=e}}).Status);Assert.True(tx.Commit());f.Unchanged(before);
    }

    [Theory]
    [InlineData("user")] [InlineData("account")] [InlineData("venue")] [InlineData("parent")]
    [InlineData("stage")] [InlineData("order")] [InlineData("generation")] [InlineData("reservation")]
    [InlineData("source")] [InlineData("request-user")] [InlineData("request-account")] [InlineData("request-venue")]
    public void SP06_OwnerAndLifecycleBindingRejectBeforePublication(string field)
    {
        var f=new Fixture();var before=f.Save();var c=f.Command();var o=f.Order;var id=o.Receipt.Identity;
        var identityField=field.Replace("request-","");
        id=identityField switch {"user"=>id with {Owner=id.Owner with {UserId=Guid.NewGuid()}},
            "account"=>id with {Owner=id.Owner with {AccountId=Guid.NewGuid()}},
            "venue"=>id with {Owner=id.Owner with {VenueAccountId=Guid.NewGuid()}},
            "parent"=>id with {ParentTradeId=Guid.NewGuid()},"stage"=>id with {StageId=Guid.NewGuid()},
            "reservation"=>id with {ReservationId=Guid.NewGuid()},"source"=>id with {Signal=new(Guid.NewGuid(),Guid.NewGuid())},_=>id};
        if(id!=o.Receipt.Identity)o=o with {Receipt=EntryEligibilityTests.Receipt(id)};
        if(field=="order")o=o with {OrderId=Guid.NewGuid()};if(field=="generation")o=o with {OrderGeneration=Guid.NewGuid()};
        c=field.StartsWith("request-",StringComparison.Ordinal)?c with {Order=o}:c with {ProfileHistory=c.ProfileHistory! with {Order=o}};
        var tx=f.Transaction();Assert.Equal(EntryLifecycleStatus.Rejected,tx.StageProfileSuccessor(c).Status);
        Assert.True(tx.Commit());f.Unchanged(before);
    }

    [Theory]
    [InlineData("missing")] [InlineData("margin")] [InlineData("risk")] [InlineData("logical")]
    [InlineData("protected")] [InlineData("negative")] [InlineData("extra")]
    public void SP07_IncompleteOrIncompatibleRetainedEvidenceCannotPublish(string field)
    {
        var f=new Fixture();var before=f.Save();var c=f.Command();var amounts=f.Resource.Remaining;
        amounts=field switch {"missing"=>null!,"margin"=>amounts-A(1,0,0),"risk"=>amounts-A(0,1,0),
            "logical"=>amounts-A(0,0,1),"protected"=>amounts-A(0,0,0,1),"negative"=>A(-1,31,25,37),_=>amounts+A(1,2,3,4)};
        var tx=f.Transaction();Assert.Equal(EntryLifecycleStatus.Rejected,tx.StageProfileSuccessor(c with {
            ProfileHistory=c.ProfileHistory! with {Retained=amounts}}).Status);Assert.True(tx.Commit());f.Unchanged(before);
    }

    [Fact]
    public void SP08_OriginalReceiptReplaysBeforeUnavailableHistoryOrCurrentVersionPolicy()
    {
        var f=new Fixture();var c=f.Command();var receipt=f.Publish(c).Receipt;
        var later=f.Transaction();Assert.Equal(EntryLifecycleStatus.Staged,later.StageEntry(f.Command() with {ProfileHistory=null}).Status);
        Assert.True(later.Commit());f.Backing.Directions=AllowedDirections.ShortOnly;var before=f.Save();
        var tx=new OfflineReservationTransaction(f.Backing,new RegistryView((_,_)=>throw new InvalidOperationException("must not resolve replay")));
        var result=tx.StageProfileSuccessor(c);Assert.Equal(EntryLifecycleStatus.Replay,result.Status);Assert.Same(receipt,result.Receipt);
        Assert.True(tx.Commit());f.Unchanged(before);
        tx=new(f.Backing,new CapacityProfileRegistry([]));Assert.Equal(EntryLifecycleStatus.Rejected,tx.StageProfileSuccessor(f.Command()).Status);
        tx.Rollback();f.Unchanged(before);
    }

    [Theory]
    [InlineData("profile")] [InlineData("epoch")] [InlineData("retained")] [InlineData("head")]
    [InlineData("version")] [InlineData("effect")] [InlineData("missing")]
    public void SP09_ChangedPayloadReplayConflicts(string field)
    {
        var f=new Fixture();var c=f.Command();f.Publish(c);var before=f.Save();var e=c.ProfileHistory!;
        var changed=field switch {"profile"=>c with {ProfileHistory=e with {CapacityProfileId="different"}},
            "epoch"=>c with {ProfileHistory=e with {Epoch=e.Epoch with {EpochId=Guid.NewGuid()}}},
            "retained"=>c with {ProfileHistory=e with {Retained=e.Retained-A(1,0,0)}},
            "head"=>c with {ExpectedHead=Guid.NewGuid()},"version"=>c with {ExpectedVersion=0},
            "effect"=>c with {ReleaseOperationId=Guid.NewGuid()},_=>c with {ProfileHistory=null}};
        var tx=f.Transaction();Assert.Equal(EntryLifecycleStatus.Conflict,tx.StageProfileSuccessor(changed).Status);
        Assert.True(tx.Commit());f.Unchanged(before);
    }

    [Theory]
    [InlineData(false)] [InlineData(true)]
    public void SP10_EitherAccountCasWinnerPreventsStaleSuccessorPublication(bool secondWins)
    {
        var f=new Fixture();var a=f.Transaction();var b=f.Transaction();var ca=f.Command();var cb=f.Command();var before=f.Save();
        Assert.Equal(EntryLifecycleStatus.Staged,a.StageProfileSuccessor(ca).Status);
        Assert.Equal(EntryLifecycleStatus.Staged,b.StageProfileSuccessor(cb).Status);
        Assert.True((secondWins?b:a).Commit());Assert.False((secondWins?a:b).Commit());
        Assert.Equal(secondWins?cb.OperationId:ca.OperationId,f.State.Head);Assert.Equal(before.Version+1,f.Backing.Version);
        Assert.Equal(before.EntryReceipts+1,f.Backing.EntryReceipts.Count);f.Financial();
    }

    [Theory]
    [InlineData("version")] [InlineData("head")] [InlineData("evidenceVersion")]
    [InlineData("fenceBefore")] [InlineData("fenceAfter")] [InlineData("prepared")]
    public void SP11_StaleLifecycleAndWriterCannotPublish(string field)
    {
        var f=new Fixture();var before=f.Save();var tx=f.Transaction();var c=f.Command();
        if(field=="fenceAfter") {Assert.Equal(EntryLifecycleStatus.Staged,tx.StageProfileSuccessor(c).Status);f.Backing.Fence++;Assert.False(tx.Commit());}
        else if(field=="prepared") {
            var plan=EntryLifecyclePlan.Prepare(tx.ResolveEntry(c.Order,c.OperationId,c.ProfileHistory),c).Plan!;
            tx.StageEntry(f.Command() with {ProfileHistory=null});
            Assert.Equal(EntryLifecycleStatus.Conflict,tx.StageEntry(plan).Status);tx.Rollback();
        } else {
            c=field switch {"version"=>c with {ExpectedVersion=c.ExpectedVersion-1},"head"=>c with {ExpectedHead=Guid.NewGuid()},
                "evidenceVersion"=>c with {ProfileHistory=c.ProfileHistory! with {LifecycleVersion=0}},_=>c};
            if(field=="fenceBefore")f.Backing.Fence++;
            Assert.Contains(tx.StageProfileSuccessor(c).Status,new[]{EntryLifecycleStatus.Rejected,EntryLifecycleStatus.Conflict});tx.Rollback();
        }
        f.Unchanged(before);
    }

    [Theory]
    [InlineData("state")] [InlineData("receipt")] [InlineData("validation")] [InlineData("rollback")]
    public void SP12_FailedSuccessorRollsBackWholeCaller(string failure)
    {
        var f=new Fixture();var before=f.Save();var tx=f.Transaction();tx.FinancialMarker=true;
        if(failure is "state" or "receipt") {
            tx.AfterStageMutation=point=>{if(point==(failure=="state"?OfflineStageMutation.EntryState:OfflineStageMutation.EntryReceipt))throw new InvalidOperationException("injected");};
            Assert.Throws<InvalidOperationException>(()=>tx.StageProfileSuccessor(f.Command()));Assert.False(tx.Commit());
        } else {tx.StageProfileSuccessor(f.Command());if(failure=="validation")Assert.Throws<InvalidOperationException>(()=>tx.Commit(()=>throw new InvalidOperationException("injected")));else tx.Rollback();}
        f.Unchanged(before);
    }

    [Theory]
    [InlineData(ReservationChangeKind.Grow)] [InlineData(ReservationChangeKind.ReplaceEpoch)]
    public void SP13_CompleteOriginalProfileNeverAuthorizesGrowthOrEpochReplacement(ReservationChangeKind kind)
    {
        var f=new Fixture();f.Publish(f.Command());var before=f.Save();var tx=f.Transaction();
        var request=new ReservationChange(Guid.NewGuid(),f.Order.Receipt.Identity,f.Order.Epoch,f.Resource.Version,f.Resource.Head,kind,A(1,2,3,4));
        Assert.Equal("unsupported-certified-successor",new ReservationParticipant().Stage(tx,request).Reason);
        Assert.True(tx.Commit());f.Unchanged(before);
    }

    [Theory]
    [InlineData("fill")] [InlineData("attribution")] [InlineData("proof")] [InlineData("unused")]
    public void SP13_ProfileEvidenceCannotAuthorizeFinancialPayload(string field)
    {
        var f=new Fixture();var before=f.Save();var c=f.Command();c=field switch {"fill"=>c with {Fill=f.Fill},
            "attribution"=>c with {Attribution=f.Attribution},"proof"=>c with {Cancellation=f.Proof},_=>c with {Unused=f.Unused}};
        var tx=f.Transaction();Assert.Equal(EntryLifecycleStatus.Rejected,tx.StageProfileSuccessor(c).Status);
        Assert.True(tx.Commit());f.Unchanged(before);
    }

    [Fact]
    public void SP14_ContinuationCannotRecycleReleasedParentLifetimeGrant()
    {
        var f=new Fixture();f.Publish(f.Command());f.Backing.ParentRiskCeiling=f.Resource.Granted.Risk;
        var before=f.Save();var tx=f.Transaction();var id=f.Order.Receipt.Identity with {StageId=Guid.NewGuid(),ReservationId=Guid.NewGuid()};
        Assert.Equal("parent-risk",new ReservationParticipant().Stage(tx,new(Guid.NewGuid(),id,f.Order.Epoch,0,Guid.Empty,
            ReservationChangeKind.Admit,A(1,1,1,1))).Reason);tx.Rollback();f.Unchanged(before);
    }

    [Theory]
    [InlineData(false)] [InlineData(true)]
    public void SP15_ReconstructionPreservesProfileReceiptsAndCanonicalHistory(bool materializeProfile)
    {
        var f=new Fixture();var original=f.Command();f.Publish(original);var old=f.Backing;
        f.Backing=new(old.Owner,old.Available,old.Directions,old.ParentRiskCeiling,old.AccountingDomain){
            Version=old.Version,Fence=old.Fence,States=new(old.States),Receipts=new(old.Receipts),EntryReceipts=new(old.EntryReceipts),
            Entries=old.Entries.ToDictionary(x=>x.Key,x=>x.Value with {Unused=x.Value.Unused! with {},
                UnusedObservations=new(x.Value.UnusedObservations),ValidatedUnusedHistory=new(x.Value.ValidatedUnusedHistory),
                UnusedSupersessions=new(x.Value.UnusedSupersessions)})};
        var registry=materializeProfile?new RegistryView((_,_)=>CapacityTestData.Profile(2)):(ICapacityProfileRegistry)new CapacityProfileRegistry([CapacityTestData.Profile(2),CapacityTestData.Profile(3)]);
        var tx=new OfflineReservationTransaction(f.Backing,registry);Assert.Equal(EntryLifecycleStatus.Replay,tx.StageProfileSuccessor(original).Status);
        Assert.True(tx.Commit());var before=f.Save();var c=f.Command();tx=new(f.Backing,registry);
        Assert.Equal(EntryLifecycleStatus.Staged,tx.StageProfileSuccessor(c).Status);Assert.True(tx.Commit());
        Assert.Equal(before.Entry with {Version=before.Entry.Version+1,Head=c.OperationId,Eligibility=f.State.Eligibility},f.State);
        Assert.Equal(original,f.Backing.EntryReceipts[original.OperationId].Request);f.Financial();Assert.Equal(2,old.EntryReceipts.Count);
    }

    [Theory]
    [InlineData(false)] [InlineData(true)]
    public void SP16_HistoricalProfileLostOrChangedAfterStagingAborts(bool changed)
    {
        var f=new Fixture();var before=f.Save();CapacityProfile? profile=f.Profile;
        var tx=new OfflineReservationTransaction(f.Backing,new RegistryView((_,_)=>profile)){FinancialMarker=true};
        Assert.Equal(EntryLifecycleStatus.Staged,tx.StageProfileSuccessor(f.Command()).Status);
        profile=changed?CapacityTestData.Profile(2,CapacityTestData.Limits with {WorkUnits=CapacityTestData.Limits.WorkUnits-1}):null;
        Assert.Throws<InvalidOperationException>(()=>tx.Commit());f.Unchanged(before);
    }

    [Theory]
    [InlineData(false)] [InlineData(true)]
    public void SP17_TamperedPreparedCanonicalHistoryCannotPublish(bool afterStage)
    {
        var f=new Fixture();var before=f.Save();var c=f.Command();var tx=f.Transaction();
        var plan=EntryLifecyclePlan.Prepare(tx.ResolveEntry(c.Order,c.OperationId,c.ProfileHistory),c).Plan!;
        if(afterStage)Assert.Equal(EntryLifecycleStatus.Staged,tx.StageEntry(plan).Status);
        typeof(EntryLifecyclePlan).GetField("<Next>k__BackingField",BindingFlags.Instance|BindingFlags.NonPublic)!
            .SetValue(plan,plan.Next with {Unused=f.Unused with {AttributionRevision=Guid.NewGuid()}});
        if(afterStage)Assert.Throws<InvalidOperationException>(()=>tx.Commit());
        else {Assert.Equal(EntryLifecycleStatus.Conflict,tx.StageEntry(plan).Status);Assert.True(tx.Commit());}f.Unchanged(before);
    }

    [Fact]
    public void SP18_MandatoryEvidenceAndSharedOperationNamespacesCannotBeBypassed()
    {
        var f=new Fixture();var before=f.Save();var c=f.Command();var tx=f.Transaction();
        Assert.Equal(EntryLifecycleStatus.Rejected,tx.StageProfileSuccessor(c with {ProfileHistory=null}).Status);tx.Rollback();f.Unchanged(before);
        f.Publish(c);before=f.Save();tx=f.Transaction();
        Assert.Equal(EntryLifecycleStatus.Conflict,tx.StageProfileSuccessor(f.Command() with {OperationId=f.Original.OperationId}).Status);
        Assert.Equal(EntryLifecycleStatus.Conflict,tx.StageProfileSuccessor(f.Command() with {ConsumeOperationId=c.ReleaseOperationId}).Status);
        Assert.Equal(ReservationStageStatus.Rejected,new ReservationParticipant().Stage(tx,new(c.ConsumeOperationId,f.Order.Receipt.Identity,
            f.Order.Epoch,f.Resource.Version,f.Resource.Head,ReservationChangeKind.Consume,A(1,2,3))).Status);
        Assert.True(tx.Commit());f.Unchanged(before);
    }

    [Theory]
    [InlineData(false)] [InlineData(true)]
    public void SP19_InvalidSuccessorChronologyCannotPublish(bool nonUtc)
    {
        var f=new Fixture();var before=f.Save();var c=f.Command();c=c with {EvaluationUtc=nonUtc?c.EvaluationUtc.ToOffset(TimeSpan.FromHours(4)):
            f.State.Eligibility.LatestEvaluationUtc.AddTicks(-1)};
        var tx=f.Transaction();Assert.Equal(EntryLifecycleStatus.Rejected,tx.StageProfileSuccessor(c).Status);Assert.True(tx.Commit());f.Unchanged(before);
    }

    [Theory]
    [InlineData(false)] [InlineData(true)]
    public void SP20_HugeExactResourcesAndUnresolvedHoldsSurviveContinuation(bool held)
    {
        var f=new Fixture(huge:true);
        if(held){var tx=f.Transaction();Assert.Equal(EntryLifecycleStatus.Held,tx.StageEntry(f.Command() with {ProfileHistory=null,
            Unused=f.Unused with {CancellationEvidenceId=Guid.NewGuid()}}).Status);Assert.True(tx.Commit());}
        var before=f.Save();var c=f.Command();var r=f.Publish(c);
        Assert.Equal(held?EntryLifecycleStatus.Held:EntryLifecycleStatus.Staged,r.Status);
        Assert.Equal(before.Entry with {Version=before.Entry.Version+1,Head=c.OperationId,Eligibility=f.State.Eligibility},f.State);
        Assert.Equal(BigInteger.Pow(10,80)*37,f.Resource.Remaining.ProtectedClose);Assert.Equal(held,f.State.ReconciliationRequired);
        Assert.False(f.State.CanEnter);Assert.Equal(before.EntryReceipts+1,f.Backing.EntryReceipts.Count);
    }
}
