extern alias Migrator;
using System.Text.Json;
using Npgsql;
using TradeCore.Application.FinancialArithmetic.Envelopes;
using TradeCore.Infrastructure.Persistence.G02;
using Administration=Migrator::TradeCore.DbMigrator.DevelopmentAdministration;
using Provisioning=Migrator::TradeCore.DbMigrator.FinancialServiceProvisioning;

namespace TradeCore.IntegrationTests;

// Privileged rollback-only session-authorization probes. These do not claim a
// separately authenticated operator connection, human approval or resolution.
public sealed class G02RetentionOperatorAuthorityPostgresTests
{
    [Theory]
    [InlineData("missing")]
    [InlineData("provisional")]
    [InlineData("wrong-current-principal")]
    [InlineData("runtime-caller")]
    public async Task OperatorOriginalReceiptInspectionHasNoStagingOrDecisionFallback(string scenario)
    {
        await using var db=new NpgsqlConnection(Administration.AdministrativeTestConnection(Administration.AdministrativeConfiguration()));
        await db.OpenAsync();
        await using(var absent=new NpgsqlCommand("SELECT current_database()='tradecore_paper_test' AND NOT EXISTS(SELECT 1 FROM pg_catalog.pg_roles WHERE rolname='tradecore_financial_test_operator') AND to_regprocedure('tc_finance.retention_operator_authority_v1(uuid,uuid,uuid)') IS NULL AND to_regprocedure('tc_finance.retention_operator_receipt_v1(uuid,uuid,uuid,uuid,bytea,bytea)') IS NULL",db))
            Assert.True((bool)(await absent.ExecuteScalarAsync())!);
        var before=await G02FinancialBootstrapPostgresTests.Fingerprints(db);
        var rolesBefore=await RoleAndBoundaryFingerprint(db);
        await using(var tx=await db.BeginTransactionAsync(System.Data.IsolationLevel.Serializable))
        {
            var f=await G02FinancialBootstrapFixture.Seed(db,tx);
            await G02RetentionReadBoundaryPostgresTests.Prepare(db,tx,0);
            await using(var install=new NpgsqlCommand(G02RetentionOperatorAuthoritySql.Install+G02RetentionOperatorAuthoritySql.ReceiptReader,db,tx))await install.ExecuteNonQueryAsync();
            var command=f.RetainCommand();var envelope=f.EnvelopeFor(command);
            var (context,work)=await G02FinancialBootstrapPostgresTests.CaptureContext(db,tx,f,command,envelope);
            var original=RetentionAttemptStart.Create(context,Guid.NewGuid(),command.EvaluationUtc.AddTicks(7),envelope.Bytes,command,work,WriterEnvelopeCodec.OperationWork*3);
            var originalBytes=original.Encode();
            RetainStageResult.Staged? staged=null;
            if(scenario=="provisional")staged=Assert.IsType<RetainStageResult.Staged>(await RetentionTransactionParticipant.StageRetainAsync(db,tx,context,envelope.Bytes,command,work));
            var principal=await CreateOperator(db,tx,f);
            await using(var grant=new NpgsqlCommand("GRANT EXECUTE ON FUNCTION tc_finance.retention_operator_receipt_v1(uuid,uuid,uuid,uuid,bytea,bytea) TO tradecore_financial_test_operator,tradecore_financial_test_service; SET CONSTRAINTS ALL IMMEDIATE; SET CONSTRAINTS ALL DEFERRED",db,tx))await grant.ExecuteNonQueryAsync();
            var observedBefore=await G02FinancialBootstrapPostgresTests.Fingerprints(db);
            var login=scenario=="runtime-caller"?"tradecore_financial_test_service":"tradecore_financial_test_operator";
            await using(var actor=new NpgsqlCommand("SET LOCAL SESSION AUTHORIZATION "+login,db,tx))await actor.ExecuteNonQueryAsync();
            var current=new TrustedRetentionResolutionIdentity(context.Owner,scenario=="wrong-current-principal"?context.Principal:principal,context.Deployment,context.Writer);
            var budget=new WriterCodecBudget(WriterEnvelopeCodec.OperationWork);
            if(scenario=="runtime-caller")
            {
                var rejected=await Assert.ThrowsAsync<PostgresException>(()=>RetentionAttemptReceiptReader.ReadForOperatorAsync(db,tx,current,original,budget));
                Assert.Equal("TC004",rejected.SqlState);
            }
            else
            {
                if(scenario=="wrong-current-principal")await Assert.ThrowsAsync<InvalidOperationException>(()=>RetentionAttemptReceiptReader.ReadForOperatorAsync(db,tx,current,original,budget));
                else
                {
                    var result=await RetentionAttemptReceiptReader.ReadForOperatorAsync(db,tx,current,original,budget);
                    if(scenario=="missing")Assert.IsType<RetentionReceiptObservation.Missing>(result);
                    else Assert.Equal(staged!.Result.ToArray(),Assert.IsType<RetentionReceiptObservation.Provisional>(result).Original.Result.ToArray());
                }
                await using(var reset=new NpgsqlCommand("RESET SESSION AUTHORIZATION; RESET ROLE",db,tx))await reset.ExecuteNonQueryAsync();
                Assert.Equal(observedBefore,await G02FinancialBootstrapPostgresTests.Fingerprints(db));
            }
            Assert.Equal(WriterEnvelopeCodec.OperationWork,budget.Consumed);
            Assert.Equal(originalBytes,original.Encode());Assert.Equal(WriterEnvelopeCodec.OperationWork*3,original.CodecWork);
            await tx.RollbackAsync();
        }
        Assert.Equal(before,await G02FinancialBootstrapPostgresTests.Fingerprints(db));
        Assert.Equal(rolesBefore,await RoleAndBoundaryFingerprint(db));
        await Provisioning.VerifyAsync();
    }

