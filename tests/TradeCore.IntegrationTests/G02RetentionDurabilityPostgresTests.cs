extern alias Migrator;
using System.Diagnostics;
using System.Numerics;
using System.Text.Json;
using Npgsql;
using TradeCore.Application.FinancialArithmetic.Envelopes;
using TradeCore.Application.FinancialArithmetic.Reservations;
using TradeCore.Infrastructure.Persistence.G02;
using Administration = Migrator::TradeCore.DbMigrator.DevelopmentAdministration;
using Provisioning = Migrator::TradeCore.DbMigrator.FinancialServiceProvisioning;

namespace TradeCore.IntegrationTests;

// Committed synthetic evidence is retained. Each case disables only its new binding
// and revokes its three temporary endpoint grants; no fixture deletion or retry.
public sealed class G02RetentionDurabilityPostgresTests(Xunit.Abstractions.ITestOutputHelper output)
{
    private const string Endpoints = "tc_finance.capture_retention_v1(uuid,uuid,uuid,uuid,uuid),"
        + "tc_finance.load_retention_v1(uuid,uuid,uuid,uuid,bytea,bytea)," + G02RetentionStageSql.Signature;

    private sealed class Lease : IAsyncDisposable
    {
        internal G02FinancialBootstrapFixture Fixture = null!;
        internal NpgsqlConnection Admin = null!;
        internal static async Task<Lease> Create(bool wide = false)
        {
            await Provisioning.VerifyAsync();
            var lease = new Lease { Admin = new(Administration.AdministrativeTestConnection(Administration.AdministrativeConfiguration())) };
            try
            {
                await lease.Admin.OpenAsync();
                await using var tx = await lease.Admin.BeginTransactionAsync(System.Data.IsolationLevel.Serializable);
                lease.Fixture = await G02FinancialBootstrapFixture.Seed(lease.Admin,tx,wide,protectedObligation:true);
                await using var grant = new NpgsqlCommand("GRANT EXECUTE ON FUNCTION " + Endpoints + " TO tradecore_financial_test_runtime",lease.Admin,tx);
                await grant.ExecuteNonQueryAsync();
                await tx.CommitAsync();
                return lease;
            }
            catch { await lease.DisposeAsync(); throw; }
        }

        public async ValueTask DisposeAsync()
        {
            var failures=new List<Exception>();
            try
            {
                await using var cleanup=new NpgsqlConnection(Administration.AdministrativeTestConnection(Administration.AdministrativeConfiguration()));
                await cleanup.OpenAsync();
                await using(var target=new NpgsqlCommand("SELECT current_database()='tradecore_paper_test' AND session_user='postgres' AND current_user=session_user",cleanup))
                    Assert.True((bool)(await target.ExecuteScalarAsync())!);
                // A later binding failure cannot undo the already committed denial.
                await using(var tx=await cleanup.BeginTransactionAsync(System.Data.IsolationLevel.Serializable))
                {
                    await using var revoke = new NpgsqlCommand("SET LOCAL ROLE tradecore_paper_ledger_owner;REVOKE ALL ON FUNCTION " + Endpoints + " FROM tradecore_financial_test_runtime",cleanup,tx);
                    await revoke.ExecuteNonQueryAsync();
                    await tx.CommitAsync();
                }
                if(Fixture is not null)
                {
                    await using var tx=await cleanup.BeginTransactionAsync(System.Data.IsolationLevel.Serializable);
                    await using var disable = Fixture.Command(cleanup,tx,"""
                        SET LOCAL ROLE tradecore_paper_ledger_owner;
                        UPDATE tc_finance."ServiceAccountBindings" SET "Enabled"=false
                        WHERE "UserId"=@u AND "AccountId"=@a AND "VenueAccountId"=@v
                          AND "DatabaseLogin"='tradecore_financial_test_service' AND "PrincipalId"=@principal
                        """);
                    await disable.ExecuteNonQueryAsync();await tx.CommitAsync();
                }
            }
            catch(Exception error) { failures.Add(error); }
            finally
            {
                try { await Admin.DisposeAsync(); } catch(Exception error) { failures.Add(error); }
                try { await Provisioning.VerifyAsync(); } catch(Exception error) { failures.Add(error); }
            }
            if(failures.Count!=0)throw new AggregateException("Synthetic endpoint lease cleanup requires inspection; no automatic retry.",failures);
        }
    }

