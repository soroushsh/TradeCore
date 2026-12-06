extern alias Migrator;
using System.Text.Json;
using System.Text.Json.Nodes;
using System.Numerics;
using Npgsql;
using TradeCore.Application.FinancialArithmetic.Envelopes;
using TradeCore.Application.FinancialArithmetic.Reservations;
using TradeCore.Infrastructure.Persistence.G02;
using Administration = Migrator::TradeCore.DbMigrator.DevelopmentAdministration;
using Provisioning = Migrator::TradeCore.DbMigrator.FinancialServiceProvisioning;

namespace TradeCore.IntegrationTests;

public sealed class G02FinancialBootstrapPostgresTests
{
    private readonly Xunit.Abstractions.ITestOutputHelper output;
    public G02FinancialBootstrapPostgresTests(Xunit.Abstractions.ITestOutputHelper output)=>this.output=output;

    private async Task AssertRestored(NpgsqlConnection db,string[] before)
    {
        var after=await Fingerprints(db);
        Assert.Equal(89,before.Length);Assert.Equal(before,after);
        output.WriteLine(JsonSerializer.Serialize(new{Database="tradecore_paper_test",TableCount=after.Length,Before=before,After=after,Equal=true}));
    }
    [Theory]
    [InlineData(false)]
    [InlineData(true)]
    public async Task UnknownOrExplicitlyMissingCommandFactsStageOnlyConservativeHold(bool missingFacts)
    {
        await using var db=new NpgsqlConnection(Administration.AdministrativeTestConnection(Administration.AdministrativeConfiguration()));
        await db.OpenAsync();var before=await Fingerprints(db);
        await using(var tx=await db.BeginTransactionAsync(System.Data.IsolationLevel.Serializable))
        {
            var f=await G02FinancialBootstrapFixture.Seed(db,tx,true,unknownDependencies:!missingFacts);
            await G02RetentionReadBoundaryPostgresTests.Prepare(db,tx,0);
            var command=f.RetainCommand();if(missingFacts)command=command with{Dependency=command.Dependency! with{Facts=null}};
            var original=f.EnvelopeFor(command);
            var (context,work)=await CaptureContext(db,tx,f,command,original);
            var staged=Assert.IsType<RetainStageResult.Staged>(await RetentionTransactionParticipant.StageRetainAsync(db,tx,context,original.Bytes,command,work));
            Assert.Equal(2,staged.Outcome);
            await using(var inspect=f.Command(db,tx,"""
                RESET SESSION AUTHORIZATION;SET LOCAL ROLE tradecore_paper_ledger_owner;SET CONSTRAINTS ALL IMMEDIATE;
                SELECT h."Held",l."CanonicalState",o."Status",o."Reason",
                  (SELECT count(*) FROM tc_finance."ReservationBalances" b WHERE b."UserId"=@u AND b."AccountId"=@a AND b."VenueAccountId"=@v
                    AND b."ReservationId"=@rid AND b."Consumed"=0 AND b."Released"=0 AND b."Remaining"=b."Granted")
                FROM tc_finance."AccountAuthorityHeads" h JOIN tc_finance."EntryLifecycleHeads" l USING ("UserId","AccountId","VenueAccountId")
                  JOIN tc_finance."DependencyObservations" o USING ("UserId","AccountId","VenueAccountId","ReservationId")
                WHERE h."UserId"=@u AND h."AccountId"=@a AND h."VenueAccountId"=@v AND l."ReservationId"=@rid
                """))
            await using(var r=await inspect.ExecuteReaderAsync())
            {
                Assert.True(await r.ReadAsync());Assert.True(r.GetBoolean(0));Assert.True(RetentionRecordCodec.DecodeState(r.GetFieldValue<byte[]>(1)).ReconciliationRequired);
                Assert.Equal(2,r.GetInt32(2));Assert.Equal(missingFacts?"missing-authoritative-dependencies":"unknown-retained",System.Text.Encoding.UTF8.GetString(r.GetFieldValue<byte[]>(3)));
                Assert.Equal(4,r.GetInt64(4));
            }
            await tx.RollbackAsync();
        }
        await AssertRestored(db,before);await Provisioning.VerifyAsync();
    }

    [Theory]
    [InlineData("AccountAuthorityHeads","UPDATE")]
    [InlineData("EntryLifecycleHeads","UPDATE")]
    [InlineData("FinancialOperationReceipts","INSERT")]
    [InlineData("ReservationEvents","INSERT")]
    [InlineData("ReservationEventAmounts","INSERT")]
    [InlineData("OperationEffects","INSERT")]
    [InlineData("DependencyObservations","INSERT")]
    [InlineData("RetainOperationEvidence","INSERT")]
    [InlineData("SecurityAuditEvents","INSERT")]
    [InlineData("FinancialOutbox","INSERT")]
    [InlineData("OperationSeals","INSERT")]
    public async Task FailureAfterEveryFinancialWriteAbortsTheCallerMarkerAndEntireSet(string table,string operation)
    {
        await using var db=new NpgsqlConnection(Administration.AdministrativeTestConnection(Administration.AdministrativeConfiguration()));
        await db.OpenAsync();var before=await Fingerprints(db);
        await using(var tx=await db.BeginTransactionAsync(System.Data.IsolationLevel.Serializable))
        {
            var f=await G02FinancialBootstrapFixture.Seed(db,tx);
            await G02RetentionReadBoundaryPostgresTests.Prepare(db,tx,0);
            var command=f.RetainCommand();var original=f.EnvelopeFor(command);
            await using(var install=new NpgsqlCommand($"""
                RESET ROLE;CREATE TEMP TABLE g02_failure_marker(id uuid) ON COMMIT DROP;
                INSERT INTO g02_failure_marker VALUES ('{command.OperationId}');
                SET LOCAL ROLE tradecore_paper_ledger_owner;
                CREATE FUNCTION tc_finance.inject_m05_failure() RETURNS trigger LANGUAGE plpgsql SET search_path=pg_catalog,pg_temp AS $$
                  BEGIN RAISE EXCEPTION USING ERRCODE='P9901',MESSAGE='synthetic financial write fault';END $$;
                REVOKE ALL ON FUNCTION tc_finance.inject_m05_failure() FROM PUBLIC;
                CREATE TRIGGER injected_m05_fault AFTER {operation} ON tc_finance."{table}" FOR EACH ROW EXECUTE FUNCTION tc_finance.inject_m05_failure();
                """,db,tx))await install.ExecuteNonQueryAsync();
            var (context,work)=await CaptureContext(db,tx,f,command,original);
            var error=await Assert.ThrowsAsync<PostgresException>(()=>RetentionTransactionParticipant.StageRetainAsync(db,tx,context,original.Bytes,command,work));
            Assert.Equal("P9901",error.SqlState);
            await using(var noSalvage=new NpgsqlCommand("SELECT 1",db,tx))
            {
                var invalid=await Assert.ThrowsAsync<PostgresException>(()=>noSalvage.ExecuteScalarAsync());Assert.Equal("25P02",invalid.SqlState);
            }
            await tx.RollbackAsync();
        }
        await AssertRestored(db,before);
        await using(var absent=new NpgsqlCommand("SELECT to_regclass('pg_temp.g02_failure_marker') IS NULL AND to_regprocedure('tc_finance.inject_m05_failure()') IS NULL",db))
            Assert.True((bool)(await absent.ExecuteScalarAsync())!);
        await Provisioning.VerifyAsync();
    }

