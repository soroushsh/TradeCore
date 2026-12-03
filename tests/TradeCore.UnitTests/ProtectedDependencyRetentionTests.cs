using System.Numerics;
using System.Reflection;
using TradeCore.Application.FinancialArithmetic;
using TradeCore.Application.FinancialArithmetic.Capacity;
using TradeCore.Application.FinancialArithmetic.Reservations;

namespace TradeCore.UnitTests;

public sealed class ProtectedDependencyRetentionTests
{
    private static readonly AsyncLocal<Xunit.Abstractions.ITestOutputHelper?> Output=new();
    public ProtectedDependencyRetentionTests(Xunit.Abstractions.ITestOutputHelper output)=>Output.Value=output;
    private static ReservationAmounts A(BigInteger m,BigInteger r,BigInteger l,BigInteger p=default)=>new(new(m),new(r),l,p);
    private sealed record Saved(BigInteger Version,ReservationAmounts Available,bool Marker,
        KeyValuePair<Guid,ReservationAccountState>[] Resources,KeyValuePair<Guid,ReservationStageReceipt>[] Effects,
        KeyValuePair<Guid,EntryLifecycleState>[] Entries,KeyValuePair<Guid,EntryLifecycleReceipt>[] Receipts,
        KeyValuePair<Guid,ProtectedDependencyFacts>[] Dependencies);
    private sealed class RegistryView(Func<string,int,CapacityProfile?> lookup) : ICapacityProfileRegistry
    {public CapacityProfile? Find(string id,int version)=>lookup(id,version);}

