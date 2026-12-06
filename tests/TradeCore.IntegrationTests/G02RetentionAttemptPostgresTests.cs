extern alias Migrator;
using Npgsql;
using TradeCore.Application.FinancialArithmetic.Envelopes;
using TradeCore.Infrastructure.Persistence.G02;
using Administration=Migrator::TradeCore.DbMigrator.DevelopmentAdministration;
using Provisioning=Migrator::TradeCore.DbMigrator.FinancialServiceProvisioning;

namespace TradeCore.IntegrationTests;

public sealed class G02RetentionAttemptPostgresTests
{
    [Theory]
    [InlineData("valid-unknown")]
    [InlineData("deadline")]
    [InlineData("codec")]
    [InlineData("canonical")]
    [InlineData("started")]
    [InlineData("policy")]
    [InlineData("namespace")]
    [InlineData("sticky")]
    [InlineData("delete")]
    [InlineData("truncate")]
    [InlineData("ordinal")]
    [InlineData("token")]
    [InlineData("oversize")]
    [InlineData("immutable")]
    [InlineData("terminal")]
    [InlineData("gap")]
    [InlineData("clear-hold")]
    [InlineData("operator-closed")]
    [InlineData("saturation")]
    [InlineData("observation-id")]
    public async Task ProspectiveImmutableAttemptGuardsEnforceOriginalsClosedBoundsAndDeferredCompletion(string fault)
    {
        await using var db=new NpgsqlConnection(Administration.AdministrativeTestConnection(Administration.AdministrativeConfiguration()));
        await db.OpenAsync();var before=await G02FinancialBootstrapPostgresTests.Fingerprints(db);
        await using(var tx=await db.BeginTransactionAsync(System.Data.IsolationLevel.Serializable))
        {
            var f=await G02FinancialBootstrapFixture.Seed(db,tx);
            await G02RetentionReadBoundaryPostgresTests.Prepare(db,tx,0);
            await using(var install=new NpgsqlCommand(G02RetentionAttemptSql.Install+G02RetentionOutcomeSql.Install+G02RetentionAttemptGuardSql.Install+"""
                GRANT EXECUTE ON FUNCTION tc_finance.charge_retention_attempt_v1(uuid,uuid,uuid,uuid,bytea,bytea,timestamptz,timestamptz,bigint,uuid) TO tradecore_financial_test_runtime;
                GRANT EXECUTE ON FUNCTION tc_finance.observe_retention_attempt_v1(uuid,uuid,uuid,uuid,bytea,bytea,bytea) TO tradecore_financial_test_runtime;
                """,db,tx))await install.ExecuteNonQueryAsync();
            var command=f.RetainCommand();var envelope=f.EnvelopeFor(command);
            var (context,work)=await G02FinancialBootstrapPostgresTests.CaptureContext(db,tx,f,command,envelope);
            var start=RetentionAttemptStart.Create(context,Guid.NewGuid(),command.EvaluationUtc,envelope.Bytes,command,work,WriterEnvelopeCodec.OperationWork*3);
            Assert.True((await Charge(db,tx,start)).Created);
            await using(var flush=new NpgsqlCommand("RESET SESSION AUTHORIZATION; RESET ROLE; SET CONSTRAINTS ALL IMMEDIATE; SET CONSTRAINTS ALL DEFERRED",db,tx))await flush.ExecuteNonQueryAsync();
            var observation=RetentionOutcomeEvidence.Uncertain(start,Guid.NewGuid(),RetentionUncertainty.MissingReceipt).Encode();
            if(fault is "valid-unknown" or "sticky" or "clear-hold" or "saturation" or "observation-id")
            {
                await using(var service=new NpgsqlCommand("SET LOCAL SESSION AUTHORIZATION tradecore_financial_test_service",db,tx))await service.ExecuteNonQueryAsync();
                await using var observe=f.Command(db,tx,"SELECT operation_status FROM tc_finance.observe_retention_attempt_v1(@u,@a,@v,@op,@start,@command,@evidence)");
                observe.Parameters.AddWithValue("op",command.OperationId);observe.Parameters.AddWithValue("start",start.Encode());
                observe.Parameters.AddWithValue("command",start.Command.ToArray());observe.Parameters.AddWithValue("evidence",observation);
                Assert.Equal(4,await observe.ExecuteScalarAsync());
                if(fault=="saturation")
                {
                    for(var index=2;index<=11;index++)
                    {
                        observe.Parameters["evidence"].Value=RetentionOutcomeEvidence.Uncertain(start,Guid.NewGuid(),RetentionUncertainty.Restart).Encode();
                        Assert.Equal(4,await observe.ExecuteScalarAsync());
                    }
                }
                await using var flush=new NpgsqlCommand("SET CONSTRAINTS ALL IMMEDIATE; SET CONSTRAINTS ALL DEFERRED",db,tx);await flush.ExecuteNonQueryAsync();
                await using var admin=new NpgsqlCommand("RESET SESSION AUTHORIZATION; RESET ROLE",db,tx);await admin.ExecuteNonQueryAsync();
            }
            if(fault is "valid-unknown" or "saturation")
            {
                await using(var service=new NpgsqlCommand("SET LOCAL SESSION AUTHORIZATION tradecore_financial_test_service",db,tx))await service.ExecuteNonQueryAsync();
                Assert.False((await Charge(db,tx,start)).Created);
                await using(var admin=new NpgsqlCommand("RESET SESSION AUTHORIZATION; RESET ROLE",db,tx))await admin.ExecuteNonQueryAsync();
                await using var inspect=f.Command(db,tx,"""
                    SELECT c."Status"=4 AND c."ChargedAttempts"=1 AND h."Held"
                    FROM tc_finance."OperationControls" c JOIN tc_finance."AccountAuthorityHeads" h USING("UserId","AccountId","VenueAccountId")
                    WHERE c."UserId"=@u AND c."AccountId"=@a AND c."VenueAccountId"=@v AND c."OperationId"=@op
                    """);
                inspect.Parameters.AddWithValue("op",command.OperationId);Assert.True((bool)(await inspect.ExecuteScalarAsync())!);
                await using var bounded=f.Command(db,tx,"SELECT count(*),sum(octet_length(\"Evidence\")) FROM tc_finance.\"OperationAttemptFacts\" WHERE \"UserId\"=@u AND \"AccountId\"=@a AND \"VenueAccountId\"=@v AND \"OperationId\"=@op");
                bounded.Parameters.AddWithValue("op",command.OperationId);
                await using var rows=await bounded.ExecuteReaderAsync();Assert.True(await rows.ReadAsync());
                Assert.Equal(fault=="saturation"?10L:2L,rows.GetInt64(0));Assert.InRange(rows.GetInt64(1),1L,671830L);Assert.False(await rows.ReadAsync());
            }
            else
            {
                if(fault=="truncate")
                {
                    // The original FK refuses a non-CASCADE truncate before row
                    // changes or statement triggers. Verify the added guard's
                    // catalog binding separately; do not broaden to CASCADE.
                    await using var binding=new NpgsqlCommand("""
                        SELECT count(*)=1 FROM pg_catalog.pg_trigger
                        WHERE tgrelid='tc_finance."OperationControls"'::regclass AND tgname='retention_control_no_truncate_v1'
                          AND tgenabled='O' AND tgfoid='tc_finance.reject_history_change()'::regprocedure
                        """,db,tx);
                    Assert.True((bool)(await binding.ExecuteScalarAsync())!);
                }
                var assignment=fault switch
                {
                    "deadline"=>"\"DeadlineUtc\"=\"DeadlineUtc\"+interval '1 second'",
                    "codec"=>"\"CodecWork\"=\"CodecWork\"+1",
                    "canonical"=>"\"CanonicalBytes\"=\"CanonicalBytes\"||decode('00','hex')",
                    "started"=>"\"StartedUtc\"=\"StartedUtc\"+interval '1 second'",
                    "policy"=>"\"PolicyRevision\"=convert_to('changed','UTF8')",
                    "namespace"=>"\"Namespace\"=convert_to('changed','UTF8')",
                    "sticky"=>"\"Status\"=1",
                    "terminal"=>"\"Status\"=2",
                    _=>null
                };
                var sql=assignment is not null?$"UPDATE tc_finance.\"OperationControls\" SET {assignment} WHERE \"UserId\"=@u AND \"AccountId\"=@a AND \"VenueAccountId\"=@v AND \"OperationId\"=@op":fault switch
                {
                    "delete"=>"DELETE FROM tc_finance.\"OperationControls\" WHERE \"UserId\"=@u AND \"AccountId\"=@a AND \"VenueAccountId\"=@v AND \"OperationId\"=@op",
                    "truncate"=>"TRUNCATE tc_finance.\"OperationControls\"",
                    "immutable"=>"UPDATE tc_finance.\"OperationAttemptFacts\" SET \"ObservedUtc\"=clock_timestamp() WHERE \"UserId\"=@u AND \"AccountId\"=@a AND \"VenueAccountId\"=@v AND \"OperationId\"=@op",
                    "clear-hold"=>"UPDATE tc_finance.\"AccountAuthorityHeads\" SET \"Held\"=false WHERE \"UserId\"=@u AND \"AccountId\"=@a AND \"VenueAccountId\"=@v",
                    _=>"""
                        INSERT INTO tc_finance."OperationAttemptFacts"("UserId","AccountId","VenueAccountId","OperationId","AttemptNumber","FactOrdinal","AttemptToken","Kind","Evidence","ObservedUtc")
                        VALUES(@u,@a,@v,@op,1,@ordinal,@token,5,@evidence,clock_timestamp())
                        """
                };
                // Every fault targets only this transaction's newly seeded rows;
                // the statement-level truncate guard rejects before touching data.
                await using var mutate=f.Command(db,tx,sql+";SET CONSTRAINTS ALL IMMEDIATE");
                mutate.Parameters.AddWithValue("op",command.OperationId);
                mutate.Parameters.AddWithValue("ordinal",fault=="ordinal"?11:fault=="operator-closed"?10:fault is "gap" or "observation-id"?2:1);
                mutate.Parameters.AddWithValue("token",fault=="token"?Guid.NewGuid():start.AttemptId);
                mutate.Parameters.AddWithValue("evidence",fault=="oversize"?new byte[65537]:observation);
                var error=await Assert.ThrowsAsync<PostgresException>(()=>mutate.ExecuteNonQueryAsync());
                Assert.Equal(fault=="truncate"?"0A000":fault=="immutable"?"23514":"TC006",error.SqlState);
                await using var aborted=new NpgsqlCommand("SELECT 1",db,tx);
                Assert.Equal("25P02",(await Assert.ThrowsAsync<PostgresException>(()=>aborted.ExecuteScalarAsync())).SqlState);
            }
            await tx.RollbackAsync();
        }
        Assert.Equal(before,await G02FinancialBootstrapPostgresTests.Fingerprints(db));
        await using(var absent=new NpgsqlCommand("""
            SELECT NOT EXISTS(SELECT 1 FROM pg_catalog.pg_trigger WHERE tgname IN
              ('retention_control_identity_v1','retention_control_no_truncate_v1','retention_fact_shape_v1',
               'retention_control_completion_v1','retention_fact_completion_v1','retention_hold_completion_v1'))
              AND to_regprocedure('tc_finance.retention_control_identity_guard_v1()') IS NULL
              AND to_regprocedure('tc_finance.retention_fact_shape_guard_v1()') IS NULL
              AND to_regprocedure('tc_finance.retention_attempt_completion_guard_v1()') IS NULL
            """,db))Assert.True((bool)(await absent.ExecuteScalarAsync())!);
        await Provisioning.VerifyAsync();
    }