    [Theory]
    [InlineData(false)]
    [InlineData(true)]
    public async Task DeferredFinancialFaultThrowsBeforeStagedOrSameTransactionReplayAndRollsBackEverything(bool replay)
    {
        await using var db=new NpgsqlConnection(Administration.AdministrativeTestConnection(Administration.AdministrativeConfiguration()));
        await db.OpenAsync();var before=await Fingerprints(db);
        await using(var tx=await db.BeginTransactionAsync(System.Data.IsolationLevel.Serializable))
        {
            var f=await G02FinancialBootstrapFixture.Seed(db,tx);
            await G02RetentionReadBoundaryPostgresTests.Prepare(db,tx,0);
            var command=f.RetainCommand();var original=f.EnvelopeFor(command);
            await using(var marker=new NpgsqlCommand("""
                RESET ROLE; CREATE TEMP TABLE g02_deferred_marker(id integer) ON COMMIT DROP;
                INSERT INTO g02_deferred_marker VALUES (1);
                SET CONSTRAINTS ALL IMMEDIATE; SET CONSTRAINTS ALL DEFERRED;
                SET LOCAL ROLE tradecore_paper_ledger_owner;
                """,db,tx))await marker.ExecuteNonQueryAsync();
            var (context,work)=await CaptureContext(db,tx,f,command,original);
            if(replay)Assert.IsType<RetainStageResult.Staged>(await RetentionTransactionParticipant.StageRetainAsync(db,tx,context,original.Bytes,command,work));
            var target=replay?"AccountAuthorityHeads":"FinancialOutbox";
            var operation=replay?"UPDATE":"INSERT";
            await using(var inject=f.Command(db,tx,$"""
                RESET SESSION AUTHORIZATION; SET LOCAL ROLE tradecore_paper_ledger_owner;
                CREATE FUNCTION tc_finance.inject_m05_deferred_fault() RETURNS trigger LANGUAGE plpgsql SET search_path=pg_catalog,pg_temp AS $$
                  BEGIN RAISE EXCEPTION USING ERRCODE='P9902',MESSAGE='synthetic deferred financial fault';END $$;
                REVOKE ALL ON FUNCTION tc_finance.inject_m05_deferred_fault() FROM PUBLIC;
                CREATE CONSTRAINT TRIGGER injected_m05_deferred_fault AFTER {operation} ON tc_finance."{target}"
                  DEFERRABLE INITIALLY DEFERRED FOR EACH ROW EXECUTE FUNCTION tc_finance.inject_m05_deferred_fault();
                """))await inject.ExecuteNonQueryAsync();
            if(replay)
            {
                await using var pending=f.Command(db,tx,"""
                    UPDATE tc_finance."AccountAuthorityHeads" SET "Version"="Version"
                    WHERE "UserId"=@u AND "AccountId"=@a AND "VenueAccountId"=@v;
                    """);
                Assert.Equal(1,await pending.ExecuteNonQueryAsync());
            }
            await using(var service=new NpgsqlCommand("RESET ROLE; SET LOCAL SESSION AUTHORIZATION tradecore_financial_test_service",db,tx))await service.ExecuteNonQueryAsync();
            var error=await Assert.ThrowsAsync<PostgresException>(()=>RetentionTransactionParticipant.StageRetainAsync(db,tx,context,original.Bytes,command,work));
            Assert.Equal("P9902",error.SqlState);
            await using(var noSalvage=new NpgsqlCommand("SELECT 1",db,tx))
                Assert.Equal("25P02",(await Assert.ThrowsAsync<PostgresException>(()=>noSalvage.ExecuteScalarAsync())).SqlState);
            await tx.RollbackAsync();
        }
        await AssertRestored(db,before);
        await using(var absent=new NpgsqlCommand("""
            SELECT to_regclass('pg_temp.g02_deferred_marker') IS NULL
              AND to_regprocedure('tc_finance.inject_m05_deferred_fault()') IS NULL
              AND NOT EXISTS(SELECT 1 FROM pg_trigger WHERE tgname='injected_m05_deferred_fault')
            """,db))Assert.True((bool)(await absent.ExecuteScalarAsync())!);
        await Provisioning.VerifyAsync();
    }

    [Theory]
    [InlineData(false)]
    [InlineData(true)]
    public async Task SuccessfulStagingAndReplayRestoreDeferredConstraintsForCallerContinuation(bool replay)
    {
        await using var db=new NpgsqlConnection(Administration.AdministrativeTestConnection(Administration.AdministrativeConfiguration()));
        await db.OpenAsync();var before=await Fingerprints(db);
        await using(var tx=await db.BeginTransactionAsync(System.Data.IsolationLevel.Serializable))
        {
            var f=await G02FinancialBootstrapFixture.Seed(db,tx);
            await G02RetentionReadBoundaryPostgresTests.Prepare(db,tx,0);
            await using(var marker=new NpgsqlCommand("""
                RESET ROLE;
                CREATE TEMP TABLE g02_continuation_parent(id integer PRIMARY KEY) ON COMMIT DROP;
                CREATE TEMP TABLE g02_continuation_child(id integer REFERENCES g02_continuation_parent(id) DEFERRABLE INITIALLY DEFERRED) ON COMMIT DROP;
                GRANT INSERT ON g02_continuation_parent,g02_continuation_child TO tradecore_financial_test_runtime;
                SET LOCAL ROLE tradecore_paper_ledger_owner;
                """,db,tx))await marker.ExecuteNonQueryAsync();
            var command=f.RetainCommand();var original=f.EnvelopeFor(command);
            var (context,work)=await CaptureContext(db,tx,f,command,original);
            Assert.IsType<RetainStageResult.Staged>(await RetentionTransactionParticipant.StageRetainAsync(db,tx,context,original.Bytes,command,work));
            if(replay)Assert.IsType<RetainStageResult.Replay>(await RetentionTransactionParticipant.StageRetainAsync(db,tx,context,original.Bytes,command,work));
            // This child would fail immediately if the participant left constraints IMMEDIATE.
            await using(var child=new NpgsqlCommand("INSERT INTO g02_continuation_child VALUES (1)",db,tx))Assert.Equal(1,await child.ExecuteNonQueryAsync());
            await using(var usable=new NpgsqlCommand("SELECT 1",db,tx))Assert.Equal(1,await usable.ExecuteScalarAsync());
            await using(var parent=new NpgsqlCommand("INSERT INTO g02_continuation_parent VALUES (1); SET CONSTRAINTS ALL IMMEDIATE",db,tx))await parent.ExecuteNonQueryAsync();
            await tx.RollbackAsync();
        }
        await AssertRestored(db,before);
        await using(var absent=new NpgsqlCommand("SELECT to_regclass('pg_temp.g02_continuation_parent') IS NULL AND to_regclass('pg_temp.g02_continuation_child') IS NULL",db))
            Assert.True((bool)(await absent.ExecuteScalarAsync())!);
        await Provisioning.VerifyAsync();
    }