    private sealed class Fixture
    {
        internal readonly CapacityProfile Profile=CapacityTestData.Profile(2);
        internal readonly ICapacityProfileRegistry Registry;
        internal OfflineReservationBacking Backing;
        internal readonly EntryOrderFacts Order;
        internal readonly EntryResourceAttribution Attribution;
        internal readonly EntryUnusedAttribution Unused;
        internal readonly ReservationAccountState OriginalResource;
        internal readonly ReservationAmounts OriginalAvailable;
        internal ProtectedDependencyFacts Root;
        internal Guid Id=>Order.Receipt.Identity.ReservationId;
        internal EntryLifecycleState Entry=>Backing.Entries[Id];
        internal Fixture(bool huge=false,bool terminal=false,bool zeroOrigin=false)
        {
            Registry=new CapacityProfileRegistry([Profile]);var n=huge?BigInteger.Pow(10,80):BigInteger.One;
            var identity=EntryEligibilityTests.Identity();var receipt=EntryEligibilityTests.Receipt(identity);
            if(zeroOrigin)receipt=ValidatedEntryReceipt.Create(identity,receipt.OriginOperationId,receipt.ValidationEvidenceId,
                receipt.ConfigurationRevision,receipt.SignalRevision,DateTimeOffset.MinValue,new(30,StageDeadline:DateTimeOffset.MinValue));
            var epoch=new ReservationEpoch(Guid.NewGuid(),Guid.NewGuid(),Profile.Version,Profile.Hash);
            Backing=new(identity.Owner,A(1000*n,900*n,800*n,700*n),AllowedDirections.Both,new(79*n),
                new(epoch.ProfileId,epoch.ProfileVersion,epoch.ProfileHash));
            var tx=new OfflineReservationTransaction(Backing);
            Assert.Equal(ReservationStageStatus.Prepared,new ReservationParticipant().Stage(tx,
                new(receipt.OriginOperationId,identity,epoch,0,Guid.Empty,ReservationChangeKind.Admit,A(101*n,79*n,53*n,37*n))).Status);
            Assert.True(tx.Commit());Order=new(receipt,epoch,Guid.NewGuid(),Guid.NewGuid(),new(10));
            var fill=new EntryFillFact(Order,Guid.NewGuid(),2,new(4),EntryEligibilityTests.Origin.AddMinutes(4),Guid.NewGuid());
            Attribution=new(Order,fill.FillId,fill.Quantity,Guid.NewGuid(),A(31*n,19*n,11*n));
            var proof=new EntryCancellationEvidence(Order,Guid.NewGuid(),Guid.NewGuid(),EntryCancellationKind.Final,5,
                EntryEligibilityTests.Origin.AddMinutes(6),new(4),new(6),new([fill.FillId]));
            Unused=new(Order,proof.EvidenceId,Guid.NewGuid(),A(43*n,29*n,17*n),A(27*n,31*n,25*n,37*n));
            tx=new(Backing);Assert.Equal(EntryLifecycleStatus.Staged,tx.StageEntry(new EntryLifecycleCommand(Guid.NewGuid(),Guid.NewGuid(),Guid.NewGuid(),Order,
                0,Guid.Empty,EntryEligibilityTests.Origin.AddMinutes(31),fill,Attribution,proof,Unused)).Status);Assert.True(tx.Commit());
            OriginalResource=Backing.States[Id];OriginalAvailable=Backing.Available;
            Root=Facts([
                new("A",Order.OrderId,Order.OrderGeneration,fill.FillId,"a",terminal?ProtectedDependencyState.Terminal:ProtectedDependencyState.Open,A(7*n,11*n,5*n,13*n),1,Boundary),
                new("B",Guid.NewGuid(),Guid.NewGuid(),Guid.Empty,"b",terminal?ProtectedDependencyState.Terminal:ProtectedDependencyState.Pending,A(9*n,7*n,9*n,11*n),1,Boundary),
                new("U",Guid.NewGuid(),Guid.NewGuid(),Guid.Empty,"u",terminal?ProtectedDependencyState.Terminal:ProtectedDependencyState.Unknown,A(11*n,13*n,11*n,13*n),1,Boundary)]);
            Backing.Dependencies.Add(Id,Root);
        }
        internal static DateTimeOffset Boundary=>EntryEligibilityTests.Origin.AddMinutes(32);
        internal ProtectedDependencyFacts Facts(IEnumerable<ProtectedDependencyNode>? nodes=null,
            IEnumerable<ProtectedDependencyEdge>? edges=null,IEnumerable<ProtectedDependencyHistory>? history=null,
            bool complete=true,long? version=null,Guid? head=null,EntryOrderFacts? order=null,DateTimeOffset? boundary=null,
            byte[]? context=null) => ProtectedDependencyFacts.Create(order??Order,version??1,head??Guid.Parse("11111111-1111-1111-1111-111111111111"),complete,
                boundary??Boundary,Profile.Limits.IntegerBits,nodes??Root.Nodes,edges??[],history??[new("h","",1)],context??[]);
        internal EntryLifecycleCommand Command(ProtectedDependencyFacts? facts=null)=>new(Guid.NewGuid(),Guid.NewGuid(),Guid.NewGuid(),Order,
            Entry.Version,Entry.Head,Boundary.AddMinutes(1),Dependency:new(Profile.Id,facts??Root));
        internal OfflineReservationTransaction Tx(ICapacityProfileRegistry? registry=null)=>new(Backing,registry??Registry);
        internal EntryLifecycleSnapshot Snapshot(EntryLifecycleCommand c)=>Tx().ResolveEntry(c.Order,c.OperationId,c.ProfileHistory,c.Dependency);
        internal EntryLifecyclePlan Plan(EntryLifecycleCommand c)=>Assert.IsType<EntryLifecyclePlan>(EntryLifecyclePlan.Prepare(Snapshot(c),c).Plan);
        internal Saved Save()=>new(Backing.Version,Backing.Available,Backing.FinancialMarker,Backing.States.OrderBy(x=>x.Key).ToArray(),
            Backing.Receipts.OrderBy(x=>x.Key).ToArray(),Backing.Entries.OrderBy(x=>x.Key).ToArray(),
            Backing.EntryReceipts.OrderBy(x=>x.Key).ToArray(),Backing.Dependencies.OrderBy(x=>x.Key).ToArray());
        internal void Unchanged(Saved s)
        {
            Assert.Equal(s.Version,Backing.Version);Assert.Equal(s.Available,Backing.Available);Assert.Equal(s.Marker,Backing.FinancialMarker);
            Assert.Equal(s.Resources,Backing.States.OrderBy(x=>x.Key));Assert.Equal(s.Effects,Backing.Receipts.OrderBy(x=>x.Key));
            Assert.Equal(s.Entries,Backing.Entries.OrderBy(x=>x.Key));Assert.Equal(s.Receipts,Backing.EntryReceipts.OrderBy(x=>x.Key));
            Assert.Equal(s.Dependencies,Backing.Dependencies.OrderBy(x=>x.Key));Financial();
        }
        internal void Financial()
        {
            var r=Backing.States[Id];Assert.Equal(OriginalResource,r);Assert.Equal(OriginalAvailable,Backing.Available);
            Assert.Equal(r.Granted,r.Consumed+r.Released+r.Remaining);Assert.Equal(r.Granted,Attribution.Consumed+Unused.ProvenUnused+Unused.Retained);
            Assert.Equal(r.Granted.ProtectedClose,r.Remaining.ProtectedClose);Assert.Equal(BigInteger.Zero,r.Consumed.ProtectedClose);
            Assert.Equal(BigInteger.Zero,r.Released.ProtectedClose);Assert.Equal(r.Granted.Risk.Value,Backing.States.Values.Aggregate(BigInteger.Zero,(s,x)=>s+x.Granted.Risk.Value));
            Assert.Equal(Unused,Entry.Unused);Assert.Equal(new[]{Unused},Entry.ValidatedUnusedHistory);Assert.Equal(3,Backing.Receipts.Count);
            var c=Command();var snapshot=Snapshot(c);var first=ProtectedDependencyEvaluator.Evaluate(snapshot,c);
            Assert.Equal(first,ProtectedDependencyEvaluator.Evaluate(snapshot,c));Assert.InRange(first.Work.Units,1,100000);
            Output.Value?.WriteLine("PDR-W1 "+System.Text.Json.JsonSerializer.Serialize(new{Phase="conservation",first.Outcome,first.Reason,first.Work,
                Granted=r.Granted.ToString(),Consumed=r.Consumed.ToString(),Released=r.Released.ToString(),Remaining=r.Remaining.ToString(),
                ProtectedReleased=r.Released.ProtectedClose.ToString(),ParentOriginalRisk=r.Granted.Risk.Value.ToString()}));
        }
        internal EntryLifecycleResult Publish(EntryLifecycleCommand c,ProtectedDependencyOutcome outcome=ProtectedDependencyOutcome.Hold)
        {
            var tx=Tx();tx.AfterStageMutation=_=>Assert.Equal(UnusedReleaseAuthority.None,tx.ReleaseAuthority);
            var r=tx.StageEntry(c);Assert.Equal(outcome,r.Dependency!.Outcome);
            Assert.Equal(outcome==ProtectedDependencyOutcome.Hold?EntryLifecycleStatus.Held:EntryLifecycleStatus.Staged,r.Status);
            Assert.True(tx.Commit());var w=tx.DependencyWork[c.OperationId];Assert.InRange(w.Units,1,100000);
            Assert.Equal(1,w.StagePasses);Assert.Equal(1,w.CommitPasses);
            Output.Value?.WriteLine("PDR-W1 "+System.Text.Json.JsonSerializer.Serialize(new{Phase="committed",Operation=c.OperationId,Work=w}));
            Financial();return r;
        }
        internal void Reject(EntryLifecycleCommand c)
        {
            var saved=Save();var tx=Tx();var result=tx.StageEntry(c);
            Assert.True(result.Status is EntryLifecycleStatus.Rejected or EntryLifecycleStatus.Conflict,result.Reason);
            if(result.Dependency is { } e){Assert.Equal(ProtectedDependencyOutcome.Reject,e.Outcome);Assert.InRange(e.Work.Units,1,100000);}
            Assert.False(tx.Commit());Unchanged(saved);
        }
        internal void Update(ProtectedDependencyFacts next)
        {
            var tx=Tx();tx.ObserveDependencies(next);var c=Command(next);
            Assert.True(tx.StageEntry(c).Status is EntryLifecycleStatus.Staged or EntryLifecycleStatus.Held);Assert.True(tx.Commit());Root=next;Financial();
        }
        internal ProtectedDependencyFacts Additional()=>Facts(Root.Nodes.Append(new("D",Guid.NewGuid(),Guid.NewGuid(),Guid.Empty,"d",ProtectedDependencyState.Open,A(0,0,0),1,Boundary,ProtectedDependencyPurpose.Protection)),version:Root.Version+1,head:Guid.NewGuid());
    }