    [Theory]
    [InlineData(0)]
    [InlineData(1)]
    [InlineData(2)]
    public async Task TerminalCommittedDuplicateRechecksItsImmutableVerifiedResultAnchor(int change)
    {
        await using var db=new NpgsqlConnection(Administration.AdministrativeTestConnection(Administration.AdministrativeConfiguration()));
        await db.OpenAsync();var before=await G02FinancialBootstrapPostgresTests.Fingerprints(db);
        await using(var tx=await db.BeginTransactionAsync(System.Data.IsolationLevel.Serializable))
        {
            var f=await G02FinancialBootstrapFixture.Seed(db,tx);
            await G02RetentionReadBoundaryPostgresTests.Prepare(db,tx,0);
            await using(var install=new NpgsqlCommand(G02RetentionAttemptSql.Install+G02RetentionOutcomeSql.Install+"""
                GRANT EXECUTE ON FUNCTION tc_finance.charge_retention_attempt_v1(uuid,uuid,uuid,uuid,bytea,bytea,timestamptz,timestamptz,bigint,uuid) TO tradecore_financial_test_runtime;
                GRANT EXECUTE ON FUNCTION tc_finance.observe_retention_attempt_v1(uuid,uuid,uuid,uuid,bytea,bytea,bytea) TO tradecore_financial_test_runtime;
                """,db,tx))await install.ExecuteNonQueryAsync();
            var command=f.RetainCommand();var envelope=f.EnvelopeFor(command);
            var (context,work)=await G02FinancialBootstrapPostgresTests.CaptureContext(db,tx,f,command,envelope);
            var start=RetentionAttemptStart.Create(context,Guid.NewGuid(),command.EvaluationUtc,envelope.Bytes,command,work,WriterEnvelopeCodec.OperationWork*3);
            Assert.True((await Charge(db,tx,start)).Created);
            // Disable only within this rollback fixture, before staging queues
            // deferred events. Transaction rollback restores both trigger states.
            await using(var inject=new NpgsqlCommand("""
                RESET SESSION AUTHORIZATION; RESET ROLE;
                ALTER TABLE tc_finance."OperationSeals" DISABLE TRIGGER "immutable_T21";
                ALTER TABLE tc_finance."FinancialOperationReceipts" DISABLE TRIGGER "immutable_T19";
                SET LOCAL SESSION AUTHORIZATION tradecore_financial_test_service;
                """,db,tx))await inject.ExecuteNonQueryAsync();
            var staged=Assert.IsType<RetainStageResult.Staged>(await RetentionTransactionParticipant.StageRetainAsync(db,tx,context,envelope.Bytes,command,work));
            // Privileged rollback-only fault fixture: give the seal a distinct
            // transaction projection to reach the terminal branch. This does NOT
            // claim an actual committed receipt or a host committed capability.
            await using(var projection=f.Command(db,tx,"""
                RESET SESSION AUTHORIZATION; RESET ROLE;
                UPDATE tc_finance."OperationSeals" SET "CreatingTransaction"=pg_current_xact_id()::text::bigint-1
                  WHERE "UserId"=@u AND "AccountId"=@a AND "VenueAccountId"=@v AND "OperationId"=@op;
                SET LOCAL SESSION AUTHORIZATION tradecore_financial_test_service;
                """))
            {
                projection.Parameters.AddWithValue("op",command.OperationId);await projection.ExecuteNonQueryAsync();
            }
            var verified=RetentionOutcomeRecordCodec.Encode(start,new(Guid.NewGuid(),RetentionAttemptFactKind.VerifiedReceipt,
                RetentionAttemptObservation.OriginalCommittedReceipt,RetentionUncertainty.None,staged.Result));
            Assert.Equal(2,await Observe(verified));Assert.Equal(2,await Observe(verified));
            await using(var hold=f.Command(db,tx,"""
                RESET SESSION AUTHORIZATION; RESET ROLE;
                UPDATE tc_finance."AccountAuthorityHeads" SET "Held"=true,"Cause"=convert_to('unrelated-result-review','UTF8')
                  WHERE "UserId"=@u AND "AccountId"=@a AND "VenueAccountId"=@v;
                """))await hold.ExecuteNonQueryAsync();
            var account=await Account();
            if(change!=0)
            {
                var result=RetentionRecordCodec.DecodeResult(staged.Result.ToArray());
                var changed=change==1?result with{DependencyVersion=result.DependencyVersion+1}:result with{DependencyHead=Guid.NewGuid()};
                await using var mutate=f.Command(db,tx,"""
                    UPDATE tc_finance."FinancialOperationReceipts" SET "ResultBytes"=@result
                      WHERE "UserId"=@u AND "AccountId"=@a AND "VenueAccountId"=@v AND "OperationId"=@op;
                    """);
                mutate.Parameters.AddWithValue("result",RetentionRecordCodec.EncodeResult(changed));
                mutate.Parameters.AddWithValue("op",command.OperationId);await mutate.ExecuteNonQueryAsync();
            }
            await using(var service=new NpgsqlCommand("SET LOCAL SESSION AUTHORIZATION tradecore_financial_test_service",db,tx))await service.ExecuteNonQueryAsync();
            // Exact duplicate returns the original evidence but must never hide
            // the contradiction between its anchored result and today's receipt.
            Assert.Equal(change==0?2:4,await Observe(verified));
            await using(var admin=new NpgsqlCommand("RESET SESSION AUTHORIZATION; RESET ROLE",db,tx))await admin.ExecuteNonQueryAsync();
            Assert.Equal(account,await Account());
            await using(var facts=f.Command(db,tx,"""
                SELECT count(*) FILTER(WHERE "Kind"=3 AND "Evidence"=@verified),
                  count(*) FILTER(WHERE "FactOrdinal"=9 AND "Kind"=6 AND substring("Evidence" FROM 1 FOR 6)=decode('5441434e3100','hex'))
                FROM tc_finance."OperationAttemptFacts" WHERE "UserId"=@u AND "AccountId"=@a AND "VenueAccountId"=@v AND "OperationId"=@op
                """))
            {
                facts.Parameters.AddWithValue("op",command.OperationId);facts.Parameters.AddWithValue("verified",verified);
                await using var rows=await facts.ExecuteReaderAsync();Assert.True(await rows.ReadAsync());
                Assert.Equal(1L,rows.GetInt64(0));Assert.Equal(change==0?0L:1L,rows.GetInt64(1));Assert.False(await rows.ReadAsync());
            }
            await tx.RollbackAsync();

            async Task<string> Account(){await using var query=f.Command(db,tx,"SELECT to_jsonb(h)::text FROM tc_finance.\"AccountAuthorityHeads\" h WHERE \"UserId\"=@u AND \"AccountId\"=@a AND \"VenueAccountId\"=@v");return (string)(await query.ExecuteScalarAsync())!;}
            async Task<int> Observe(byte[] bytes)
            {
                await using var query=f.Command(db,tx,"SELECT operation_status,stored_evidence,safety_stop FROM tc_finance.observe_retention_attempt_v1(@u,@a,@v,@op,@start,@command,@observation)");
                query.Parameters.AddWithValue("op",command.OperationId);query.Parameters.AddWithValue("start",start.Encode());
                query.Parameters.AddWithValue("command",start.Command.ToArray());query.Parameters.AddWithValue("observation",bytes);
                await using var rows=await query.ExecuteReaderAsync();Assert.True(await rows.ReadAsync());var status=rows.GetInt32(0);
                Assert.Equal(bytes,rows.GetFieldValue<byte[]>(1));Assert.False(rows.GetBoolean(2));Assert.False(await rows.ReadAsync());return status;
            }
        }
        Assert.Equal(before,await G02FinancialBootstrapPostgresTests.Fingerprints(db));
        await using(var restored=new NpgsqlCommand("""
            SELECT count(*)=2 AND bool_and(t.tgenabled='O') FROM pg_catalog.pg_trigger t
              JOIN pg_catalog.pg_class c ON c.oid=t.tgrelid JOIN pg_catalog.pg_namespace n ON n.oid=c.relnamespace
            WHERE n.nspname='tc_finance' AND ((c.relname='OperationSeals' AND t.tgname='immutable_T21')
              OR (c.relname='FinancialOperationReceipts' AND t.tgname='immutable_T19'))
            """,db))Assert.True((bool)(await restored.ExecuteScalarAsync())!);
        await Provisioning.VerifyAsync();
    }