    internal static async Task<(TrustedRetainContext,ProtectedDependencyWork)> CaptureContext(NpgsqlConnection db,NpgsqlTransaction tx,
        G02FinancialBootstrapFixture f,EntryLifecycleCommand command,TradeCore.Application.FinancialArithmetic.Envelopes.EncodedWriterEnvelope original)
    {
        await using(var grant=new NpgsqlCommand($"""
            GRANT EXECUTE ON FUNCTION tc_finance.capture_retention_v1(uuid,uuid,uuid,uuid,uuid),
              tc_finance.load_retention_v1(uuid,uuid,uuid,uuid,bytea,bytea),{G02RetentionStageSql.Signature} TO tradecore_financial_test_runtime;
            RESET ROLE;SET LOCAL SESSION AUTHORIZATION tradecore_financial_test_service;
            """,db,tx))await grant.ExecuteNonQueryAsync();
        var e=TradeCore.Application.FinancialArithmetic.Envelopes.WriterEnvelopeCodec.Decode(original.Bytes.AsSpan(),
            new(f.Identity.Owner.UserId,f.Identity.Owner.AccountId,f.Identity.Owner.VenueAccountId),
            new(TradeCore.Application.FinancialArithmetic.Envelopes.WriterEnvelopeCodec.OperationWork));
        await using var read=f.Command(db,tx,"SELECT tc_finance.capture_retention_v1(@u,@a,@v,@rid,@operation)::text");read.Parameters.AddWithValue("operation",command.OperationId);
        using var document=JsonDocument.Parse((string)(await read.ExecuteScalarAsync())!);
        var m=RetentionSnapshotMaterializer.Decode(document.RootElement,f.Identity.Owner,new());
        return (new(f.Identity.Owner,f.Principal,f.Deployment,f.Writer,f.Generation,f.Grant,17,command.OperationId,m.Authority),e.Work.Cumulative);
    }

    [Fact]
    public async Task ServerIntegerPackingUsesExactQuotientsAtWideNonPowerOfTwoBoundaries()
    {
        await using var db=await G02SchemaPostgresTests.OpenFixtureConnection();
        await using var tx=await db.BeginTransactionAsync(System.Data.IsolationLevel.Serializable);
        await G02RetentionReadBoundaryPostgresTests.Prepare(db,tx,0);
        foreach(var value in new[]{BigInteger.Pow(10,80)+254,BigInteger.Pow(10,80)+255,BigInteger.Pow(10,80)+256,
            BigInteger.Pow(10,80)+257,(BigInteger.One<<4095)-1})
        {
            await using var cmd=new NpgsqlCommand("SELECT tc_finance.retention_pack_integer_v1(@n)",db,tx);cmd.Parameters.AddWithValue("n",value);
            var raw=value.ToByteArray();var expected=new byte[4+raw.Length];
            System.Buffers.Binary.BinaryPrimitives.WriteUInt32LittleEndian(expected,(uint)raw.Length);raw.CopyTo(expected,4);
            Assert.Equal(expected,Assert.IsType<byte[]>(await cmd.ExecuteScalarAsync()));
        }
        await tx.RollbackAsync();
    }