    [Fact] public void PDR_T011_UnknownOutlivesTerminalEntry(){var f=new Fixture();Assert.Equal(EntryCancellationKind.Final,f.Entry.Cancellation);f.Publish(f.Command());}
    [Fact] public void PDR_T013_MissingClosedSetClaim()
    {
        var f=new Fixture();f.Publish(f.Command(f.Facts([],complete:false)));
        f.Publish(f.Command() with{Dependency=new(f.Profile.Id,null)});
        f.Reject(f.Command() with{Dependency=new(new string('x',257),null)});
        f.Reject(f.Command() with{Dependency=new("\ud800",null)});
    }
    [Fact] public void PDR_T014_OmittedMemberCannotDisappear(){var f=new Fixture();f.Publish(f.Command(f.Facts(f.Root.Nodes.Where(x=>x.Id!="B"))));}
    [Fact] public void PDR_T016_EqualVersionChangedMemberContent()
    {var f=new Fixture();var c=f.Command();var plan=f.Plan(c);f.Backing.Dependencies[f.Id]=f.Facts(f.Root.Nodes.Select(x=>x.Id=="B"?x with{Generation=Guid.NewGuid()}:x));var saved=f.Save();var tx=f.Tx();Assert.Equal(EntryLifecycleStatus.Conflict,tx.StageEntry(plan).Status);tx.Rollback();f.Unchanged(saved);}
    [Fact] public void PDR_T017_CommittedProtectiveMemberWins()
    {var f=new Fixture();var old=f.Tx();Assert.Equal(EntryLifecycleStatus.Held,old.StageEntry(f.Command()).Status);f.Update(f.Additional());var winner=f.Save();Assert.False(old.Commit());f.Unchanged(winner);}
    [Fact] public void PDR_T019_OneTerminalOtherOpen()
    {var f=new Fixture();f.Root=f.Facts(f.Root.Nodes.Select(x=>x with{State=x.Id=="A"?ProtectedDependencyState.Terminal:ProtectedDependencyState.Open}));f.Backing.Dependencies[f.Id]=f.Root;f.Publish(f.Command(),ProtectedDependencyOutcome.Retain);}
    [Fact] public void PDR_T021_TwoTerminalOneUnknown()
    {var f=new Fixture();f.Root=f.Facts(f.Root.Nodes.Select(x=>x.Id=="U"?x:x with{State=ProtectedDependencyState.Terminal}));f.Backing.Dependencies[f.Id]=f.Root;f.Publish(f.Command());}
    [Fact] public void PDR_T023_ReducingPurposeDoesNotResolveUnknown(){var f=new Fixture();f.Root=f.Facts(f.Root.Nodes.Select(x=>x.Id=="U"?x with{Purpose=ProtectedDependencyPurpose.ReducingOrder}:x));f.Backing.Dependencies[f.Id]=f.Root;f.Publish(f.Command());Assert.Equal(ProtectedDependencyState.Unknown,f.Backing.Dependencies[f.Id].Nodes[2].State);}
    [Fact] public void PDR_T024_LiveOcoBranchesDoNotNet()
    {var f=new Fixture();f.Root=f.Facts(f.Root.Nodes.Select(x=>x with{State=ProtectedDependencyState.Open,Purpose=x.Id=="A"?ProtectedDependencyPurpose.Protection:ProtectedDependencyPurpose.OcoBranch}),[new("A","B"),new("A","U")]);f.Backing.Dependencies[f.Id]=f.Root;f.Publish(f.Command(),ProtectedDependencyOutcome.Retain);}
    [Fact] public void PDR_T025_DuplicateEntitlementRejected()
    {var f=new Fixture();f.Reject(f.Command(f.Facts(f.Root.Nodes.Select(x=>x.Id=="B"?x with{BucketId="a"}:x))));}
    private static void ForeignProof(Func<ReservationOwner,ReservationOwner> change)
    {var f=new Fixture();var identity=f.Order.Receipt.Identity with{Owner=change(f.Backing.Owner)};var order=f.Order with{Receipt=EntryEligibilityTests.Receipt(identity)};f.Reject(f.Command(f.Facts(order:order)));}
    [Fact] public void PDR_T027_ForeignUser()=>ForeignProof(o=>o with{UserId=Guid.NewGuid()});
    [Fact] public void PDR_T028_ForeignAccount()=>ForeignProof(o=>o with{AccountId=Guid.NewGuid()});
    [Fact] public void PDR_T029_ForeignVenue()=>ForeignProof(o=>o with{VenueAccountId=Guid.NewGuid()});
    [Fact] public void PDR_T030_WrongGeneration()
    {var f=new Fixture();f.Reject(f.Command(f.Facts(f.Root.Nodes.Select(x=>x.Id=="A"?x with{Generation=Guid.NewGuid()}:x))));}
    private static void ProtectedRelease(bool unknown)
    {var f=new Fixture();if(!unknown){f.Root=f.Facts(f.Root.Nodes.Select(x=>x with{State=ProtectedDependencyState.Open}));f.Backing.Dependencies[f.Id]=f.Root;}f.Reject(f.Command() with{Dependency=new(f.Profile.Id,f.Root,ReservationChangeKind.ReleaseUnused,A(0,0,0,1))});}
    [Fact] public void PDR_T031_OpenDependencyCannotReleaseP()=>ProtectedRelease(false);
    [Fact] public void PDR_T032_UnknownCannotReleaseP()=>ProtectedRelease(true);
    [Fact] public void PDR_T036_AllTerminalStillRetainsEveryP(){var f=new Fixture(terminal:true);f.Publish(f.Command(),ProtectedDependencyOutcome.Retain);}
    [Fact] public void PDR_T040_GrowUnsupported(){var f=new Fixture();f.Reject(f.Command() with{Dependency=new(f.Profile.Id,f.Root,ReservationChangeKind.Grow)});}
    [Fact] public void PDR_T041_ReplaceEpochUnsupported(){var f=new Fixture();f.Reject(f.Command() with{Dependency=new(f.Profile.Id,f.Root,ReservationChangeKind.ReplaceEpoch)});}
    [Fact] public void PDR_T047_PreparedCanonicalPinTampering()
    {var f=new Fixture();var plan=f.Plan(f.Command());typeof(EntryLifecyclePlan).GetField("<Next>k__BackingField",BindingFlags.Instance|BindingFlags.NonPublic)!.SetValue(plan,plan.Next with{Unused=null});var saved=f.Save();var tx=f.Tx();Assert.Equal(EntryLifecycleStatus.Conflict,tx.StageEntry(plan).Status);tx.Rollback();f.Unchanged(saved);}
    [Fact] public void PDR_T048_StaleDependencyVersion(){var f=new Fixture();f.Reject(f.Command(f.Facts(version:2)));}
    [Fact] public void PDR_T049_StaleDependencyHead(){var f=new Fixture();f.Reject(f.Command(f.Facts(head:Guid.NewGuid())));}
    [Fact] public void PDR_T052_OriginalReceiptBeforeLaterPolicy()
    {var f=new Fixture();var c=f.Command();var original=f.Publish(c).Receipt;f.Update(f.Additional());var saved=f.Save();var tx=f.Tx(new RegistryView((_,_)=>throw new InvalidOperationException("must not lookup")));var r=tx.StageEntry(c);Assert.Equal(EntryLifecycleStatus.Replay,r.Status);Assert.Equal(ProtectedDependencyOutcome.OriginalReplay,r.Dependency!.Outcome);Assert.Same(original,r.Receipt);Assert.True(tx.Commit());f.Unchanged(saved);}
    [Fact] public void PDR_T053_ChangedDependencyPayloadConflicts()
    {
        var f=new Fixture();var c=f.Command();f.Publish(c);f.Reject(c with{Dependency=c.Dependency! with{Facts=f.Facts(complete:false)}});
        // Null and an explicitly present zero-tick deadline must have distinct payloads.
        var z=new Fixture(zeroOrigin:true);var original=z.Command();z.Publish(original);var r=z.Order.Receipt;
        var changed=z.Order with{Receipt=ValidatedEntryReceipt.Create(r.Identity,r.OriginOperationId,r.ValidationEvidenceId,
            r.ConfigurationRevision,r.SignalRevision,r.ReceivedUtc,new(30,ParentDeadline:DateTimeOffset.MinValue))};
        var facts=z.Facts(order:changed);Assert.NotEqual(z.Root,facts);
        z.Reject(original with{Dependency=original.Dependency! with{Facts=facts}});
    }
    [Fact] public void PDR_T054_CrossFacadeNamespaceCollision()
    {var f=new Fixture();f.Reject(f.Command() with{ConsumeOperationId=f.Entry.Head});}
    [Fact] public void PDR_T056_FenceChangesBeforeStage()
    {var f=new Fixture();var tx=f.Tx();var c=f.Command();f.Backing.Fence++;var saved=f.Save();Assert.Equal(EntryLifecycleStatus.Rejected,tx.StageEntry(c).Status);Assert.False(tx.Commit());f.Unchanged(saved);}
    [Fact] public void PDR_T057_FenceChangesAfterStage()
    {var f=new Fixture();var tx=f.Tx();tx.StageEntry(f.Command());f.Backing.Fence++;var saved=f.Save();Assert.False(tx.Commit());f.Unchanged(saved);}
    [Fact] public void PDR_T058_UpdateThenRetainedViewSchedule()
    {var f=new Fixture();var retained=f.Tx();var c=f.Command();retained.StageEntry(c);f.Update(f.Additional());var saved=f.Save();Assert.False(retained.Commit());f.Unchanged(saved);}
    [Fact] public void PDR_T059_RetainedViewThenOldUpdateSchedule()
    {var f=new Fixture();var update=f.Tx();var next=f.Additional();var old=f.Command(next);f.Publish(f.Command());update.ObserveDependencies(next);Assert.Equal(EntryLifecycleStatus.Held,update.StageEntry(old).Status);var saved=f.Save();Assert.False(update.Commit());f.Unchanged(saved);}
    [Fact] public void PDR_T060_TwoUnsupportedReplacementsAreNotCasCoverage()
    {var f=new Fixture();var saved=f.Save();var a=f.Tx();var b=f.Tx();var c=f.Command() with{Dependency=new(f.Profile.Id,f.Root,ReservationChangeKind.ReplaceEpoch)};Assert.Equal(EntryLifecycleStatus.Rejected,a.StageEntry(c).Status);Assert.Equal(EntryLifecycleStatus.Rejected,b.StageEntry(c with{OperationId=Guid.NewGuid()}).Status);a.Rollback();b.Rollback();f.Unchanged(saved);}
    [Fact] public void PDR_T061_UnversionedAuthorityTamperingAtCommit()
    {var f=new Fixture();var tx=f.Tx();tx.StageEntry(f.Command());f.Backing.Dependencies[f.Id]=f.Facts(f.Root.Nodes.Select(x=>x.Id=="B"?x with{Revision=2}:x));var saved=f.Save();Assert.Throws<InvalidOperationException>(()=>tx.Commit());f.Unchanged(saved);}
    private static void StageFault(OfflineStageMutation fault)
    {var f=new Fixture();var saved=f.Save();var tx=f.Tx();tx.FinancialMarker=true;tx.AfterStageMutation=point=>{if(point==fault)throw new InvalidOperationException("fault");};Assert.Throws<InvalidOperationException>(()=>tx.StageEntry(f.Command()));Assert.False(tx.Commit());f.Unchanged(saved);}
    [Fact] public void PDR_T064_ExceptionAfterMetadata()=>StageFault(OfflineStageMutation.EntryState);
    [Fact] public void PDR_T065_ExceptionAfterReceipt()=>StageFault(OfflineStageMutation.EntryReceipt);
    [Fact] public void PDR_T066_OtherParticipantThrows()
    {var f=new Fixture();var saved=f.Save();var tx=f.Tx();tx.FinancialMarker=true;tx.StageEntry(f.Command());Assert.Throws<InvalidOperationException>(()=>tx.Commit(()=>throw new InvalidOperationException("participant")));f.Unchanged(saved);}
    [Fact] public void PDR_T069_ReentryAndClosedWritesAbort()
    {var f=new Fixture();var saved=f.Save();var tx=f.Tx();tx.AfterStageMutation=_=>tx.Commit();Assert.Throws<InvalidOperationException>(()=>tx.StageEntry(f.Command()));Assert.False(tx.Commit());Assert.Throws<InvalidOperationException>(()=>tx.StageEntry(f.Command()));f.Unchanged(saved);}
    [Fact] public void PDR_T070_CompleteInMemoryReconstruction()
    {var f=new Fixture();var c=f.Command();f.Publish(c);var b=f.Backing;f.Backing=new(b.Owner,b.Available,b.Directions,b.ParentRiskCeiling,b.AccountingDomain){Version=b.Version,Fence=b.Fence,States=new(b.States),Receipts=new(b.Receipts),Entries=new(b.Entries),EntryReceipts=new(b.EntryReceipts),Dependencies=new(b.Dependencies)};f.Backing.Dependencies[f.Id]=f.Facts(f.Root.Nodes,f.Root.Edges,f.Root.History);var saved=f.Save();Assert.Equal(EntryLifecycleStatus.Replay,f.Tx().StageEntry(c).Status);f.Unchanged(saved);}
    [Fact] public void PDR_T071_MissingCanonicalHistoryHolds(){var f=new Fixture();f.Publish(f.Command(f.Facts(history:[])));}
    [Fact] public void PDR_T076_HugeUnknownPartition(){var f=new Fixture(huge:true);f.Publish(f.Command());Assert.True(f.OriginalResource.Granted.Margin.Value>BigInteger.Pow(10,80));}
    [Fact] public void PDR_T078_OneMissingProtectedUnit()
    {var f=new Fixture();f.Reject(f.Command(f.Facts(f.Root.Nodes.Select(x=>x.Id=="U"?x with{Retained=x.Retained-A(0,0,0,1)}:x))));}
    [Fact] public void PDR_T079_SourceArrayIsDetached()
    {var f=new Fixture();var nodes=f.Root.Nodes.ToArray();var facts=f.Facts(nodes);var c=f.Command(facts);var plan=f.Plan(c);nodes[0]=nodes[0] with{Retained=A(999,999,999,999)};var tx=f.Tx();Assert.Equal(EntryLifecycleStatus.Held,tx.StageEntry(plan).Status);Assert.True(tx.Commit());f.Financial();Assert.Equal(f.Root.Nodes[0],facts.Nodes[0]);}
    [Fact] public void PDR_T080_SharedWorkBudgetExhaustion()
    {var f=new Fixture();var c=f.Command();var snapshot=f.Snapshot(c);var seed=f.Root.CaptureWork+new ProtectedDependencyWork(Checks:99999-f.Root.CaptureWork.Units);var a=ProtectedDependencyEvaluator.Evaluate(snapshot,c,seed);Assert.Equal(ProtectedDependencyOutcome.Reject,a.Outcome);Assert.Equal("dependency-work",a.Reason);Assert.Equal(100000,a.Work.Units);var again=ProtectedDependencyEvaluator.Evaluate(snapshot,c,seed);Assert.Equal(a,again);f.Financial();}
    [Fact] public void PDR_T083_ForeignReceiptCannotBeReturned()
    {var f=new Fixture();var c=f.Command();f.Publish(c);var foreign=f.Order with{Receipt=EntryEligibilityTests.Receipt(f.Order.Receipt.Identity with{Owner=f.Backing.Owner with{UserId=Guid.NewGuid()}})};f.Reject(c with{Order=foreign});}
    [Fact] public void PDR_T084_ProjectionOmissionDoesNotRecycleGrant()
    {
        var f=new Fixture();f.Publish(f.Command());var retained=f.Backing.States[f.Id];var version=f.Backing.Version;
        f.Backing.States.Remove(f.Id); // Terminal record absent from the active projection; original receipts survive.
        var tx=f.Tx();var identity=f.Order.Receipt.Identity with{StageId=Guid.NewGuid(),ReservationId=Guid.NewGuid()};
        var result=new ReservationParticipant().Stage(tx,new(Guid.NewGuid(),identity,f.Order.Epoch,0,Guid.Empty,ReservationChangeKind.Admit,A(0,1,0)));
        Assert.Equal(ReservationStageStatus.Rejected,result.Status);Assert.Equal(BigInteger.Zero,tx.Resolve(identity,Guid.NewGuid()).ParentRiskRemaining.Value);
        tx.Rollback();Assert.Empty(f.Backing.States);Assert.Equal(version,f.Backing.Version);Assert.Equal(3,f.Backing.Receipts.Count);
        Assert.Equal(f.OriginalAvailable,f.Backing.Available);f.Backing.States.Add(f.Id,retained);f.Financial();
    }
    private static void Negative(int dimension)
    {var f=new Fixture();var v=dimension switch{0=>A(-1,11,5,13),1=>A(7,-1,5,13),2=>A(7,11,-1,13),_=>A(7,11,5,-1)};f.Reject(f.Command(f.Facts(f.Root.Nodes.Select(x=>x.Id=="A"?x with{Retained=v}:x))));}
    [Fact] public void PDR_T085_NegativeMargin()=>Negative(0);
    [Fact] public void PDR_T086_NegativeRisk()=>Negative(1);
    [Fact] public void PDR_T087_NegativeLogical()=>Negative(2);
    [Fact] public void PDR_T088_NegativeProtected()=>Negative(3);