    private static async Task<NpgsqlConnection> OpenService()
    {
        var db = new NpgsqlConnection(Provisioning.Connection(Provisioning.Configuration()));
        await db.OpenAsync();
        await using var check = new NpgsqlCommand("""
            SELECT session_user='tradecore_financial_test_service' AND current_user=session_user
              AND current_database()='tradecore_paper_test' AND NOT r.rolsuper
              AND NOT pg_has_role(session_user,'tradecore_paper_ledger_owner','MEMBER')
              AND NOT has_database_privilege(session_user,current_database(),'CREATE,TEMP')
              AND NOT EXISTS (SELECT 1 FROM pg_class c JOIN pg_namespace n ON n.oid=c.relnamespace
                WHERE n.nspname IN ('public','tc_finance') AND c.relkind='r'
                  AND has_table_privilege(session_user,c.oid,'SELECT,INSERT,UPDATE,DELETE,TRUNCATE'))
            FROM pg_roles r WHERE r.rolname=session_user
            """,db);
        Assert.True((bool)(await check.ExecuteScalarAsync())!);
        return db;
    }

    [Fact]
    public async Task EndpointLeaseCleanupUsesFreshAdministrationAfterOriginalConnectionCloses()
    {
        var lease=await Lease.Create();var f=lease.Fixture;
        await lease.Admin.CloseAsync();await lease.DisposeAsync();
        await using var observer=new NpgsqlConnection(Administration.AdministrativeTestConnection(Administration.AdministrativeConfiguration()));await observer.OpenAsync();
        await using var tx=await observer.BeginTransactionAsync(System.Data.IsolationLevel.RepeatableRead);
        await using var check=f.Command(observer,tx,"SELECT NOT \"Enabled\" FROM tc_finance.\"ServiceAccountBindings\" WHERE \"UserId\"=@u AND \"AccountId\"=@a AND \"VenueAccountId\"=@v AND \"PrincipalId\"=@principal");
        Assert.True((bool)(await check.ExecuteScalarAsync())!);await tx.RollbackAsync();await Provisioning.VerifyAsync();
    }

    private static async Task<RetentionSnapshotMaterializer.Materialized> Capture(NpgsqlConnection db,NpgsqlTransaction tx,
        G02FinancialBootstrapFixture f,EntryLifecycleCommand command)
    {
        await using var read = f.Command(db,tx,"SELECT tc_finance.capture_retention_v1(@u,@a,@v,@rid,@operation)::text");
        read.Parameters.AddWithValue("operation",command.OperationId);
        using var json = JsonDocument.Parse(Assert.IsType<string>(await read.ExecuteScalarAsync()));
        return RetentionSnapshotMaterializer.Decode(json.RootElement,f.Identity.Owner,new());
    }

    private static TrustedRetainContext Context(G02FinancialBootstrapFixture f,EntryLifecycleCommand command,
        RetentionSnapshotMaterializer.Materialized captured) =>
        new(f.Identity.Owner,f.Principal,f.Deployment,f.Writer,f.Generation,f.Grant,17,command.OperationId,captured.Authority);

    private static ProtectedDependencyWork Work(G02FinancialBootstrapFixture f,EncodedWriterEnvelope envelope) =>
        WriterEnvelopeCodec.Decode(envelope.Bytes.AsSpan(),new(f.Identity.Owner.UserId,f.Identity.Owner.AccountId,f.Identity.Owner.VenueAccountId),
            new(WriterEnvelopeCodec.OperationWork)).Work.Cumulative;