    [Fact]
    public async Task DirectRuntimeEndpointRejectsChangedTemplatesOriginalFloorsAndAuthorityWithoutPartialWrites()
    {
        await using var db=new NpgsqlConnection(Administration.AdministrativeTestConnection(Administration.AdministrativeConfiguration()));
        await db.OpenAsync();var before=await Fingerprints(db);
        await using(var tx=await db.BeginTransactionAsync(System.Data.IsolationLevel.Serializable))
        {
            var f=await G02FinancialBootstrapFixture.Seed(db,tx,true);
            await G02RetentionReadBoundaryPostgresTests.Prepare(db,tx,0);var command=f.RetainCommand();var original=f.EnvelopeFor(command);
            await using(var grant=new NpgsqlCommand($"""
                GRANT EXECUTE ON FUNCTION tc_finance.capture_retention_v1(uuid,uuid,uuid,uuid,uuid),{G02RetentionStageSql.Signature} TO tradecore_financial_test_runtime;
                RESET ROLE;SET LOCAL SESSION AUTHORIZATION tradecore_financial_test_service;
                """,db,tx))await grant.ExecuteNonQueryAsync();
            RetentionSnapshotMaterializer.Materialized initial;
            var e=TradeCore.Application.FinancialArithmetic.Envelopes.WriterEnvelopeCodec.Decode(original.Bytes.AsSpan(),
                new(f.Identity.Owner.UserId,f.Identity.Owner.AccountId,f.Identity.Owner.VenueAccountId),
                new(TradeCore.Application.FinancialArithmetic.Envelopes.WriterEnvelopeCodec.OperationWork));
            await using(var read=f.Command(db,tx,"SELECT tc_finance.capture_retention_v1(@u,@a,@v,@rid,@operation)::text"))
            {
                read.Parameters.AddWithValue("operation",command.OperationId);using var doc=JsonDocument.Parse((string)(await read.ExecuteScalarAsync())!);
                initial=RetentionSnapshotMaterializer.Decode(doc.RootElement,f.Identity.Owner,e.Work.Cumulative);
            }
            var prepared=Assert.IsType<EntryLifecyclePlan>(EntryLifecyclePlan.Prepare(initial.Snapshot,command,initial.Work).Plan);
            Assert.True(prepared.IsValidFor(initial.Snapshot,out var checkedWork));Assert.True(checkedWork.TryDebit(new(StagePasses:1,CommitPasses:1),out var work));
            var a=initial.Authority;var result=RetentionRecordCodec.EncodeResult(new(command.OperationId,1,prepared.Next.Version,prepared.Next.Head,
                a.DependencyVersion,a.DependencyHead,initial.Snapshot.Reservation.Remaining,work));
            var values=new object[]{f.Identity.Owner.UserId,f.Identity.Owner.AccountId,f.Identity.Owner.VenueAccountId,command.OperationId,
                original.Bytes.ToArray(),RetentionRecordCodec.EncodeCommand(command),a.RecoveryVersion,a.AuthorizationVersion,a.AuthorizationHead,a.PermissionRevision,
                a.AccountVersion,a.AccountHead,a.WriterAuthorityVersion,f.Generation,f.Grant,new BigInteger(17),a.LifecycleVersion,a.LifecycleHead,
                a.ParentVersion,a.ParentHead,a.ReservationVersion,a.ReservationHead,a.DependencyVersion,a.DependencyHead,
                RetentionRecordCodec.EncodeState(prepared.Next),result,RetentionRecordCodec.EncodeWork(work),1};
            foreach(var (index,value,state) in new (int,object,string)[]{
                (3,Guid.NewGuid(),"TC001"),(15,new BigInteger(18),"TC003"),(10,a.AccountVersion+1,"TC003"),(14,Guid.NewGuid(),"TC003"),
                (24,RetentionRecordCodec.EncodeState(prepared.Next with{PermanentHold=true}),"TC006"),
                (25,RetentionRecordCodec.EncodeResult(RetentionRecordCodec.DecodeResult(result) with{Retained=ReservationAmounts.Zero}),"TC006"),
                (26,RetentionRecordCodec.EncodeWork(new()),"TC006"),(27,3,"TC001"),
                (5,RetentionRecordCodec.EncodeCommand(command with{Unused=new(command.Order,Guid.NewGuid(),Guid.NewGuid(),ReservationAmounts.Zero,ReservationAmounts.Zero)}),"TC001")})
            {
                await using(var save=new NpgsqlCommand("SAVEPOINT rejected_template",db,tx))await save.ExecuteNonQueryAsync();
                var args=values.ToArray();args[index]=value;
                await using var call=new NpgsqlCommand("SELECT * FROM tc_finance.stage_retain_protection_v1("+string.Join(',',Enumerable.Range(0,args.Length).Select(i=>"@p"+i))+")",db,tx);
                for(var i=0;i<args.Length;i++)call.Parameters.AddWithValue("p"+i,args[i]);
                var error=await Assert.ThrowsAsync<PostgresException>(()=>call.ExecuteNonQueryAsync());Assert.Equal(state,error.SqlState);
                await using(var restore=new NpgsqlCommand("ROLLBACK TO SAVEPOINT rejected_template",db,tx))await restore.ExecuteNonQueryAsync();
            }
            await using(var count=f.Command(db,tx,"""
                RESET SESSION AUTHORIZATION;SET LOCAL ROLE tradecore_paper_ledger_owner;
                SELECT (SELECT count(*) FROM tc_finance."FinancialOperationReceipts" WHERE "UserId"=@u AND "AccountId"=@a AND "VenueAccountId"=@v),
                  (SELECT count(*) FROM tc_finance."RetainOperationEvidence" WHERE "UserId"=@u AND "AccountId"=@a AND "VenueAccountId"=@v),
                  (SELECT "Version"::text FROM tc_finance."EntryLifecycleHeads" WHERE "UserId"=@u AND "AccountId"=@a AND "VenueAccountId"=@v AND "ReservationId"=@rid)
                """))
            await using(var r=await count.ExecuteReaderAsync())
            {Assert.True(await r.ReadAsync());Assert.Equal(2,r.GetInt64(0));Assert.Equal(0,r.GetInt64(1));Assert.Equal("1",r.GetString(2));}
            await tx.RollbackAsync();
        }
        await AssertRestored(db,before);await Provisioning.VerifyAsync();
    }