    [Theory]
    [InlineData("items",32)] [InlineData("edges",64)] [InlineData("records",128)]
    [InlineData("bytes",65536)] [InlineData("identifier",256)] [InlineData("work",100000)]
    public void PDR_T080_O05_InclusiveMaximumAndOneOver(string dimension,int max)
    {
        bool Fits(int value)=>ProtectedDependencyBounds.Contains(dimension=="items"?value:0,dimension=="edges"?value:0,
            dimension=="records"?value:0,dimension=="bytes"?value:0,dimension=="identifier"?value:0,dimension=="work"?value:0);
        Assert.True(Fits(max));Assert.False(Fits(max+1));var f=new Fixture();f.Financial();
    }
    [Theory] [InlineData(32)] [InlineData(33)]
    public void PDR_T080_ItemCaptureIsBounded(int count)
    {
        var f=new Fixture(terminal:true);var nodes=Enumerable.Range(0,count).Select(i=>new ProtectedDependencyNode("n"+i,Guid.NewGuid(),Guid.NewGuid(),Guid.Empty,"b"+i,
            ProtectedDependencyState.Terminal,i==0?f.OriginalResource.Remaining:A(0,0,0),1,Fixture.Boundary));
        if(count==33)Assert.Throws<ArgumentException>(()=>f.Facts(nodes));
        else{f.Root=f.Facts(nodes);f.Backing.Dependencies[f.Id]=f.Root;f.Publish(f.Command(),ProtectedDependencyOutcome.Retain);}f.Financial();
    }
    [Theory] [InlineData(64)] [InlineData(65)]
    public void PDR_T080_EdgeCaptureIsBounded(int count)
    {var f=new Fixture();if(count==65)Assert.Throws<ArgumentException>(()=>f.Facts(edges:Enumerable.Repeat(new ProtectedDependencyEdge("A","B"),count)));else{f.Root=f.Facts(edges:Enumerable.Repeat(new ProtectedDependencyEdge("A","B"),count));f.Backing.Dependencies[f.Id]=f.Root;f.Publish(f.Command());}f.Financial();}
    [Theory] [InlineData(128)] [InlineData(129)]
    public void PDR_T080_RecordCaptureIsBounded(int count)
    {var f=new Fixture();var hs=Enumerable.Range(0,count).Select(i=>new ProtectedDependencyHistory("h"+i,i==0?"":"h"+(i-1),i+1)).ToArray();if(count==129)Assert.Throws<ArgumentException>(()=>f.Facts(history:hs));else{var full=f.Facts(history:hs);Assert.Equal(128,full.History.Count);f.Reject(f.Command(full));var accepted=128-f.Backing.Receipts.Count-f.Backing.EntryReceipts.Count-1;f.Root=f.Facts(history:hs.Take(accepted));f.Backing.Dependencies[f.Id]=f.Root;f.Publish(f.Command());}f.Financial();}
    [Theory] [InlineData(256)] [InlineData(257)]
    public void PDR_T080_StrictUtf8IdentifierBytes(int bytes)
    {var f=new Fixture();var id=new string('é',128)+(bytes==257?"x":"");var ns=f.Root.Nodes.Select(x=>x.Id=="A"?x with{Id=id}:x);if(bytes==257)Assert.Throws<ArgumentException>(()=>f.Facts(ns));else{f.Root=f.Facts(ns);f.Backing.Dependencies[f.Id]=f.Root;f.Publish(f.Command());}f.Financial();}
    [Fact] public void PDR_T080_StageAndCommitDoNotResetMeter()
    {var f=new Fixture();var c=f.Command();var plan=f.Plan(c);var initial=plan.Dependency!.Work.Units;var tx=f.Tx();Assert.Equal(EntryLifecycleStatus.Held,tx.StageEntry(plan).Status);var stage=tx.DependencyWork[c.OperationId];Assert.True(stage.Units>initial);Assert.True(tx.Commit());Assert.True(tx.DependencyWork[c.OperationId].Units>stage.Units);f.Financial();}
    [Fact] public void PDR_T080_TotalEvidenceMaximumIsSeparateFromWork()
    {
        var f=new Fixture();var baseBytes=f.Root.EvidenceBytes;var padding=65536-baseBytes;
        Assert.True(ProtectedDependencyBounds.Contains(3,0,1,baseBytes+padding,64,0));
        // Two full byte passes alone exceed W1: exact byte-quota equality is allowed,
        // but cannot bypass the independent work bound or materialize a truncated prefix.
        Assert.ThrowsAny<ArithmeticException>(()=>f.Facts(context:new byte[padding]));
        Assert.Throws<ArgumentException>(()=>f.Facts(context:new byte[padding+1]));f.Financial();
    }
    [Fact] public void PDR_T080_ExactWorkDebitAndNegativeSeed()
    {
        var spent=new ProtectedDependencyWork(Checks:99999);Assert.True(spent.TryDebit(new(Checks:1),out var full));
        Assert.Equal(100000,full.Units);Assert.False(full.TryDebit(new(Checks:1),out var unchanged));Assert.Equal(full,unchanged);
        var f=new Fixture();var c=f.Command();Assert.Equal(ProtectedDependencyOutcome.Reject,
            ProtectedDependencyEvaluator.Evaluate(f.Snapshot(c),c,new(Checks:-1)).Outcome);
        var snapshot=f.Snapshot(c);
        foreach(var over in new[]{false,true})
        {
            var delta=A(BigInteger.One<<(f.Profile.Limits.IntegerBits-(over?0:1)),0,0);
            var resource=snapshot.Reservation with{Granted=snapshot.Reservation.Granted+delta,Consumed=snapshot.Reservation.Consumed+delta};
            var admission=snapshot.Admission with{Request=snapshot.Admission.Request with{Amounts=resource.Granted},
                Next=snapshot.Admission.Next with{Granted=resource.Granted,Remaining=resource.Granted}};
            var result=ProtectedDependencyEvaluator.Evaluate(snapshot with{Reservation=resource,Admission=admission,
                State=snapshot.State! with{Consumed=resource.Consumed}},c);
            Assert.Equal(over?ProtectedDependencyOutcome.Reject:ProtectedDependencyOutcome.Hold,result.Outcome);
            if(over)Assert.Equal("original-numeric-bound",result.Reason);
        }
        var bad=f.Entry with{Version=f.Entry.Version+1,Head=c.OperationId,ReconciliationRequired=true,
            UnusedObservations=new(f.Entry.UnusedObservations.Append(f.Unused with{ProvenUnused=A(BigInteger.One<<f.Profile.Limits.IntegerBits,0,0)}))};
        var history=f.Backing.EntryReceipts.Values.Append(new(c,bad,EntryLifecycleStatus.Held)).ToArray();
        Assert.Equal(ProtectedDependencyOutcome.Reject,ProtectedDependencyEvaluator.ValidateCallerHistory(history,bad,
            f.OriginalResource,new(),f.Profile.Limits.IntegerBits).Outcome);f.Financial();
    }
    [Theory]
    [InlineData(5500,5905,true)] // 94,095 ordinary units + 5,905 prior checks.
    [InlineData(5500,5906,false)] // The same path would require 100,001.
    public void PDR_WorkSeed_ExactCumulativeBoundary(int bytes,long priorChecks,bool commits)
    {
        var f=new Fixture();f.Root=f.Facts(context:new byte[bytes]);f.Backing.Dependencies[f.Id]=f.Root;
        var c=f.Command();var saved=f.Save();var seed=f.Root.CaptureWork+new ProtectedDependencyWork(Checks:priorChecks);
        var plan=Assert.IsType<EntryLifecyclePlan>(EntryLifecyclePlan.Prepare(f.Snapshot(c),c,seed).Plan);
        var tx=f.Tx();tx.FinancialMarker=true;Assert.Equal(EntryLifecycleStatus.Held,tx.StageEntry(plan).Status);
        if(commits){Assert.True(tx.Commit());Assert.Equal(100000,tx.DependencyWork[c.OperationId].Units);f.Financial();}
        else{Assert.Throws<InvalidOperationException>(()=>tx.Commit());f.Unchanged(saved);}
    }