    [Theory]
    [InlineData(0)]
    [InlineData(1)]
    [InlineData(2)]
    [InlineData(3)]
    [InlineData(4)]
    [InlineData(5)]
    [InlineData(6)]
    public async Task ProspectiveOutcomeWriterPreservesOriginalsAndHoldsWithBoundedImmutableObservations(int mode)
    {
        await using var db=new NpgsqlConnection(Administration.AdministrativeTestConnection(Administration.AdministrativeConfiguration()));
        await db.OpenAsync();var before=await G02FinancialBootstrapPostgresTests.Fingerprints(db);
        await using(var tx=await db.BeginTransactionAsync(System.Data.IsolationLevel.Serializable))
        {
            var f=await G02FinancialBootstrapFixture.Seed(db,tx);
            await G02RetentionReadBoundaryPostgresTests.Prepare(db,tx,0);
            await using(var install=new NpgsqlCommand(G02RetentionAttemptSql.Install+G02RetentionOutcomeSql.Install+(mode is 5 or 6?G02RetentionAttemptGuardSql.Install:"")+"""
                GRANT EXECUTE ON FUNCTION tc_finance.charge_retention_attempt_v1(uuid,uuid,uuid,uuid,bytea,bytea,timestamptz,timestamptz,bigint,uuid) TO tradecore_financial_test_runtime;
                """,db,tx))await install.ExecuteNonQueryAsync();
            var command=f.RetainCommand();var envelope=f.EnvelopeFor(command);
            var (context,work)=await G02FinancialBootstrapPostgresTests.CaptureContext(db,tx,f,command,envelope);
            var start=RetentionAttemptStart.Create(context,Guid.NewGuid(),command.EvaluationUtc,envelope.Bytes,command,work,WriterEnvelopeCodec.OperationWork*3);
            Assert.True((await Charge(db,tx,start)).Created);
            if(mode==2)Assert.IsType<RetainStageResult.Staged>(await RetentionTransactionParticipant.StageRetainAsync(db,tx,context,envelope.Bytes,command,work));
            await using(var admin=new NpgsqlCommand("RESET SESSION AUTHORIZATION; SET LOCAL ROLE tradecore_paper_ledger_owner",db,tx))await admin.ExecuteNonQueryAsync();
            if(mode==0)
            {
                await using var hold=f.Command(db,tx,"UPDATE tc_finance.\"AccountAuthorityHeads\" SET \"Held\"=true,\"Cause\"=convert_to('unrelated-existing-hold','UTF8') WHERE \"UserId\"=@u AND \"AccountId\"=@a AND \"VenueAccountId\"=@v");
                Assert.Equal(1,await hold.ExecuteNonQueryAsync());
            }
            var accountBefore=await Account();var controlBefore=await Control();
            await using(var grant=new NpgsqlCommand("""
                GRANT EXECUTE ON FUNCTION tc_finance.observe_retention_attempt_v1(uuid,uuid,uuid,uuid,bytea,bytea,bytea) TO tradecore_financial_test_runtime;
                SET LOCAL SESSION AUTHORIZATION tradecore_financial_test_service;
                """,db,tx))await grant.ExecuteNonQueryAsync();
            var id=Guid.NewGuid();var kind=mode is 1 or 2 or 4 or 5 or 6?RetentionAttemptFactKind.WholeRollback:RetentionAttemptFactKind.Uncertain;
            // Privileged fixture data for the raw SQL boundary, not a live host
            // rollback capability. The latter is separately tested with real rollback.
            var record=mode is 1 or 2 or 4 or 5 or 6?new RetentionStoredObservation(id,kind,RetentionAttemptObservation.ProvenWholeRollback,RetentionUncertainty.None,[]):
                RetentionOutcomeEvidence.Uncertain(start,id,RetentionUncertainty.MissingReceipt).Record;
            var bytes=RetentionOutcomeRecordCodec.Encode(start,record);
            var first=await Observe(bytes);Assert.Equal(mode is 1 or 4 or 5 or 6?3:4,first.Status);Assert.Equal(1,first.Ordinal);Assert.False(first.Exhausted);
            Assert.Equal(bytes,first.Evidence);
            if(mode is 4 or 5 or 6)
            {
                if(mode is 5 or 6)
                {
                    await using var flush=new NpgsqlCommand("SET CONSTRAINTS ALL IMMEDIATE; SET CONSTRAINTS ALL DEFERRED",db,tx);
                    await flush.ExecuteNonQueryAsync();
                }
                // Privileged contradiction injection, not a financial retry path:
                // the old Aborted observation must be rechecked even on exact replay.
                Assert.IsType<RetainStageResult.Staged>(await RetentionTransactionParticipant.StageRetainAsync(db,tx,context,envelope.Bytes,command,work));
                await using(var admin=new NpgsqlCommand("RESET SESSION AUTHORIZATION; RESET ROLE",db,tx))await admin.ExecuteNonQueryAsync();
                if(mode==6)
                {
                    await using var held=f.Command(db,tx,"UPDATE tc_finance.\"AccountAuthorityHeads\" SET \"Held\"=true,\"Cause\"=convert_to('unrelated-existing-hold','UTF8') WHERE \"UserId\"=@u AND \"AccountId\"=@a AND \"VenueAccountId\"=@v");
                    Assert.Equal(1,await held.ExecuteNonQueryAsync());
                }
                accountBefore=await Account();
                await using(var service=new NpgsqlCommand("SET LOCAL SESSION AUTHORIZATION tradecore_financial_test_service",db,tx))await service.ExecuteNonQueryAsync();
            }
            var duplicateRequest=mode is 5 or 6?RetentionOutcomeEvidence.Uncertain(start,id,RetentionUncertainty.Restart).Encode():bytes;
            var duplicate=await Observe(duplicateRequest);Assert.Equal(mode is 4 or 5 or 6?4:first.Status,duplicate.Status);
            if(mode is 5 or 6)
            {
                Assert.True(duplicate.Exhausted);Assert.Equal(9,duplicate.Ordinal);
                Assert.Equal("TACN1\0"u8.ToArray(),duplicate.Evidence[..6]);Assert.Equal(86,duplicate.Evidence.Length);
                Assert.Equal(System.Security.Cryptography.SHA256.HashData(start.Encode()),duplicate.Evidence[6..38]);
                Assert.Equal(System.Security.Cryptography.SHA256.HashData(duplicateRequest),duplicate.Evidence[54..]);
                await using var usable=new NpgsqlCommand("SELECT 1",db,tx);
                Assert.Equal(1,await usable.ExecuteScalarAsync());
                await using var complete=new NpgsqlCommand("SET CONSTRAINTS ALL IMMEDIATE; SET CONSTRAINTS ALL DEFERRED",db,tx);
                await complete.ExecuteNonQueryAsync();
            }
            else {Assert.Equal(first.Ordinal,duplicate.Ordinal);Assert.Equal(first.Evidence,duplicate.Evidence);}
            if(mode is 4 or 5 or 6)
            {
                var stopped=await Observe(RetentionOutcomeEvidence.Uncertain(start,Guid.NewGuid(),RetentionUncertainty.Restart).Encode());
                Assert.True(stopped.Exhausted);Assert.Equal(9,stopped.Ordinal);Assert.Equal(4,stopped.Status);
                Assert.Equal("TACN1\0"u8.ToArray(),stopped.Evidence[..6]);Assert.Equal(86,stopped.Evidence.Length);
            }
            if(mode==3)
            {
                for(var i=2;i<=8;i++)
                {
                    var observed=await Observe(RetentionOutcomeEvidence.Uncertain(start,Guid.NewGuid(),RetentionUncertainty.Restart).Encode());
                    Assert.Equal(i,observed.Ordinal);Assert.Equal(4,observed.Status);Assert.False(observed.Exhausted);
                }
                var overflow=await Observe(RetentionOutcomeEvidence.Uncertain(start,Guid.NewGuid(),RetentionUncertainty.InfrastructureFailure).Encode());
                Assert.True(overflow.Exhausted);Assert.Equal(9,overflow.Ordinal);Assert.Equal(4,overflow.Status);Assert.Equal(86,overflow.Evidence.Length);
                var repeated=await Observe(bytes);Assert.False(repeated.Exhausted);Assert.Equal(1,repeated.Ordinal);Assert.Equal(4,repeated.Status);
                var further=await Observe(RetentionOutcomeEvidence.Uncertain(start,Guid.NewGuid(),RetentionUncertainty.Restart).Encode());
                Assert.True(further.Exhausted);Assert.Equal(overflow.Evidence,further.Evidence);
            }
            await using(var admin=new NpgsqlCommand("RESET SESSION AUTHORIZATION; RESET ROLE",db,tx))await admin.ExecuteNonQueryAsync();
            var accountAfter=await Account();var controlAfter=await Control();
            using(var oldDoc=System.Text.Json.JsonDocument.Parse(controlBefore))
            using(var newDoc=System.Text.Json.JsonDocument.Parse(controlAfter))
                foreach(var field in oldDoc.RootElement.EnumerateObject().Where(p=>p.Name!="Status"))
                    Assert.Equal(field.Value.GetRawText(),newDoc.RootElement.GetProperty(field.Name).GetRawText());
            using(var oldDoc=System.Text.Json.JsonDocument.Parse(accountBefore))
            using(var newDoc=System.Text.Json.JsonDocument.Parse(accountAfter))
            {
                foreach(var field in oldDoc.RootElement.EnumerateObject().Where(p=>p.Name is not ("Held" or "Cause")))
                    Assert.Equal(field.Value.GetRawText(),newDoc.RootElement.GetProperty(field.Name).GetRawText());
                if(mode==1)Assert.Equal(accountBefore,accountAfter);
                else Assert.True(newDoc.RootElement.GetProperty("Held").GetBoolean());
                if(mode is 0 or 6)Assert.Equal(oldDoc.RootElement.GetProperty("Cause").GetRawText(),newDoc.RootElement.GetProperty("Cause").GetRawText());
            }
            await using(var facts=f.Command(db,tx,"SELECT count(*) FROM tc_finance.\"OperationAttemptFacts\" WHERE \"UserId\"=@u AND \"AccountId\"=@a AND \"VenueAccountId\"=@v"))
                Assert.Equal(mode==3?10L:mode is 4 or 5 or 6?3L:2L,(long)(await facts.ExecuteScalarAsync())!);
            if(mode is 5 or 6)
            {
                await using var original=f.Command(db,tx,"""
                    SELECT count(*) FILTER(WHERE "FactOrdinal"=1 AND "Evidence"=@original),
                      count(*) FILTER(WHERE "FactOrdinal" BETWEEN 1 AND 8 AND "Evidence"=@conflict)
                    FROM tc_finance."OperationAttemptFacts" WHERE "UserId"=@u AND "AccountId"=@a AND "VenueAccountId"=@v AND "OperationId"=@op
                    """);
                original.Parameters.AddWithValue("original",bytes);original.Parameters.AddWithValue("conflict",duplicateRequest);original.Parameters.AddWithValue("op",command.OperationId);
                await using var rows=await original.ExecuteReaderAsync();Assert.True(await rows.ReadAsync());
                Assert.Equal(1L,rows.GetInt64(0));Assert.Equal(0L,rows.GetInt64(1));Assert.False(await rows.ReadAsync());
            }
            await tx.RollbackAsync();

            async Task<string> Account(){await using var q=f.Command(db,tx,"SELECT to_jsonb(h)::text FROM tc_finance.\"AccountAuthorityHeads\" h WHERE \"UserId\"=@u AND \"AccountId\"=@a AND \"VenueAccountId\"=@v");return (string)(await q.ExecuteScalarAsync())!;}
            async Task<string> Control(){await using var q=f.Command(db,tx,"SELECT to_jsonb(c)::text FROM tc_finance.\"OperationControls\" c WHERE \"UserId\"=@u AND \"AccountId\"=@a AND \"VenueAccountId\"=@v");return (string)(await q.ExecuteScalarAsync())!;}
            async Task<(int Status,int Ordinal,byte[] Evidence,bool Exhausted)> Observe(byte[] observation)
            {
                await using var q=f.Command(db,tx,"SELECT * FROM tc_finance.observe_retention_attempt_v1(@u,@a,@v,@op,@start,@command,@observation)");
                q.Parameters.AddWithValue("op",command.OperationId);q.Parameters.AddWithValue("start",start.Encode());q.Parameters.AddWithValue("command",start.Command.ToArray());q.Parameters.AddWithValue("observation",observation);
                await using var reader=await q.ExecuteReaderAsync();Assert.True(await reader.ReadAsync());
                var result=(reader.GetInt32(0),reader.GetInt32(1),reader.GetFieldValue<byte[]>(2),reader.GetBoolean(3));
                Assert.Equal(context.Principal,reader.GetGuid(4));Assert.Equal(context.Deployment,reader.GetGuid(5));Assert.Equal(context.Writer,reader.GetGuid(6));
                RetentionAttemptRepository.OneUsePermit.ValidateProjection(start,reader.GetFieldValue<DateTimeOffset>(7),reader.GetFieldValue<DateTimeOffset>(8),reader.GetInt64(9),reader.GetGuid(10));
                Assert.False(await reader.ReadAsync());return result;
            }
        }
        Assert.Equal(89,before.Length);Assert.Equal(before,await G02FinancialBootstrapPostgresTests.Fingerprints(db));
        await Provisioning.VerifyAsync();
    }