    [Theory]
    [InlineData(false)]
    [InlineData(true)]
    public async Task CallerOwnedParticipantStagesTheWholeZeroDeltaSetReplaysExactCommandAndRollsBack(bool wide)
    {
        await using var db=new NpgsqlConnection(Administration.AdministrativeTestConnection(Administration.AdministrativeConfiguration()));
        await db.OpenAsync();var before=await Fingerprints(db);
        await using(var tx=await db.BeginTransactionAsync(System.Data.IsolationLevel.Serializable))
        {
            var f=await G02FinancialBootstrapFixture.Seed(db,tx,wide);
            await G02RetentionReadBoundaryPostgresTests.Prepare(db,tx,0);
            var command=f.RetainCommand();var original=f.EnvelopeFor(command);
            await using(var grant=new NpgsqlCommand($"""
                GRANT EXECUTE ON FUNCTION tc_finance.capture_retention_v1(uuid,uuid,uuid,uuid,uuid),
                  tc_finance.load_retention_v1(uuid,uuid,uuid,uuid,bytea,bytea),{G02RetentionStageSql.Signature} TO tradecore_financial_test_runtime;
                RESET ROLE;
                CREATE TEMP TABLE g02_caller_marker(id uuid) ON COMMIT DROP;
                GRANT SELECT ON TABLE g02_caller_marker TO tradecore_paper_ledger_owner;
                INSERT INTO g02_caller_marker VALUES ('{command.OperationId}');
                SET LOCAL SESSION AUTHORIZATION tradecore_financial_test_service;
                """,db,tx))await grant.ExecuteNonQueryAsync();
            async Task<RetentionSnapshotMaterializer.Materialized> Capture()
            {
                await using var read=f.Command(db,tx,"SELECT tc_finance.capture_retention_v1(@u,@a,@v,@rid,@operation)::text");
                read.Parameters.AddWithValue("operation",command.OperationId);
                using var document=JsonDocument.Parse((string)(await read.ExecuteScalarAsync())!);
                return RetentionSnapshotMaterializer.Decode(document.RootElement,f.Identity.Owner,new());
            }
            var initial=await Capture();
            var context=new TrustedRetainContext(f.Identity.Owner,f.Principal,f.Deployment,f.Writer,f.Generation,f.Grant,17,command.OperationId,initial.Authority);
            var envelope=TradeCore.Application.FinancialArithmetic.Envelopes.WriterEnvelopeCodec.Decode(original.Bytes.AsSpan(),
                new(f.Identity.Owner.UserId,f.Identity.Owner.AccountId,f.Identity.Owner.VenueAccountId),
                new(TradeCore.Application.FinancialArithmetic.Envelopes.WriterEnvelopeCodec.OperationWork));
            var wrongInvocation=Assert.IsType<RetainStageResult.Rejected>(await RetentionTransactionParticipant.StageRetainAsync(db,tx,
                context with{OriginalOperationId=Guid.NewGuid()},original.Bytes,command,envelope.Work.Cumulative));
            Assert.Equal("original-operation",wrongInvocation.Code);
            var staged=Assert.IsType<RetainStageResult.Staged>(await RetentionTransactionParticipant.StageRetainAsync(db,tx,context,original.Bytes,command,envelope.Work.Cumulative));
            Assert.Equal(1,staged.Outcome);Assert.Equal(command.OperationId,staged.OperationId);
            var replay=Assert.IsType<RetainStageResult.Replay>(await RetentionTransactionParticipant.StageRetainAsync(db,tx,context,original.Bytes,command,envelope.Work.Cumulative));
            Assert.Equal(staged.Result.ToArray(),replay.Result.ToArray());Assert.Equal(staged.OperationId,replay.OperationId);
            var current=await Capture();
            Assert.Equal(initial.Snapshot.Reservation,current.Snapshot.Reservation);
            Assert.Equal(initial.Authority.AccountVersion+1,current.Authority.AccountVersion);
            Assert.Equal(2,current.History.Count);
            await using(var checkpoint=new NpgsqlCommand("SAVEPOINT original_payload_conflict",db,tx))await checkpoint.ExecuteNonQueryAsync();
            var conflict=await Assert.ThrowsAsync<PostgresException>(()=>RetentionTransactionParticipant.StageRetainAsync(db,tx,context,original.Bytes,
                command with{ConsumeOperationId=Guid.NewGuid()},envelope.Work.Cumulative));Assert.Equal("TC002",conflict.SqlState);
            await using(var restore=new NpgsqlCommand("ROLLBACK TO SAVEPOINT original_payload_conflict",db,tx))await restore.ExecuteNonQueryAsync();
            await using(var inspect=f.Command(db,tx,"""
                RESET SESSION AUTHORIZATION; SET LOCAL ROLE tradecore_paper_ledger_owner;
                SET CONSTRAINTS ALL IMMEDIATE;
                SELECT (SELECT count(*) FROM tc_finance."FinancialOperationReceipts" WHERE "UserId"=@u AND "AccountId"=@a AND "VenueAccountId"=@v),
                  (SELECT count(*) FROM tc_finance."RetainOperationEvidence" WHERE "UserId"=@u AND "AccountId"=@a AND "VenueAccountId"=@v),
                  (SELECT count(*) FROM tc_finance."ReservationEventAmounts" WHERE "UserId"=@u AND "AccountId"=@a AND "VenueAccountId"=@v AND "EventVersion"=2
                    AND "GrantedDelta"=0 AND "RemainingDelta"=0 AND "ConsumedDelta"=0 AND "ReleasedDelta"=0),
                  (SELECT count(*) FROM pg_temp.g02_caller_marker);
                """))
            await using(var r=await inspect.ExecuteReaderAsync())
            {
                Assert.True(await r.ReadAsync());Assert.Equal(3,r.GetInt64(0));Assert.Equal(1,r.GetInt64(1));Assert.Equal(4,r.GetInt64(2));Assert.Equal(1,r.GetInt64(3));
            }
            await tx.RollbackAsync();
        }
        await AssertRestored(db,before);
        await using(var absent=new NpgsqlCommand("SELECT to_regclass('pg_temp.g02_caller_marker') IS NULL",db))Assert.True((bool)(await absent.ExecuteScalarAsync())!);
        await Provisioning.VerifyAsync();
    }