    [Theory] [InlineData(6000)] [InlineData(6500)] [InlineData(7000)]
    public void PDR_WorkSeed_OriginalBypassRollsBack(int bytes)
    {
        var f=new Fixture();f.Root=f.Facts(context:new byte[bytes]);f.Backing.Dependencies[f.Id]=f.Root;
        var c=f.Command();var snapshot=f.Snapshot(c);var saved=f.Save();
        var ordinary=EntryLifecyclePlan.Prepare(snapshot,c);
        foreach(var seed in new[]{new ProtectedDependencyWork(),new ProtectedDependencyWork(Checks:1),
            f.Root.CaptureWork with{Bytes=f.Root.CaptureWork.Bytes-1}})
        {
            var prepared=EntryLifecyclePlan.Prepare(snapshot,c,seed);
            Assert.Equal(ordinary.Dependency,prepared.Dependency);
            var tx=f.Tx();tx.FinancialMarker=true;
            Assert.Equal(EntryLifecycleStatus.Held,tx.StageEntry(Assert.IsType<EntryLifecyclePlan>(prepared.Plan)).Status);
            Assert.Throws<InvalidOperationException>(()=>tx.Commit());
            Assert.InRange(tx.DependencyWork[c.OperationId].Units,1,100000);f.Unchanged(saved);
        }
        if(bytes==7000)Assert.Equal(16202,f.Root.CaptureWork.Units);
    }