    [Fact]
    public async Task WholeOriginalCallerRollbackProducesProofOnlyAfterTheMarkerAndCompleteFinancialSetAreRolledBack()
        =>await ProbeWholeRollback(false);

    [Fact]
    public async Task RollingBackReplayFinishesTheCallerButNeverProducesOriginalAbortedProof()
        =>await ProbeWholeRollback(true);

    private static async Task ProbeWholeRollback(bool replay)
    {
        await using var db=new NpgsqlConnection(Administration.AdministrativeTestConnection(Administration.AdministrativeConfiguration()));
        await db.OpenAsync();var before=await G02FinancialBootstrapPostgresTests.Fingerprints(db);
        await using(var tx=await db.BeginTransactionAsync(System.Data.IsolationLevel.Serializable))
        {
            var f=await G02FinancialBootstrapFixture.Seed(db,tx);
            await G02RetentionReadBoundaryPostgresTests.Prepare(db,tx,0);
            await using(var marker=new NpgsqlCommand("""
                RESET ROLE; CREATE TEMP TABLE g02_attempt_rollback_marker(id integer) ON COMMIT DROP;
                INSERT INTO g02_attempt_rollback_marker VALUES(1); SET LOCAL ROLE tradecore_paper_ledger_owner;
                """,db,tx))await marker.ExecuteNonQueryAsync();
            var command=f.RetainCommand();var envelope=f.EnvelopeFor(command);
            var (context,work)=await G02FinancialBootstrapPostgresTests.CaptureContext(db,tx,f,command,envelope);
            var start=RetentionAttemptStart.Create(context,Guid.NewGuid(),command.EvaluationUtc,envelope.Bytes,command,work,WriterEnvelopeCodec.OperationWork*3);
            // Privileged synthetic construction ONLY: this tests the actual rollback
            // acknowledgement path, not fresh committed charge/permit minting.
            var constructor=Assert.Single(typeof(RetentionAttemptRepository.OneUsePermit).GetConstructors(
                System.Reflection.BindingFlags.Instance|System.Reflection.BindingFlags.NonPublic));
            var permit=(RetentionAttemptRepository.OneUsePermit)constructor.Invoke([start]);
            if(replay)
            {
                Assert.IsType<RetainStageResult.Staged>(await RetentionTransactionParticipant.StageRetainAsync(db,tx,context,envelope.Bytes,command,work));
                Assert.IsType<RetainStageResult.Replay>(await permit.StageAsync(db,tx));
            }
            else Assert.IsType<RetainStageResult.Staged>(await permit.StageAsync(db,tx));
            await Assert.ThrowsAsync<InvalidOperationException>(()=>permit.StageAsync(db,tx));
            if(replay)
            {
                await Assert.ThrowsAsync<InvalidOperationException>(()=>RetentionOutcomeEvidence.AcknowledgeRollbackAsync(permit,Guid.NewGuid()));
                await Assert.ThrowsAsync<InvalidOperationException>(()=>RetentionOutcomeEvidence.AcknowledgeRollbackAsync(permit,Guid.NewGuid()));
            }
            else
            {
                var proof=await RetentionOutcomeEvidence.AcknowledgeRollbackAsync(permit,Guid.NewGuid());
                Assert.Equal(RetentionAttemptFactKind.WholeRollback,proof.Record.Kind);
                Assert.Equal(RetentionAttemptObservation.ProvenWholeRollback,proof.Record.Observation);
                Assert.Equal(start.Encode(),proof.Original.Encode());
                Assert.Equal(proof.Encode(),RetentionOutcomeRecordCodec.Encode(start,RetentionOutcomeRecordCodec.Decode(start,proof.Encode())));
            }
        }
        Assert.Equal(89,before.Length);Assert.Equal(before,await G02FinancialBootstrapPostgresTests.Fingerprints(db));
        await using(var absent=new NpgsqlCommand("SELECT to_regclass('pg_temp.g02_attempt_rollback_marker') IS NULL",db))Assert.True((bool)(await absent.ExecuteScalarAsync())!);
        await Provisioning.VerifyAsync();
    }