    [Theory]
    [InlineData(false)]
    [InlineData(true)]
    public async Task OriginalCanonicalFinancialBootstrapReachesTheCompleteLockedSnapshotAndRollsBack(bool wide)
    {
        await using var db = new NpgsqlConnection(Administration.AdministrativeTestConnection(Administration.AdministrativeConfiguration()));
        await db.OpenAsync(); var before = await Fingerprints(db);
        await using(var tx = await db.BeginTransactionAsync(System.Data.IsolationLevel.Serializable))
        {
            var f = await G02FinancialBootstrapFixture.Seed(db,tx,wide);
            await G02RetentionReadBoundaryPostgresTests.Prepare(db,tx,0);
            var command=f.RetainCommand();var original=f.EnvelopeFor(command);
            await using(var parse=new NpgsqlCommand("SELECT tc_finance.retention_envelope_v1(@bytes)::text",db,tx))
            {
                parse.Parameters.AddWithValue("bytes",original.Bytes.ToArray());
                using var envelope=JsonDocument.Parse((string)(await parse.ExecuteScalarAsync())!);
                Assert.Equal(command.ExpectedVersion.ToString(),envelope.RootElement.GetProperty("versions").GetProperty("4").GetString());
                Assert.Equal(Convert.ToHexString(ProtectedDependencyPersistenceCodec.Encode(f.Artifacts.Dependencies)).ToLowerInvariant(),envelope.RootElement.GetProperty("payload").GetString());
                Assert.Equal(30,envelope.RootElement.GetProperty("work").GetArrayLength());
            }
            await using(var grant = new NpgsqlCommand("""
                GRANT EXECUTE ON FUNCTION tc_finance.capture_retention_v1(uuid,uuid,uuid,uuid,uuid) TO tradecore_financial_test_runtime;
                RESET ROLE; SET LOCAL SESSION AUTHORIZATION tradecore_financial_test_service;
                """,db,tx)) await grant.ExecuteNonQueryAsync();
            await using(var read = f.Command(db,tx,"SELECT tc_finance.capture_retention_v1(@u,@a,@v,@rid,@operation)::text"))
            {
                read.Parameters.AddWithValue("operation",Guid.NewGuid());
                using var result=JsonDocument.Parse((string)(await read.ExecuteScalarAsync())!);
                var root=result.RootElement;
                var bootstrap=RetentionBootstrapCodec.Decode(Convert.FromBase64String(root.GetProperty("bootstrap").GetString()!));
                Assert.Equal(f.Bootstrap,RetentionBootstrapCodec.Encode(bootstrap));
                Assert.Equal(f.Artifacts.Admission,RetentionRecordCodec.DecodeAdmission(Convert.FromBase64String(root.GetProperty("admission").GetString()!)));
                var state=RetentionRecordCodec.DecodeState(Convert.FromBase64String(root.GetProperty("state").GetString()!));
                Assert.Equal(f.Artifacts.InitialState,state);
                Assert.Equal(0,root.GetProperty("history").GetArrayLength());
                Assert.Equal(2,root.GetProperty("bootstrapReceipts").GetArrayLength());
                Assert.Equal(4,root.GetProperty("units").GetArrayLength());
                Assert.Equal(4,root.GetProperty("balances").GetArrayLength());
                Assert.Equal(1,root.GetProperty("members").GetArrayLength());
                Assert.Equal(4,root.GetProperty("buckets").GetArrayLength());
                var history=RetentionHistoryCodec.DecodeWithOriginal([],state,f.Artifacts.Admission.Next.Remaining,
                    new(f.Artifacts.InitialCommand,f.Artifacts.InitialState,EntryLifecycleStatus.Staged));
                Assert.Same(state,history[0].Next);
                Assert.Equal(ProtectedDependencyOutcome.Retain,ProtectedDependencyEvaluator.ValidateCallerHistory(history,state,
                    f.Artifacts.Admission.Next,new(),f.Artifacts.Profile.Limits.IntegerBits).Outcome);
                var materialized=RetentionSnapshotMaterializer.Decode(root,f.Identity.Owner,new());
                Assert.Equal(f.Artifacts.Admission.Next,materialized.Snapshot.Reservation);
                Assert.Equal(f.Artifacts.InitialState,materialized.Snapshot.State);
                Assert.Equal(f.Principal,materialized.Principal);
                Assert.Equal(f.Generation,materialized.Generation);
                Assert.Equal(f.Grant,materialized.Grant);
                Assert.Single(materialized.History);
                void ChangeBootstrapEnvelope(JsonNode n,Func<WriterEnvelope,WriterEnvelope> change)
                {
                    var row=n["bootstrapReceipts"]![0]!;
                    var e=WriterEnvelopeCodec.Decode(Convert.FromBase64String(row["envelope"]!.GetValue<string>()),
                        new(f.Identity.Owner.UserId,f.Identity.Owner.AccountId,f.Identity.Owner.VenueAccountId),new(WriterEnvelopeCodec.OperationWork));
                    var encoded=WriterEnvelopeCodec.Encode(change(e),new(WriterEnvelopeCodec.OperationWork));
                    row["envelope"]=Convert.ToBase64String(encoded.Bytes.AsSpan());row["digest"]=encoded.Digest;
                }
                foreach(var mutation in new Action<JsonNode>[]
                {
                    n=>n["balances"]![0]!["remaining"]="0",
                    n=>n["balances"]![3]!["granted"]="0",
                    n=>n["units"]![0]!["scale"]=28,
                    n=>n["units"]![2]!["denominator"]="2",
                    n=>n["units"]![3]!["asset"]=Convert.ToBase64String("USD"u8),
                    n=>n["members"]![0]!["order"]=Guid.NewGuid(),
                    n=>n["buckets"]![0]!["amount"]="0",
                    n=>n["bootstrapReceipts"]![0]!["seal"]=Convert.ToBase64String(new byte[]{1}),
                    n=>n["bootstrapReceipts"]![1]!["effects"]=99,
                    n=>n["bootstrapReceipts"]![0]!["digest"]=new string('0',64),
                    n=>n["lifecycleVersion"]="2",
                    n=>n["profileHash"]=new string('0',64),
                    n=>n["dependencyHead"]=Guid.NewGuid(),
                    n=>n["dependencyRecords"]=0,
                    n=>n["parent"]=Guid.NewGuid(),
                    n=>n["configurationRevision"]=Guid.NewGuid(),
                    n=>n["parentVersion"]="2",
                    n=>n["parentHead"]=Guid.NewGuid(),
                    n=>n["parentOperation"]=Guid.NewGuid(),
                    n=>n["initialRisk"]="0",
                    n=>n["lifetimeGrantedRisk"]="0",
                    n=>n["reservationVersion"]="2",
                    n=>n["reservationHead"]=Guid.NewGuid(),
                    n=>n["reservationOperation"]=Guid.NewGuid(),
                    n=>n["stageVersion"]="2",
                    n=>n["stageHead"]=Guid.NewGuid(),
                    n=>n["stageOperation"]=Guid.NewGuid(),
                    n=>n["stageOrdinal"]=1,
                    n=>n["allocationRevision"]=Guid.NewGuid(),
                    n=>n["filledQuantity"]="1",
                    n=>n["pendingQuantity"]="9",
                    n=>n["plannedQuantity"]="11",
                    n=>n["receivedUtc"]=f.Artifacts.InitialCommand.Order.Receipt.ReceivedUtc.AddTicks(10),
                    n=>n["deadlineUtc"]=f.Artifacts.InitialCommand.Order.Receipt.DeadlineUtc.AddTicks(10),
                    n=>n["bootstrapReceipts"]![0]!["sealEffects"]=99,
                    n=>n["bootstrapReceipts"]![0]!["key"]=Convert.ToBase64String("different-key"u8),
                    n=>n["bootstrapReceipts"]![0]!["action"]=1,
                    n=>n["bootstrapEvents"]![0]!["previousHead"]=Guid.NewGuid(),
                    n=>n["bootstrapEvents"]![0]!["head"]=Guid.NewGuid(),
                    n=>n["bootstrapEvents"]![0]!["version"]="2",
                    n=>n["bootstrapEvents"]![0]!["evidence"]=Convert.ToBase64String(new byte[]{1}),
                    n=>n["bootstrapEffects"]![0]!["reservation"]=Guid.NewGuid(),
                    n=>n["bootstrapEffects"]![0]!["before"]=Guid.NewGuid(),
                    n=>n["bootstrapAmounts"]![0]!["granted"]="0",
                    n=>n["bootstrapAmounts"]![1]!["remaining"]="0",
                    n=>n["bootstrapAmounts"]![2]!["consumed"]="1",
                    n=>n["bootstrapAmounts"]![3]!["released"]="1",
                    n=>n["bootstrapAmounts"]![3]!["unit"]=Guid.NewGuid(),
                    n=>ChangeBootstrapEnvelope(n,e=>e with{Origin=e.Origin with{SourceId=Guid.NewGuid()}}),
                    n=>ChangeBootstrapEnvelope(n,e=>e with{Origin=e.Origin with{SignalId=Guid.NewGuid()}}),
                    n=>ChangeBootstrapEnvelope(n,e=>e with{Origin=e.Origin with{OrderGeneration=Guid.NewGuid()}}),
                    n=>ChangeBootstrapEnvelope(n,e=>e with{Origin=e.Origin with{SourceRevision="invented"}}),
                    n=>ChangeBootstrapEnvelope(n,e=>e with{ObservedUtc=e.ObservedUtc.AddTicks(10)}),
                    n=>ChangeBootstrapEnvelope(n,e=>e with{DeadlineUtc=e.DeadlineUtc!.Value.AddTicks(10)}),
                    n=>ChangeBootstrapEnvelope(n,e=>e with{ExpectedVersions=[new(WriterVersionKind.Account,1)]}),
                    n=>ChangeBootstrapEnvelope(n,e=>e with{Work=e.Work with{PrivatePlan=new(StagePasses:1),Cumulative=e.Work.Cumulative+new ProtectedDependencyWork(StagePasses:1)}})
                })
                {
                    var changed=JsonNode.Parse(root.GetRawText())!;mutation(changed);
                    using var document=JsonDocument.Parse(changed.ToJsonString());
                    Assert.Throws<ArgumentException>(()=>RetentionSnapshotMaterializer.Decode(document.RootElement,f.Identity.Owner,new()));
                }
            }
            await tx.RollbackAsync();
        }
        await AssertRestored(db,before);
        await Provisioning.VerifyAsync();
    }