    [Theory]
    [InlineData("held-owner")]
    [InlineData("wrong-scope")]
    [InlineData("binding-disabled")]
    [InlineData("permission-expired-after-begin")]
    [InlineData("permission-revoked")]
    [InlineData("wrong-writer")]
    [InlineData("runtime-caller")]
    [InlineData("privileged-caller")]
    [InlineData("missing-admin-capability")]
    [InlineData("mixed-runtime-capability")]
    [InlineData("global-held")]
    [InlineData("user-held")]
    [InlineData("recovery-held")]
    public async Task ProspectiveOperatorInspectionRequiresSeparateCurrentOwnedAuthority(string scenario)
    {
        await using var db=new NpgsqlConnection(Administration.AdministrativeTestConnection(Administration.AdministrativeConfiguration()));
        await db.OpenAsync();
        await using(var identity=new NpgsqlCommand("SELECT current_database()='tradecore_paper_test' AND inet_server_port()=5432 AND inet_server_addr() IN ('127.0.0.1'::inet,'::1'::inet)",db))
            Assert.True((bool)(await identity.ExecuteScalarAsync())!);
        await using(var absence=new NpgsqlCommand("SELECT NOT EXISTS(SELECT 1 FROM pg_catalog.pg_roles WHERE rolname='tradecore_financial_test_operator') AND to_regprocedure('tc_finance.retention_operator_authority_v1(uuid,uuid,uuid)') IS NULL",db))
            Assert.True((bool)(await absence.ExecuteScalarAsync())!); // Never alter a preexisting operator identity.
        var before=await G02FinancialBootstrapPostgresTests.Fingerprints(db);
        var rolesBefore=await RoleAndBoundaryFingerprint(db);
        await using(var tx=await db.BeginTransactionAsync(System.Data.IsolationLevel.Serializable))
        {
            var f=await G02FinancialBootstrapFixture.Seed(db,tx);
            await G02RetentionReadBoundaryPostgresTests.Prepare(db,tx,0);
            await using(var install=new NpgsqlCommand(G02RetentionOperatorAuthoritySql.Install,db,tx))await install.ExecuteNonQueryAsync();
            await CreateOperator(db,tx,f);
            var fault=scenario switch
            {
                "binding-disabled"=>"UPDATE tc_finance.\"ServiceAccountBindings\" SET \"Enabled\"=false WHERE \"DatabaseLogin\"='tradecore_financial_test_operator' AND \"AccountId\"=@a",
                "permission-expired-after-begin"=>"UPDATE tc_finance.\"AuthorizationAuthorityHeads\" SET \"ExpiresUtc\"=clock_timestamp()+interval '10 milliseconds' WHERE \"AccountId\"=@a; SELECT pg_sleep(0.03)",
                "permission-revoked"=>"UPDATE tc_finance.\"AuthorizationAuthorityHeads\" SET \"Status\"=2 WHERE \"AccountId\"=@a",
                "wrong-writer"=>"UPDATE tc_finance.\"ServiceAccountBindings\" SET \"WriterId\"=gen_random_uuid() WHERE \"DatabaseLogin\"='tradecore_financial_test_operator' AND \"AccountId\"=@a",
                "missing-admin-capability"=>"REVOKE tradecore_financial_admin FROM tradecore_financial_test_operator",
                "mixed-runtime-capability"=>"GRANT tradecore_financial_test_runtime TO tradecore_financial_test_operator WITH ADMIN FALSE, INHERIT TRUE, SET FALSE",
                "global-held"=>"UPDATE tc_finance.\"GlobalAuthorityHeads\" SET \"Held\"=true WHERE \"AuthorityId\"=@deployment",
                "user-held"=>"UPDATE tc_finance.\"UserAuthorityHeads\" SET \"Held\"=true WHERE \"UserId\"=@u",
                "recovery-held"=>"UPDATE tc_finance.\"RecoveryAuthorityHead\" SET \"Held\"=true WHERE \"DeploymentId\"=@deployment",
                _=>null
            };
            if(fault is not null){await using var inject=f.Command(db,tx,fault);await inject.ExecuteNonQueryAsync();}
            await using(var flush=new NpgsqlCommand("SET CONSTRAINTS ALL IMMEDIATE; SET CONSTRAINTS ALL DEFERRED",db,tx))await flush.ExecuteNonQueryAsync();
            // Read-only authority inspection must not change fixtures, account
            // hold/Cause/heads or financial state. Role catalogs are checked after rollback.
            var beforeInspection=await G02FinancialBootstrapPostgresTests.Fingerprints(db);
            if(scenario!="privileged-caller")
            {
                var login=scenario=="runtime-caller"?"tradecore_financial_test_service":"tradecore_financial_test_operator";
                await using var actor=new NpgsqlCommand("SET LOCAL SESSION AUTHORIZATION "+login,db,tx);await actor.ExecuteNonQueryAsync();
            }
            await using(var call=f.Command(db,tx,"SELECT tc_finance.retention_operator_authority_v1(@u,@a,@v)::text"))
            {
                if(scenario=="wrong-scope")call.Parameters["v"].Value=Guid.NewGuid();
                if(scenario=="held-owner")
                {
                    using var authority=JsonDocument.Parse((string)(await call.ExecuteScalarAsync())!);
                    var fields=authority.RootElement;
                    Assert.Equal("tradecore_financial_test_operator",fields.GetProperty("actorDatabaseLogin").GetString());
                    Assert.Equal("g02.retention.operator-inspection.v1",fields.GetProperty("authorityPurpose").GetString());
                    Assert.Equal(f.Deployment,fields.GetProperty("deployment").GetGuid());
                    // Its principal comes from its own binding, never the runtime principal.
                    Assert.NotEqual(f.Principal,fields.GetProperty("principal").GetGuid());
                    await using var check=new NpgsqlCommand("RESET SESSION AUTHORIZATION; RESET ROLE",db,tx);await check.ExecuteNonQueryAsync();
                    await using var bound=f.Command(db,tx,"SELECT \"PrincipalId\" FROM tc_finance.\"ServiceAccountBindings\" WHERE \"DatabaseLogin\"='tradecore_financial_test_operator' AND \"UserId\"=@u AND \"AccountId\"=@a AND \"VenueAccountId\"=@v");
                    Assert.Equal(await bound.ExecuteScalarAsync(),fields.GetProperty("principal").GetGuid());
                    Assert.Equal(beforeInspection,await G02FinancialBootstrapPostgresTests.Fingerprints(db));
                }
                else
                {
                    var rejected=await Assert.ThrowsAsync<PostgresException>(async()=>await call.ExecuteScalarAsync());
                    Assert.Equal(scenario is "wrong-writer" or "global-held" or "user-held" or "recovery-held"?"TC005":"TC004",rejected.SqlState);
                }
            }
            await tx.RollbackAsync();
        }
        Assert.Equal(before,await G02FinancialBootstrapPostgresTests.Fingerprints(db));
        Assert.Equal(rolesBefore,await RoleAndBoundaryFingerprint(db));
        await Provisioning.VerifyAsync();
    }

