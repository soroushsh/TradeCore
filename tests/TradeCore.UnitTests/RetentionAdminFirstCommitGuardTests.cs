using System.Text.RegularExpressions;
using TradeCore.Infrastructure.Persistence.G02;

namespace TradeCore.UnitTests;

// Offline composition and conditional protocol-model regressions. The model
// assumes the documented PostgreSQL trigger/lock/savepoint semantics; it is NOT
// a PostgreSQL interpreter or an executed transaction/locking proof.
public sealed class RetentionAdminFirstCommitGuardTests
{
    private static bool HasImmediateFirstCommitDenial =>
        G02RetentionAdminDeferredGuardSql.FreezeGuards.Contains(
            "NEW.\"Status\" IS DISTINCT FROM 2 AND tc_finance.retention_admin_first_o_guard_v1", StringComparison.Ordinal);

    [Fact]
    public void FirstCommitDenialIsInTheImmediateControlTriggerRatherThanDrainedEventQueue()
    {
        var source = G02RetentionAdminDeferredGuardSql.FreezeGuards;
        Assert.True(HasImmediateFirstCommitDenial);
        Assert.Contains("NEW.\"OperationId\",false)",source);
        Assert.Contains("first O cannot leave Committed before commit",source);
        Assert.Contains("BEFORE UPDATE ON tc_finance.\"OperationControls\"",source);
        Assert.DoesNotContain("DEFERRABLE",source);
        Assert.Contains("NEW.\"OperationId\",true)",source);
        Assert.Contains("NEW.\"Kind\"<>8 OR NEW.\"AttemptNumber\"<>1 OR c.\"Status\"<>2",source);
    }

    [Fact]
    public void MarkerIsFullOwnedIdentityBoundSharedNonwaitingAndCannotSupplyAuthority()
    {
        var sql=G02RetentionAdminDeferredGuardSql.Definitions;
        Assert.Contains("CREATE FUNCTION tc_finance.retention_admin_first_o_guard_v1",sql);
        Assert.Contains("b:=uuid_send(u)||uuid_send(a)||uuid_send(v)||uuid_send(operation)",sql);
        Assert.Contains("FOR i IN 0..15 LOOP",sql);
        Assert.Contains("slot:=1413698112+i",sql);
        Assert.Contains("pg_catalog.pg_try_advisory_xact_lock_shared(slot,signed_value)",sql);
        Assert.Contains("l.mode='ShareLock' AND l.granted",sql);
        Assert.Contains("l.pid=pg_backend_pid() AND l.database=dbid",sql);
        Assert.Contains("l.classid=slot::oid AND l.objsubid=2",sql);
        Assert.Contains("one new administrative operation per transaction",sql);
        Assert.Contains("REVOKE ALL ON FUNCTION tc_finance.retention_admin_first_o_guard_v1(uuid,uuid,uuid,uuid,boolean) FROM PUBLIC",sql);
        Assert.DoesNotMatch(@"(?i)pg_advisory_(?:unlock|lock\()|\bxmin\b|\bcmin\b|hashtext|set_config|current_setting",sql);
        // All variable slots are a disjoint range from accepted retention_scope.
        Assert.True(1413698112>1413698048+19);
        Assert.Equal(6,Regex.Matches(sql,@"CREATE (?:OR REPLACE )?FUNCTION ").Count);
    }

    [Theory]
    [InlineData(0)]
    [InlineData(1)]
    [InlineData(2)]
    [InlineData(3)]
    [InlineData(8)]
    public void ConditionalProtocolModel_FirstOInvalidationCannotEscapeRepeatedEarlyChecks(int checks)
    {
        var model=new Protocol(HasImmediateFirstCommitDenial);
        model.ApplyFirst();
        for(var i=0;i<checks;i++) { Assert.True(model.FireConstraints()); model.Deferred=i%2==0; }
        Assert.False(model.TryState(4));
        Assert.True(model.FirstO);
        Assert.True(model.Commit());
        Assert.Equal(2,model.State);
    }