    [Theory]
    [InlineData("configuration")]
    [InlineData("parent-version")]
    [InlineData("initial-risk")]
    [InlineData("lifetime-risk")]
    [InlineData("stage-version")]
    [InlineData("stage-ordinal")]
    [InlineData("allocation")]
    [InlineData("filled")]
    [InlineData("pending")]
    [InlineData("planned")]
    [InlineData("received")]
    [InlineData("deadline")]
    public async Task LockedOriginalProjectionContradictionsRejectBeforeFinancialStaging(string variant)
    {
        await using var db = new NpgsqlConnection(Administration.AdministrativeTestConnection(Administration.AdministrativeConfiguration()));
        await db.OpenAsync();var before=await Fingerprints(db);
        await using(var tx=await db.BeginTransactionAsync(System.Data.IsolationLevel.Serializable))
        {
            var f=await G02FinancialBootstrapFixture.Seed(db,tx);
            await G02RetentionReadBoundaryPostgresTests.Prepare(db,tx,0);
            var (table,assignment)=variant switch
            {
                "configuration"=>("ParentTradeIntents","\"ConfigurationRevision\"=@initial"),
                "parent-version"=>("ParentTradeIntents","\"Version\"=2"),
                "initial-risk"=>("ParentTradeIntents","\"InitialRisk\"=\"InitialRisk\"+1"),
                "lifetime-risk"=>("ParentTradeIntents","\"LifetimeGrantedRisk\"=0"),
                "stage-version"=>("EntryStages","\"Version\"=2"),
                "stage-ordinal"=>("EntryStages","\"Ordinal\"=1"),
                "allocation"=>("EntryStages","\"AllocationRevision\"=@admit"),
                "filled"=>("EntryStages","\"FilledQuantity\"=1"),
                "pending"=>("EntryStages","\"PendingQuantity\"=9"),
                "planned"=>("EntryStages","\"PlannedQuantity\"=11"),
                "received"=>("EntryStages","\"ReceivedUtc\"=\"ReceivedUtc\"+interval '1 microsecond'"),
                "deadline"=>("EntryStages","\"DeadlineUtc\"=\"DeadlineUtc\"+interval '1 microsecond'"),
                _=>throw new ArgumentOutOfRangeException(nameof(variant))
            };
            await using(var mutate=f.Command(db,tx,$"""
                SET LOCAL ROLE tradecore_paper_ledger_owner;
                UPDATE tc_finance."{table}" SET {assignment} WHERE "UserId"=@u AND "AccountId"=@a AND "VenueAccountId"=@v AND "ParentId"=@parent;
                """))Assert.Equal(1,await mutate.ExecuteNonQueryAsync());
            var command=f.RetainCommand();var original=f.EnvelopeFor(command);
            await Assert.ThrowsAsync<ArgumentException>(()=>CaptureContext(db,tx,f,command,original));
            await using(var inspect=f.Command(db,tx,"""
                RESET SESSION AUTHORIZATION; SET LOCAL ROLE tradecore_paper_ledger_owner;
                SELECT (SELECT count(*) FROM tc_finance."FinancialOperationReceipts" WHERE "UserId"=@u AND "AccountId"=@a AND "VenueAccountId"=@v)=2
                  AND NOT EXISTS (SELECT 1 FROM tc_finance."RetainOperationEvidence" WHERE "UserId"=@u AND "AccountId"=@a AND "VenueAccountId"=@v);
                """))Assert.True((bool)(await inspect.ExecuteScalarAsync())!);
            await tx.RollbackAsync();
        }
        await AssertRestored(db,before);await Provisioning.VerifyAsync();
    }

    [Theory]
    [InlineData(false,false)]
    [InlineData(true,false)]
    [InlineData(false,true)]
    public Task SealedOriginalObligationMaterializesAndRemainsUnchangedThroughRetentionOrUnknownHold(bool wide,bool unknown) => VerifyOriginalObligation(wide,unknown,false);

    [Fact]
    public Task SealedOriginalObligationPreservesBothOwnedPositionAndProtectionLinks() => VerifyOriginalObligation(false,false,true);