    private async Task AssertOneSet(Lease lease,Guid operation)
    {
        await using var tx = await lease.Admin.BeginTransactionAsync(System.Data.IsolationLevel.RepeatableRead);
        await using var inspect = lease.Fixture.Command(lease.Admin,tx,"""
            SELECT (SELECT count(*) FROM tc_finance."FinancialOperationReceipts" WHERE "UserId"=@u AND "AccountId"=@a AND "VenueAccountId"=@v),
              (SELECT count(*) FROM tc_finance."RetainOperationEvidence" WHERE "UserId"=@u AND "AccountId"=@a AND "VenueAccountId"=@v AND "OperationId"=@operation),
              (SELECT count(*) FROM tc_finance."ReservationEventAmounts" WHERE "UserId"=@u AND "AccountId"=@a AND "VenueAccountId"=@v AND "EventVersion"=2
                AND "GrantedDelta"=0 AND "RemainingDelta"=0 AND "ConsumedDelta"=0 AND "ReleasedDelta"=0),
              (SELECT count(*) FROM tc_finance."ReservationBalances" WHERE "UserId"=@u AND "AccountId"=@a AND "VenueAccountId"=@v
                AND "Remaining"="Granted" AND "Consumed"=0 AND "Released"=0),
              (SELECT count(*) FROM tc_finance."OperationSeals" WHERE "UserId"=@u AND "AccountId"=@a AND "VenueAccountId"=@v AND "OperationId"=@operation),
              (SELECT count(*) FROM tc_finance."SecurityAuditEvents" WHERE "UserId"=@u AND "AccountId"=@a AND "VenueAccountId"=@v AND "OperationId"=@operation),
              (SELECT count(*) FROM tc_finance."FinancialOutbox" WHERE "UserId"=@u AND "AccountId"=@a AND "VenueAccountId"=@v AND "OperationId"=@operation),
              (SELECT "Version"::text FROM tc_finance."EntryLifecycleHeads" WHERE "UserId"=@u AND "AccountId"=@a AND "VenueAccountId"=@v AND "ReservationId"=@rid)
            """);
        inspect.Parameters.AddWithValue("operation",operation);
        await using(var rows = await inspect.ExecuteReaderAsync())
        {
            Assert.True(await rows.ReadAsync());
            foreach(var (index,expected) in new[]{(0,3L),(1,1L),(2,4L),(3,4L),(4,1L),(5,1L),(6,1L)})Assert.Equal(expected,rows.GetInt64(index));
            Assert.Equal("2",rows.GetString(7));Assert.False(await rows.ReadAsync());
        }
        await tx.RollbackAsync();
        output.WriteLine(JsonSerializer.Serialize(new{Operation=operation,Owner=lease.Fixture.Identity.Owner,CommittedSet=true,UnchangedDimensions=4,SingleOriginal=true}));
    }

    [Theory]
    [InlineData(false)]
    [InlineData(true)]
    public async Task AuthenticatedCommitAndFreshReplayPreserveOriginalWideFinancialSet(bool wide)
    {
        await using var lease = await Lease.Create(wide);var f=lease.Fixture;
        var command=f.RetainCommand();var original=f.EnvelopeFor(command);var work=Work(f,original);
        TrustedRetainContext context;RetainStageResult.Staged staged;
        await using(var service=await OpenService())
        await using(var tx=await service.BeginTransactionAsync(System.Data.IsolationLevel.Serializable))
        {
            context=Context(f,command,await Capture(service,tx,f,command));
            staged=Assert.IsType<RetainStageResult.Staged>(await RetentionTransactionParticipant.StageRetainAsync(service,tx,context,original.Bytes,command,work));
            await tx.CommitAsync();
        }
        await AssertOneSet(lease,command.OperationId);
        var before=await G02FinancialBootstrapPostgresTests.Fingerprints(lease.Admin);
        await using(var fresh=await OpenService())
        await using(var tx=await fresh.BeginTransactionAsync(System.Data.IsolationLevel.Serializable))
        {
            var replay=Assert.IsType<RetainStageResult.Replay>(await RetentionTransactionParticipant.StageRetainAsync(fresh,tx,
                context with{OriginalOperationId=Guid.NewGuid()},original.Bytes,command,work));
            Assert.Equal(staged.Result.ToArray(),replay.Result.ToArray());Assert.Equal(command.OperationId,replay.OperationId);
            await tx.CommitAsync();
        }
        foreach(var changed in new[]{command with{ConsumeOperationId=Guid.NewGuid()},command with{ReleaseOperationId=Guid.NewGuid()}})
        {
            await using var fresh=await OpenService();await using var tx=await fresh.BeginTransactionAsync(System.Data.IsolationLevel.Serializable);
            var conflict=Assert.IsType<RetainStageResult.Conflict>(await RetentionCallerBoundary.StageOrRollbackAsync(fresh,tx,context,original.Bytes,changed,work));
            Assert.Equal("TC002",conflict.Code);
            await using var usable=new NpgsqlCommand("SELECT 1",fresh);Assert.Equal(1,await usable.ExecuteScalarAsync());
        }
        Assert.Equal(before,await G02FinancialBootstrapPostgresTests.Fingerprints(lease.Admin));
    }