    private static async Task<Guid> CreateOperator(NpgsqlConnection db,NpgsqlTransaction tx,G02FinancialBootstrapFixture f)
    {
        var principal=Guid.NewGuid();
        await using var setup=f.Command(db,tx,"""
            RESET SESSION AUTHORIZATION; RESET ROLE;
            CREATE ROLE tradecore_financial_test_operator LOGIN NOSUPERUSER NOCREATEDB NOCREATEROLE NOREPLICATION NOBYPASSRLS;
            GRANT tradecore_financial_admin TO tradecore_financial_test_operator WITH ADMIN FALSE, INHERIT TRUE, SET FALSE;
            GRANT USAGE ON SCHEMA tc_finance TO tradecore_financial_test_operator;
            GRANT EXECUTE ON FUNCTION tc_finance.retention_operator_authority_v1(uuid,uuid,uuid)
              TO tradecore_financial_test_operator,tradecore_financial_test_service;
            INSERT INTO tc_finance."ServiceAccountBindings"("DatabaseLogin","UserId","AccountId","VenueAccountId","PrincipalId","DeploymentId","WriterId","Enabled")
              SELECT 'tradecore_financial_test_operator',"UserId","AccountId","VenueAccountId",@operator,"DeploymentId","WriterId",true
              FROM tc_finance."ServiceAccountBindings" WHERE "DatabaseLogin"='tradecore_financial_test_service'
                AND "UserId"=@u AND "AccountId"=@a AND "VenueAccountId"=@v;
            INSERT INTO tc_finance."AuthorizationAuthorityHeads"("PrincipalKind","PrincipalId","ScopeKind","ScopeId","UserId","AccountId","VenueAccountId","Status","Version","Head","ExpiresUtc","PermissionRevision")
              SELECT 2,@operator,2,"ScopeId","UserId","AccountId","VenueAccountId","Status","Version","Head","ExpiresUtc","PermissionRevision"
              FROM tc_finance."AuthorizationAuthorityHeads" WHERE "PrincipalKind"=2 AND "PrincipalId"=@principal
                AND "ScopeKind"=2 AND "ScopeId"=@a AND "UserId"=@u AND "AccountId"=@a AND "VenueAccountId"=@v;
            UPDATE tc_finance."AccountAuthorityHeads" SET "Held"=true
              WHERE "UserId"=@u AND "AccountId"=@a AND "VenueAccountId"=@v;
            """);
        setup.Parameters.AddWithValue("operator",principal);await setup.ExecuteNonQueryAsync();return principal;
    }