    [Theory]
    [InlineData(false)]
    [InlineData(true)]
    public async Task MissingOriginalReceiptNeverStagesOrClearsAnExistingHold(bool held)
    {
        await ProbeResolution(false,held);
    }

    [Fact]
    public async Task HeldAccountCanInspectItsOwnProvisionalReceiptWithoutTreatingItAsCommittedOrChangingAnyState()
    {
        await ProbeResolution(true,true);
    }

    private static async Task ProbeResolution(bool stage,bool held)
    {
        await using var db=new NpgsqlConnection(Administration.AdministrativeTestConnection(Administration.AdministrativeConfiguration()));
        await db.OpenAsync();var before=await G02FinancialBootstrapPostgresTests.Fingerprints(db);
        await using(var tx=await db.BeginTransactionAsync(System.Data.IsolationLevel.Serializable))
        {
            var f=await G02FinancialBootstrapFixture.Seed(db,tx);
            await G02RetentionReadBoundaryPostgresTests.Prepare(db,tx,0);
            await using(var install=new NpgsqlCommand(G02RetentionAttemptSql.Install,db,tx))await install.ExecuteNonQueryAsync();
            await using(var grant=new NpgsqlCommand("GRANT EXECUTE ON FUNCTION tc_finance.resolve_retention_attempt_v1(uuid,uuid,uuid,uuid,bytea,bytea) TO tradecore_financial_test_runtime",db,tx))
                await grant.ExecuteNonQueryAsync();
            var command=f.RetainCommand();var envelope=f.EnvelopeFor(command);
            var (context,work)=await G02FinancialBootstrapPostgresTests.CaptureContext(db,tx,f,command,envelope);
            var original=RetentionAttemptStart.Create(context,Guid.NewGuid(),command.EvaluationUtc.AddTicks(20),envelope.Bytes,command,work,WriterEnvelopeCodec.OperationWork*3);
            RetainStageResult.Staged? staged=null;
            if(stage)staged=Assert.IsType<RetainStageResult.Staged>(await RetentionTransactionParticipant.StageRetainAsync(db,tx,context,envelope.Bytes,command,work));
            await using(var hold=f.Command(db,tx,"""
                RESET SESSION AUTHORIZATION; SET LOCAL ROLE tradecore_paper_ledger_owner;
                UPDATE tc_finance."AccountAuthorityHeads" SET "Held"=@held,"Cause"=convert_to('unrelated-existing-hold','UTF8')
                  WHERE "UserId"=@u AND "AccountId"=@a AND "VenueAccountId"=@v;
                """))
            {hold.Parameters.AddWithValue("held",held);Assert.Equal(1,await hold.ExecuteNonQueryAsync());}
            // Fingerprints include all 89 tables, including the unrelated hold.
            await using(var admin=new NpgsqlCommand("RESET ROLE",db,tx))await admin.ExecuteNonQueryAsync();
            var observedBefore=await G02FinancialBootstrapPostgresTests.Fingerprints(db);
            await using(var service=new NpgsqlCommand("SET LOCAL SESSION AUTHORIZATION tradecore_financial_test_service",db,tx))await service.ExecuteNonQueryAsync();
            var identity=new TrustedRetentionResolutionIdentity(context.Owner,context.Principal,context.Deployment,context.Writer);
            // Reconciliation has a separate operational query budget. It cannot
            // continue finance, mint a permit or reset the immutable financial charge.
            var resolutionBudget=new WriterCodecBudget(WriterEnvelopeCodec.OperationWork);
            var originalFinancialCharge=original.CodecWork;
            var result=await RetentionAttemptReceiptReader.ReadAsync(db,tx,identity,original,resolutionBudget);
            Assert.Equal(WriterEnvelopeCodec.OperationWork,resolutionBudget.Consumed);
            Assert.Equal(WriterEnvelopeCodec.OperationWork*3,originalFinancialCharge);
            Assert.Equal(originalFinancialCharge,original.CodecWork);
            if(stage)
            {
                var provisional=Assert.IsType<RetentionReceiptObservation.Provisional>(result);
                Assert.Equal(staged!.Result.ToArray(),provisional.Original.Result.ToArray());
                Assert.Equal(staged.OperationId,provisional.Original.OperationId);
            }
            else Assert.IsType<RetentionReceiptObservation.Missing>(result);
            var proof=await RetentionOutcomeEvidence.InspectReceiptAsync(db,tx,identity,original,Guid.NewGuid(),new(WriterEnvelopeCodec.OperationWork));
            Assert.Equal(RetentionAttemptFactKind.Uncertain,proof.Record.Kind);
            Assert.Equal(stage?RetentionUncertainty.ProvisionalReceipt:RetentionUncertainty.MissingReceipt,proof.Record.Reason);
            Assert.Equal(RetentionAttemptObservation.Uncertain,proof.Record.Observation);
            Assert.Equal(original.Encode(),proof.Original.Encode());
            await Assert.ThrowsAsync<InvalidOperationException>(()=>RetentionAttemptReceiptReader.ReadAsync(db,tx,
                identity with{Principal=Guid.NewGuid()},original,new(WriterEnvelopeCodec.OperationWork)));
            await using(var admin=new NpgsqlCommand("RESET SESSION AUTHORIZATION; RESET ROLE",db,tx))await admin.ExecuteNonQueryAsync();
            Assert.Equal(observedBefore,await G02FinancialBootstrapPostgresTests.Fingerprints(db));
            await tx.RollbackAsync();
        }
        Assert.Equal(89,before.Length);Assert.Equal(before,await G02FinancialBootstrapPostgresTests.Fingerprints(db));
        await Provisioning.VerifyAsync();
    }