    [Theory]
    [InlineData(1)]
    [InlineData(3)]
    [InlineData(4)]
    public void ConditionalProtocolModel_AllNoncommittedDestinationsRejectAfterQueueDrain(int destination)
    {
        var model=new Protocol(HasImmediateFirstCommitDenial);model.ApplyFirst();
        Assert.True(model.FireConstraints());Assert.False(model.PendingEvents);
        Assert.False(model.TryState(destination));Assert.Equal(2,model.State);
    }

    [Fact]
    public void ConditionalProtocolModel_OriginalCounterexampleReallyCommitsFirstOInUnknown()
    {
        var old=new Protocol(false);old.ApplyFirst();Assert.True(old.FireConstraints());
        Assert.True(old.TryState(4));Assert.True(old.Commit());Assert.True(old.FirstO);Assert.Equal(4,old.State);
    }

    [Theory]
    [InlineData(false)]
    [InlineData(true)]
    public void ConditionalProtocolModel_LaterTransactionMayInvalidateButNeverRestoreOldO(bool duplicate)
    {
        var model=new Protocol(HasImmediateFirstCommitDenial);model.ApplyFirst();Assert.True(model.Commit());
        model.NextTransaction();Assert.False(model.FirstO);
        Assert.True(model.TryState(4));if(duplicate)Assert.True(model.TryState(4));
        Assert.False(model.TryState(2));Assert.True(model.Commit());Assert.True(model.O);Assert.Equal(4,model.State);
    }

    [Theory]
    [InlineData(false)]
    [InlineData(true)]
    public void ConditionalProtocolModel_SavepointReleaseRetainsMarkerAndRollbackRemovesOWithIt(bool release)
    {
        var model=new Protocol(HasImmediateFirstCommitDenial);var save=model.Save();
        model.ApplyFirst();Assert.True(model.FireConstraints());
        if(release) { Assert.False(model.TryState(4));Assert.True(model.Commit()); }
        else { model.Rollback(save);Assert.False(model.O);Assert.False(model.Marker);Assert.Equal(4,model.State);Assert.True(model.Commit()); }
    }

    [Fact]
    public void ConditionalProtocolModel_SubtransactionRollbackRestoresDrainedParentObligation()
    {
        var model=new Protocol(HasImmediateFirstCommitDenial);
        model.State=2;model.PendingEvents=true;var parent=model.Save();
        model.O=true;model.FirstO=true;model.Marker=HasImmediateFirstCommitDenial;
        Assert.True(model.FireConstraints());model.Rollback(parent);
        Assert.True(model.PendingEvents);Assert.False(model.O);Assert.False(model.Commit());
    }

    [Fact]
    public void ConditionalProtocolModel_MetadataUpdatesReplayAndSessionUnlockCannotRemoveMarker()
    {
        var model=new Protocol(HasImmediateFirstCommitDenial);model.ApplyFirst();
        for(var i=0;i<4;i++){Assert.True(model.TryState(2));Assert.True(model.FireConstraints());}
        // Session unlock changes session locks only; transaction marker persists.
        Assert.True(model.Marker);Assert.False(model.TryState(4));Assert.True(model.Commit());
    }

    private sealed class Protocol(bool immediateDenial)
    {
        public int State=4;public bool O,FirstO,Marker,PendingEvents,Deferred=true;
        public void ApplyFirst(){State=2;O=true;FirstO=true;Marker=immediateDenial;PendingEvents=true;}
        public bool TryState(int target)
        {
            if(O && State==4 && target==2)return false;
            if(Marker && target!=2)return false;
            // Existing defective deferred event only observes U->T, never T->U.
            if(State==4 && target==2)PendingEvents=true;
            State=target;return Deferred||FireConstraints();
        }
        public bool FireConstraints(){if(PendingEvents && (!O||State!=2))return false;PendingEvents=false;return true;}
        public bool Commit()=>FireConstraints() && (!O||State is 2 or 4);
        public void NextTransaction(){FirstO=false;Marker=false;PendingEvents=false;Deferred=true;}
        public (int,bool,bool,bool,bool,bool) Save()=>(State,O,FirstO,Marker,PendingEvents,Deferred);
        public void Rollback((int state,bool o,bool first,bool marker,bool pending,bool deferred) save)
            =>(State,O,FirstO,Marker,PendingEvents,Deferred)=save;
    }
}