    [Fact] public void PDR_WorkSeed_RepeatedInitializationAndCombinedAccounting()
    {
        var f=new Fixture();var c=f.Command();var snapshot=f.Snapshot(c);
        var first=ProtectedDependencyEvaluator.Evaluate(snapshot,c);
        Assert.Equal(first,ProtectedDependencyEvaluator.Evaluate(snapshot,c,new()));
        var work=first.Work;
        for(var i=0;i<4;i++)
        {
            var nested=new ProtectedDependencyWork(Nodes:2,Edges:3,Records:4,Identifiers:5,
                IdentifierBytes:6,Bytes:7,Vectors:8,StagePasses:1,CommitPasses:1,Checks:9);
            Assert.True(work.TryDebit(nested,out var combined));
            var next=ProtectedDependencyEvaluator.Evaluate(snapshot,c,combined);
            Assert.Equal(first.Work+combined,next.Work+f.Root.CaptureWork);
            Assert.True(next.Work.Units>work.Units);work=next.Work;
        }
        var plan=f.Plan(c);
        Assert.True(plan.IsValidFor(snapshot,out var continued,new()));
        Assert.True(continued.Units>plan.Dependency!.Work.Units);
        Assert.True(plan.IsValidFor(snapshot,out var repeated,continued));
        Assert.True(repeated.Units>continued.Units);
        Assert.False(plan.IsValidFor(snapshot,out _,new(Checks:-1)));f.Financial();
    }