    private async Task VerifyOriginalObligation(bool wide,bool unknown,bool linked)
    {
        await using var db=new NpgsqlConnection(Administration.AdministrativeTestConnection(Administration.AdministrativeConfiguration()));
        await db.OpenAsync();var before=await Fingerprints(db);
        await using(var tx=await db.BeginTransactionAsync(System.Data.IsolationLevel.Serializable))
        {
            var f=await G02FinancialBootstrapFixture.Seed(db,tx,wide,unknown,protectedObligation:true,linkedProtection:linked);
            await G02RetentionReadBoundaryPostgresTests.Prepare(db,tx,0);
            var command=f.RetainCommand();var original=f.EnvelopeFor(command);
            var (context,work)=await CaptureContext(db,tx,f,command,original);
            await using(var read=f.Command(db,tx,"SELECT tc_finance.capture_retention_v1(@u,@a,@v,@rid,@operation)::text"))
            {
                read.Parameters.AddWithValue("operation",command.OperationId);
                using var captured=JsonDocument.Parse((string)(await read.ExecuteScalarAsync())!);
                var root=captured.RootElement;
                var materialized=RetentionSnapshotMaterializer.Decode(root,f.Identity.Owner,work);
                Assert.True(materialized.Work.Bytes>work.Bytes);
                foreach(var mutate in new Action<JsonNode>[]
                {
                    n=>n["obligations"]![0]!["status"]=18,
                    n=>n["obligations"]![0]!["version"]="2",
                    n=>n["obligations"]![0]!["head"]=Guid.NewGuid(),
                    n=>n["obligations"]![0]!["parent"]=Guid.NewGuid(),
                    n=>n["obligations"]![0]!["epoch"]=Guid.NewGuid(),
                    n=>n["obligations"]![0]!["reservation"]=Guid.NewGuid(),
                    n=>n["obligations"]![0]!["generation"]=Guid.NewGuid(),
                    n=>n["obligations"]![0]!["grant"]=Guid.NewGuid(),
                    n=>n["obligations"]![0]!["dependencyId"]=Convert.ToBase64String("foreign"u8),
                    n=>n["obligations"]![0]!["certificate"]=Convert.ToBase64String(new byte[]{1}),
                    n=>n["obligations"]![0]!["retained"]=Convert.ToBase64String(RetentionRecordCodec.EncodeObligationVector(ReservationAmounts.Zero)),
                    n=>n["members"]![0]!["obligation"]=Guid.NewGuid(),
                    n=>n["members"]![0]!["position"]=Guid.NewGuid(),
                    n=>n["members"]![0]!["protection"]=Guid.NewGuid(),
                    n=>n["members"]![0]!["canonical"]=Convert.ToBase64String(RetentionBootstrapCodec.Encode(f.Artifacts)),
                    n=>n["obligations"]=new JsonArray(),
                    n=>((JsonArray)n["obligations"]!).Add(n["obligations"]![0]!.DeepClone())
                })
                {
                    var changed=JsonNode.Parse(root.GetRawText())!;mutate(changed);
                    using var document=JsonDocument.Parse(changed.ToJsonString());
                    Assert.Throws<ArgumentException>(()=>RetentionSnapshotMaterializer.Decode(document.RootElement,f.Identity.Owner,work));
                }
            }
            var staged=Assert.IsType<RetainStageResult.Staged>(await RetentionTransactionParticipant.StageRetainAsync(db,tx,context,original.Bytes,command,work));
            Assert.Equal(unknown?2:1,staged.Outcome);
            await using(var inspect=f.Command(db,tx,"""
                RESET SESSION AUTHORIZATION; SET LOCAL ROLE tradecore_paper_ledger_owner; SET CONSTRAINTS ALL IMMEDIATE;
                SELECT "Certificate","RetainedVector","Status","Version" FROM tc_finance."ProtectedCloseObligations"
                WHERE "UserId"=@u AND "AccountId"=@a AND "VenueAccountId"=@v AND "ObligationId"=@obligation;
                """))
            await using(var reader=await inspect.ExecuteReaderAsync())
            {
                Assert.True(await reader.ReadAsync());var c=Assert.IsType<RetentionObligationCertificate>(f.OriginalObligation);
                Assert.Equal(RetentionRecordCodec.EncodeObligation(c),reader.GetFieldValue<byte[]>(0));
                Assert.Equal(RetentionRecordCodec.EncodeObligationVector(c.Retained),reader.GetFieldValue<byte[]>(1));
                Assert.Equal(17,reader.GetInt32(2));Assert.Equal(BigInteger.One,reader.GetFieldValue<BigInteger>(3));Assert.False(await reader.ReadAsync());
            }
            await tx.RollbackAsync();
        }
        await AssertRestored(db,before);await Provisioning.VerifyAsync();
    }

    [Theory]
    [InlineData("status")]
    [InlineData("version")]
    [InlineData("head")]
    [InlineData("certificate")]
    [InlineData("vector")]
    public async Task LockedObligationProjectionCannotReplaceItsSealedOriginalCertificate(string variant)
    {
        await using var db=new NpgsqlConnection(Administration.AdministrativeTestConnection(Administration.AdministrativeConfiguration()));
        await db.OpenAsync();var before=await Fingerprints(db);
        await using(var tx=await db.BeginTransactionAsync(System.Data.IsolationLevel.Serializable))
        {
            var f=await G02FinancialBootstrapFixture.Seed(db,tx,protectedObligation:true);
            await G02RetentionReadBoundaryPostgresTests.Prepare(db,tx,0);
            var assignment=variant switch
            {
                "status"=>"\"Status\"=18",
                "version"=>"\"Version\"=2",
                "head"=>"\"Head\"=@initial",
                "certificate"=>"\"Certificate\"=@bootstrap",
                "vector"=>"\"RetainedVector\"=@zero",
                _=>throw new ArgumentOutOfRangeException(nameof(variant))
            };
            await using(var mutate=f.Command(db,tx,$"""
                UPDATE tc_finance."ProtectedCloseObligations" SET {assignment} WHERE "UserId"=@u AND "AccountId"=@a AND "VenueAccountId"=@v AND "ObligationId"=@obligation;
                """))
            {
                mutate.Parameters.AddWithValue("zero",RetentionRecordCodec.EncodeObligationVector(ReservationAmounts.Zero));
                Assert.Equal(1,await mutate.ExecuteNonQueryAsync());
            }
            var command=f.RetainCommand();await Assert.ThrowsAsync<ArgumentException>(()=>CaptureContext(db,tx,f,command,f.EnvelopeFor(command)));
            await tx.RollbackAsync();
        }
        await AssertRestored(db,before);await Provisioning.VerifyAsync();
    }

    [Fact]
    public async Task ForeignAccountProtectionCannotBorrowAnOwnedPositionThroughTheHistoricalUserOnlyForeignKey()
    {
        await using var db=new NpgsqlConnection(Administration.AdministrativeTestConnection(Administration.AdministrativeConfiguration()));
        await db.OpenAsync();var before=await Fingerprints(db);
        await using(var tx=await db.BeginTransactionAsync(System.Data.IsolationLevel.Serializable))
        {
            var f=await G02FinancialBootstrapFixture.Seed(db,tx,protectedObligation:true,linkedProtection:true,foreignProtection:true);
            await G02RetentionReadBoundaryPostgresTests.Prepare(db,tx,0);
            var command=f.RetainCommand();var error=await Assert.ThrowsAsync<PostgresException>(()=>CaptureContext(db,tx,f,command,f.EnvelopeFor(command)));
            Assert.Equal("TC004",error.SqlState);await tx.RollbackAsync();
        }
        await AssertRestored(db,before);await Provisioning.VerifyAsync();
    }

    internal static async Task<string[]> Fingerprints(NpgsqlConnection db)
    {
        var tables=new List<(string Schema,string Name)>();
        await using(var inventory = new NpgsqlCommand("""
            SELECT n.nspname,c.relname FROM pg_catalog.pg_class c JOIN pg_catalog.pg_namespace n ON n.oid=c.relnamespace
            WHERE n.nspname IN ('public','tc_finance') AND c.relkind='r' ORDER BY n.nspname,c.relname
            """,db))
        await using(var reader=await inventory.ExecuteReaderAsync())while(await reader.ReadAsync())tables.Add((reader.GetString(0),reader.GetString(1)));
        var result=new List<string>();var quoting=new NpgsqlCommandBuilder();
        foreach(var table in tables)
        {
            var name=quoting.QuoteIdentifier(table.Schema)+"."+quoting.QuoteIdentifier(table.Name);
            await using var cmd=new NpgsqlCommand($"SELECT count(*)::text || ':' || coalesce(md5(string_agg(d,'' ORDER BY d)),'empty') FROM (SELECT md5(row_to_json(x)::text) AS d FROM {name} x) rows",db);
            result.Add(table.Schema+"."+table.Name+":"+(string)(await cmd.ExecuteScalarAsync())!);
        }
        return result.ToArray();
    }
}