    private static async Task<string> RoleAndBoundaryFingerprint(NpgsqlConnection db)
    {
        await using var catalog=new NpgsqlCommand("""
            SELECT md5(jsonb_build_object(
              'roles',(SELECT jsonb_agg(row_to_json(r) ORDER BY r.rolname) FROM
                (SELECT rolname,rolsuper,rolinherit,rolcreaterole,rolcreatedb,rolcanlogin,rolreplication,rolconnlimit,rolbypassrls FROM pg_catalog.pg_roles) r),
              'members',(SELECT jsonb_agg(row_to_json(m) ORDER BY m.roleid,m.member,m.grantor) FROM pg_catalog.pg_auth_members m),
              'schemas',(SELECT jsonb_agg(row_to_json(n) ORDER BY n.nspname) FROM
                (SELECT nspname,nspowner,nspacl FROM pg_catalog.pg_namespace WHERE nspname IN ('public','tc_finance')) n),
              'functions',(SELECT jsonb_agg(row_to_json(p) ORDER BY p.oid) FROM
                (SELECT p.oid,p.proname,p.proowner,p.proacl,p.proconfig,pg_catalog.pg_get_functiondef(p.oid) definition
                  FROM pg_catalog.pg_proc p JOIN pg_catalog.pg_namespace n ON n.oid=p.pronamespace WHERE n.nspname='tc_finance') p)
              )::text)
            """,db);
        return (string)(await catalog.ExecuteScalarAsync())!;
    }
}