    [Fact]
    public async Task CallerMarkerCommitsWithFinancialSetAndPureRejectionRollsBackWholeCaller()
    {
        await using var lease=await Lease.Create();var f=lease.Fixture;var command=f.RetainCommand();var original=f.EnvelopeFor(command);var work=Work(f,original);
        TrustedRetainContext context;
        await using(var service=await OpenService())
        await using(var tx=await service.BeginTransactionAsync(System.Data.IsolationLevel.Serializable))
        {context=Context(f,command,await Capture(service,tx,f,command));await tx.RollbackAsync();}
        var before=await G02FinancialBootstrapPostgresTests.Fingerprints(lease.Admin);
        async Task Marker(NpgsqlTransaction tx)
        {
            // Privileged synthetic caller setup, explicitly separate from the
            // independently authenticated service cases. Runtime receives no TEMP.
            await using var marker=f.Command(lease.Admin,tx,"""
                CREATE TEMP TABLE g02_durable_caller_marker(operation uuid) ON COMMIT PRESERVE ROWS;
                INSERT INTO g02_durable_caller_marker VALUES (@operation);
                SET LOCAL SESSION AUTHORIZATION tradecore_financial_test_service;
                """);
            marker.Parameters.AddWithValue("operation",command.OperationId);await marker.ExecuteNonQueryAsync();
        }
        await using(var tx=await lease.Admin.BeginTransactionAsync(System.Data.IsolationLevel.Serializable))
        {
            await Marker(tx);
            var rejected=Assert.IsType<RetainStageResult.Rejected>(await RetentionCallerBoundary.StageOrRollbackAsync(lease.Admin,tx,
                context with{OriginalOperationId=Guid.NewGuid()},original.Bytes,command,work));
            Assert.Equal("original-operation",rejected.Code);
        }
        await using(var absent=new NpgsqlCommand("SELECT to_regclass('pg_temp.g02_durable_caller_marker') IS NULL",lease.Admin))
            Assert.True((bool)(await absent.ExecuteScalarAsync())!);
        Assert.Equal(before,await G02FinancialBootstrapPostgresTests.Fingerprints(lease.Admin));
        RetainStageResult.Staged staged;
        await using(var tx=await lease.Admin.BeginTransactionAsync(System.Data.IsolationLevel.Serializable))
        {
            await Marker(tx);
            staged=Assert.IsType<RetainStageResult.Staged>(await RetentionCallerBoundary.StageOrRollbackAsync(lease.Admin,tx,context,original.Bytes,command,work));
            await tx.CommitAsync();
        }
        await using(var marker=new NpgsqlCommand("SELECT operation FROM pg_temp.g02_durable_caller_marker",lease.Admin))
            Assert.Equal(command.OperationId,await marker.ExecuteScalarAsync());
        await using(var fresh=await OpenService())
        await using(var tx=await fresh.BeginTransactionAsync(System.Data.IsolationLevel.Serializable))
        {
            var replay=Assert.IsType<RetainStageResult.Replay>(await RetentionCallerBoundary.StageOrRollbackAsync(fresh,tx,context,original.Bytes,command,work));
            Assert.Equal(staged.Result.ToArray(),replay.Result.ToArray());await tx.CommitAsync();
        }
        await AssertOneSet(lease,command.OperationId);
        output.WriteLine("Caller marker and financial set committed on one connection/transaction under synthetic SET LOCAL SESSION AUTHORIZATION; independent service authentication is covered separately. No runtime TEMP grant.");
    }

    private static async Task WaitBlocked(NpgsqlConnection observer,int waiting,int blocking)
    {
        var clock=Stopwatch.StartNew();
        while(clock.Elapsed<TimeSpan.FromSeconds(10))
        {
            await using var check=new NpgsqlCommand("SELECT @blocking=ANY(pg_blocking_pids(@waiting)) AND EXISTS (SELECT 1 FROM pg_stat_activity WHERE pid=@waiting AND wait_event_type='Lock')",observer);
            check.Parameters.AddWithValue("blocking",blocking);check.Parameters.AddWithValue("waiting",waiting);
            if(await check.ExecuteScalarAsync() is true)return;
            await Task.Delay(25);
        }
        throw new TimeoutException("The required actual PostgreSQL lock contention was not observed.");
    }