    [Fact] public void PDR_WorkSeed_MultipleOperationsReplayAndParticipantRollback()
    {
        var f=new Fixture();
        for(var i=0;i<3;i++)
        {
            var c=f.Command();var plan=Assert.IsType<EntryLifecyclePlan>(EntryLifecyclePlan.Prepare(f.Snapshot(c),c,new()).Plan);
            var tx=f.Tx();Assert.Equal(EntryLifecycleStatus.Held,tx.StageEntry(plan).Status);Assert.True(tx.Commit());
            Assert.True(tx.DependencyWork[c.OperationId].Bytes>=f.Root.CaptureWork.Bytes);
            var saved=f.Save();var replay=EntryLifecyclePlan.Prepare(f.Snapshot(c),c,new());
            Assert.Equal(EntryLifecycleStatus.Replay,replay.Status);
            Assert.Equal(EntryLifecycleStatus.Replay,f.Tx().StageEntry(plan).Status);f.Unchanged(saved);
        }
        var before=f.Save();var command=f.Command();var prepared=EntryLifecyclePlan.Prepare(f.Snapshot(command),command,new());
        var rollback=f.Tx();rollback.FinancialMarker=true;rollback.StageEntry(Assert.IsType<EntryLifecyclePlan>(prepared.Plan));
        Assert.Throws<InvalidOperationException>(()=>rollback.Commit(()=>throw new InvalidOperationException("seeded-participant")));
        f.Unchanged(before);
    }

    [Theory] [InlineData(10000)] [InlineData(15000)]
    public void PDR_T080_ExhaustionDuringStageOrCommitCannotPublish(int bytes)
    {
        var f=new Fixture();f.Root=f.Facts(context:new byte[bytes]);f.Backing.Dependencies[f.Id]=f.Root;
        var saved=f.Save();var tx=f.Tx();tx.FinancialMarker=true;var result=tx.StageEntry(f.Command());
        if(result.Status is EntryLifecycleStatus.Staged or EntryLifecycleStatus.Held)
            Assert.Throws<InvalidOperationException>(()=>tx.Commit());
        else Assert.False(tx.Commit());
        f.Unchanged(saved);
    }
}