    [Fact]
    public async Task ProspectiveChargeKeepsOneExactOriginalAcrossDuplicateRequestsAndRollsBackItsEntireSchemaAndData()
    {
        await using var db=new NpgsqlConnection(Administration.AdministrativeTestConnection(Administration.AdministrativeConfiguration()));
        await db.OpenAsync();var before=await G02FinancialBootstrapPostgresTests.Fingerprints(db);
        var constraintBefore=await DeadlineConstraint(db);
        await using(var tx=await db.BeginTransactionAsync(System.Data.IsolationLevel.Serializable))
        {
            var f=await G02FinancialBootstrapFixture.Seed(db,tx);
            await G02RetentionReadBoundaryPostgresTests.Prepare(db,tx,0);
            await using(var install=new NpgsqlCommand(G02RetentionAttemptSql.Install,db,tx))await install.ExecuteNonQueryAsync();
            await using(var grant=new NpgsqlCommand("""
                GRANT EXECUTE ON FUNCTION tc_finance.charge_retention_attempt_v1(uuid,uuid,uuid,uuid,bytea,bytea,timestamptz,timestamptz,bigint,uuid)
                  TO tradecore_financial_test_runtime;
                """,db,tx))await grant.ExecuteNonQueryAsync();
            var command=f.RetainCommand();var envelope=f.EnvelopeFor(command);
            var (context,work)=await G02FinancialBootstrapPostgresTests.CaptureContext(db,tx,f,command,envelope);
            var started=command.Order.Receipt.DeadlineUtc.AddDays(1).AddTicks(7);
            var start=RetentionAttemptStart.Create(context,Guid.NewGuid(),started,envelope.Bytes,command,work,WriterEnvelopeCodec.OperationWork*3);
            Assert.True(start.StartedUtc>start.OriginalDeadlineUtc);
            var first=await Charge(db,tx,start);Assert.True(first.Created);Assert.Equal(1,first.Status);Assert.Equal(start.Encode(),first.Start);
            var duplicate=RetentionAttemptStart.Create(context,Guid.NewGuid(),started.AddMinutes(1),envelope.Bytes,command,work,start.CodecWork);
            var second=await Charge(db,tx,duplicate);Assert.False(second.Created);Assert.Equal(1,second.Status);Assert.Equal(first.Start,second.Start);
            await using(var inspect=f.Command(db,tx,"""
                RESET SESSION AUTHORIZATION; SET LOCAL ROLE tradecore_paper_ledger_owner;
                SELECT c."ChargedAttempts",c."DeadlineUtc",c."StartedUtc",c."CodecWork",
                  (SELECT count(*) FROM tc_finance."OperationAttemptFacts" t WHERE t."UserId"=@u AND t."AccountId"=@a AND t."VenueAccountId"=@v
                    AND t."OperationId"=c."OperationId" AND t."AttemptNumber"=1 AND t."FactOrdinal"=0 AND t."Kind"=1)
                FROM tc_finance."OperationControls" c WHERE c."UserId"=@u AND c."AccountId"=@a AND c."VenueAccountId"=@v;
                """))
            await using(var reader=await inspect.ExecuteReaderAsync())
            {
                Assert.True(await reader.ReadAsync());Assert.Equal(1,reader.GetInt32(0));
                Assert.Equal(start.OriginalDeadlineUtc,reader.GetFieldValue<DateTimeOffset>(1));Assert.Equal(start.StartedUtc.AddTicks(-7),reader.GetFieldValue<DateTimeOffset>(2));
                Assert.Equal(start.CodecWork,reader.GetInt64(3));Assert.Equal(1,reader.GetInt64(4));Assert.False(await reader.ReadAsync());
            }
            await tx.RollbackAsync();
        }
        Assert.Equal(89,before.Length);Assert.Equal(before,await G02FinancialBootstrapPostgresTests.Fingerprints(db));
        Assert.Equal(constraintBefore,await DeadlineConstraint(db));
        await using(var absent=new NpgsqlCommand("""
            SELECT NOT EXISTS(SELECT 1 FROM pg_proc p JOIN pg_namespace n ON n.oid=p.pronamespace WHERE n.nspname='tc_finance'
              AND p.proname IN ('charge_retention_attempt_v1','retention_attempt_authority_v1','resolve_retention_attempt_v1'))
            """,db))Assert.True((bool)(await absent.ExecuteScalarAsync())!);
        await Provisioning.VerifyAsync();
    }