    [Fact]
    public async Task AuthenticatedSameKeyContentionCommitsOneSetAndExplicitFreshReplayWithoutRetry()
    {
        await using var lease=await Lease.Create();var f=lease.Fixture;var command=f.RetainCommand();var original=f.EnvelopeFor(command);var work=Work(f,original);
        TrustedRetainContext context;
        await using(var capture=await OpenService())
        await using(var tx=await capture.BeginTransactionAsync(System.Data.IsolationLevel.Serializable))
        {context=Context(f,command,await Capture(capture,tx,f,command));await tx.RollbackAsync();}
        await using(var first=await OpenService())
        await using(var second=await OpenService())
        await using(var tx1=await first.BeginTransactionAsync(System.Data.IsolationLevel.Serializable))
        await using(var tx2=await second.BeginTransactionAsync(System.Data.IsolationLevel.Serializable))
        {
            Assert.NotEqual(first.ProcessID,second.ProcessID);
            var staged=Assert.IsType<RetainStageResult.Staged>(await RetentionTransactionParticipant.StageRetainAsync(first,tx1,context,original.Bytes,command,work));
            var contender=RetentionTransactionParticipant.StageRetainAsync(second,tx2,context,original.Bytes,command,work);
            var firstCommitted=false;
            try
            {
                await WaitBlocked(lease.Admin,second.ProcessID,first.ProcessID);Assert.False(contender.IsCompleted);
                await tx1.CommitAsync();firstCommitted=true;
                var error=await Assert.ThrowsAsync<PostgresException>(()=>contender);Assert.Equal("40001",error.SqlState);
                output.WriteLine(JsonSerializer.Serialize(new{Blocked=second.ProcessID,Blocker=first.ProcessID,SqlState=error.SqlState,Retried=false}));
            }
            finally
            {
                if(!firstCommitted)await tx1.RollbackAsync();
                try { await contender; } catch(PostgresException) { }
                await tx2.RollbackAsync();
            }
            await using var fresh=await OpenService();await using var tx3=await fresh.BeginTransactionAsync(System.Data.IsolationLevel.Serializable);
            var replay=Assert.IsType<RetainStageResult.Replay>(await RetentionTransactionParticipant.StageRetainAsync(fresh,tx3,context,original.Bytes,command,work));
            Assert.Equal(staged.Result.ToArray(),replay.Result.ToArray());await tx3.CommitAsync();
        }
        await AssertOneSet(lease,command.OperationId);
    }

    private static NpgsqlCommand PreparedStage(NpgsqlConnection db,NpgsqlTransaction tx,G02FinancialBootstrapFixture f,
        EntryLifecycleCommand command,EncodedWriterEnvelope original,RetentionSnapshotMaterializer.Materialized captured)
    {
        var plan=Assert.IsType<EntryLifecyclePlan>(EntryLifecyclePlan.Prepare(captured.Snapshot,command,captured.Work).Plan);
        Assert.True(plan.IsValidFor(captured.Snapshot,out var checkedWork));Assert.True(checkedWork.TryDebit(new(StagePasses:1,CommitPasses:1),out var finalWork));
        var a=captured.Authority;
        var values=new object[]{f.Identity.Owner.UserId,f.Identity.Owner.AccountId,f.Identity.Owner.VenueAccountId,command.OperationId,
            original.Bytes.ToArray(),RetentionRecordCodec.EncodeCommand(command),a.RecoveryVersion,a.AuthorizationVersion,a.AuthorizationHead,a.PermissionRevision,
            a.AccountVersion,a.AccountHead,a.WriterAuthorityVersion,f.Generation,f.Grant,new BigInteger(17),a.LifecycleVersion,a.LifecycleHead,
            a.ParentVersion,a.ParentHead,a.ReservationVersion,a.ReservationHead,a.DependencyVersion,a.DependencyHead,
            RetentionRecordCodec.EncodeState(plan.Next),RetentionRecordCodec.EncodeResult(new(command.OperationId,1,plan.Next.Version,plan.Next.Head,
                a.DependencyVersion,a.DependencyHead,captured.Snapshot.Reservation.Remaining,finalWork)),RetentionRecordCodec.EncodeWork(finalWork),1};
        var call=new NpgsqlCommand("SELECT * FROM tc_finance.stage_retain_protection_v1("+string.Join(',',Enumerable.Range(0,values.Length).Select(i=>"@p"+i))+")",db,tx){CommandTimeout=30};
        for(var i=0;i<values.Length;i++)call.Parameters.AddWithValue("p"+i,values[i]);
        return call;
    }

    [Theory]
    [InlineData(false)]
    [InlineData(true)]
    public async Task BusinessLockExpiryHitsFinalPrewriteGateAndRollsBackEveryTable(bool lifecycle)
    {
        await using var lease=await Lease.Create();var f=lease.Fixture;var command=f.RetainCommand();var original=f.EnvelopeFor(command);
        RetentionSnapshotMaterializer.Materialized captured;
        await using(var capture=await OpenService())
        await using(var tx=await capture.BeginTransactionAsync(System.Data.IsolationLevel.Serializable))
        {captured=await Capture(capture,tx,f,command);await tx.RollbackAsync();}
        await using(var setup=await lease.Admin.BeginTransactionAsync(System.Data.IsolationLevel.Serializable))
        {
            await using var expiry=f.Command(lease.Admin,setup,"""
                UPDATE tc_finance."AuthorizationAuthorityHeads" SET "ExpiresUtc"=clock_timestamp()+interval '5 seconds'
                WHERE "PrincipalKind"=2 AND "PrincipalId"=@principal AND "ScopeKind"=2 AND "ScopeId"=@a
                  AND "UserId"=@u AND "AccountId"=@a AND "VenueAccountId"=@v
                """);
            Assert.Equal(1,await expiry.ExecuteNonQueryAsync());await setup.CommitAsync();
        }
        var before=await G02FinancialBootstrapPostgresTests.Fingerprints(lease.Admin);
        await using var blocker=new NpgsqlConnection(Administration.AdministrativeTestConnection(Administration.AdministrativeConfiguration()));await blocker.OpenAsync();
        await using var held=await blocker.BeginTransactionAsync(System.Data.IsolationLevel.Serializable);
        await using(var locked=f.Command(blocker,held,lifecycle
            ? "SELECT 1 FROM tc_finance.\"EntryLifecycleHeads\" WHERE \"UserId\"=@u AND \"AccountId\"=@a AND \"VenueAccountId\"=@v AND \"ReservationId\"=@rid FOR UPDATE"
            : "SELECT 1 FROM tc_finance.\"ParentTradeIntents\" WHERE \"UserId\"=@u AND \"AccountId\"=@a AND \"VenueAccountId\"=@v AND \"ParentId\"=@parent FOR UPDATE"))
            Assert.Equal(1,await locked.ExecuteScalarAsync());
        await using var service=await OpenService();await using var txService=await service.BeginTransactionAsync(System.Data.IsolationLevel.Serializable);
        // The dedicated role's normal two-second lock bound must not end this
        // explicitly bounded five-second expiry probe before the target gate.
        await using(var timeout=new NpgsqlCommand("SET LOCAL lock_timeout='15s';SET LOCAL statement_timeout='25s'",service,txService))
            await timeout.ExecuteNonQueryAsync();
        await using var call=PreparedStage(service,txService,f,command,original,captured);var pending=call.ExecuteNonQueryAsync();
        var released=false;var serviceRolledBack=false;
        try
        {
            await WaitBlocked(lease.Admin,service.ProcessID,blocker.ProcessID);Assert.False(pending.IsCompleted);
            var clock=Stopwatch.StartNew();bool expired=false;
            while(clock.Elapsed<TimeSpan.FromSeconds(10))
            {
                await using var timing=new NpgsqlCommand("SELECT \"ExpiresUtc\"<=clock_timestamp() FROM tc_finance.\"AuthorizationAuthorityHeads\" WHERE \"PrincipalId\"=@principal",lease.Admin);
                timing.Parameters.AddWithValue("principal",f.Principal);
                if(await timing.ExecuteScalarAsync() is true){expired=true;break;}await Task.Delay(25);
            }
            Assert.True(expired);await held.RollbackAsync();released=true;
            var error=await Assert.ThrowsAsync<PostgresException>(()=>pending);Assert.Equal("TC004",error.SqlState);
            Assert.Equal("retention permission expired before financial write",error.MessageText);
            await using var aborted=new NpgsqlCommand("SELECT 1",service,txService);
            var unusable=await Assert.ThrowsAsync<PostgresException>(()=>aborted.ExecuteScalarAsync());Assert.Equal("25P02",unusable.SqlState);
            var rejected=Assert.IsType<RetainStageResult.Rejected>(await RetentionCallerBoundary.RollbackAndMapAsync(txService,error));
            serviceRolledBack=true;Assert.Equal("TC004",rejected.Code);
            await using var usable=new NpgsqlCommand("SELECT 1",service);Assert.Equal(1,await usable.ExecuteScalarAsync());
            output.WriteLine(JsonSerializer.Serialize(new{BusinessLock=lifecycle?"lifecycle":"parent",SqlState=error.SqlState,FinalPrewrite=true,ExpiredByServerClock=true}));
        }
        finally
        {
            if(!released)await held.RollbackAsync();
            try { await pending; } catch(PostgresException) { }
            if(!serviceRolledBack)await txService.RollbackAsync();
        }
        Assert.Equal(before,await G02FinancialBootstrapPostgresTests.Fingerprints(lease.Admin));
    }
}