    private static async Task<string> DeadlineConstraint(NpgsqlConnection db)
    {
        await using var command=new NpgsqlCommand("SELECT pg_get_constraintdef(oid) FROM pg_constraint WHERE conrelid='tc_finance.\"OperationControls\"'::regclass AND conname='CK_T31_2'",db);
        return (string)(await command.ExecuteScalarAsync())!;
    }

    private static async Task<(bool Created,int Status,byte[] Start)> Charge(NpgsqlConnection db,NpgsqlTransaction tx,RetentionAttemptStart start)
    {
        await using var command=new NpgsqlCommand("""
            SELECT * FROM tc_finance.charge_retention_attempt_v1(@u,@a,@v,@op,@start,@envelope,@deadline,@started,@codec,@attempt)
            """,db,tx);
        foreach(var (name,value) in new (string,object)[]{("u",start.Context.Owner.UserId),("a",start.Context.Owner.AccountId),("v",start.Context.Owner.VenueAccountId),
            ("op",start.Context.OriginalOperationId),("start",start.Encode()),("envelope",start.Envelope.ToArray()),("deadline",start.OriginalDeadlineUtc),
            ("started",start.StartedUtc),("codec",start.CodecWork),("attempt",start.AttemptId)})command.Parameters.AddWithValue(name,value);
        await using var reader=await command.ExecuteReaderAsync();Assert.True(await reader.ReadAsync());
        var result=(reader.GetBoolean(0),reader.GetInt32(1),reader.GetFieldValue<byte[]>(2));
        var original=RetentionAttemptStart.Decode(result.Item3);
        RetentionAttemptRepository.OneUsePermit.ValidateProjection(original,reader.GetFieldValue<DateTimeOffset>(3),reader.GetFieldValue<DateTimeOffset>(4),reader.GetInt64(5),reader.GetGuid(6));
        Assert.False(await reader.ReadAsync());return result;
    }
}
