extern alias Migrator;
using System.Text.Json;
using Npgsql;
using Provisioning = Migrator::TradeCore.DbMigrator.FinancialServiceProvisioning;
using Administration = Migrator::TradeCore.DbMigrator.DevelopmentAdministration;

namespace TradeCore.IntegrationTests;

public sealed class G02FinancialServicePostgresTests
{
    private const string AuthorityInventorySql = """
        SELECT coalesce((SELECT p.oid::text||':'||md5(pg_catalog.pg_get_functiondef(p.oid))||':'||coalesce(p.proacl::text,'')
          FROM pg_catalog.pg_proc p WHERE p.oid=to_regprocedure('tc_finance.retention_authority_v1(uuid,uuid,uuid)')),'absent')
        """;
    [Fact]
    public async Task DedicatedLoginAuthenticatesWithNoImplicitFinancialPrivileges() => await Provisioning.VerifyAsync();

    [Theory]
    [InlineData("SELECT * FROM tc_finance.\"AccountAuthorityHeads\"")]
    [InlineData("SET ROLE tradecore_paper_ledger_owner")]
    [InlineData("SET ROLE tradecore_financial_admin")]
    [InlineData("SET ROLE tradecore_financial_recovery")]
    public async Task DedicatedLoginCannotBypassRestrictedEndpoints(string sql)
    {
        await using var db = new NpgsqlConnection(Provisioning.Connection(Provisioning.Configuration())); await db.OpenAsync();
        await using var tx=await db.BeginTransactionAsync(System.Data.IsolationLevel.Serializable);
        await using var cmd=new NpgsqlCommand(sql,db,tx);
        var error=await Assert.ThrowsAsync<PostgresException>(()=>cmd.ExecuteNonQueryAsync()); Assert.Equal("42501",error.SqlState);
        await tx.RollbackAsync();
    }

    // Privileged setup is explicitly synthetic and always rolled back. SET SESSION
    // AUTHORIZATION exercises PostgreSQL's actual definer/session-user privilege path;
    // it does not pretend the fixture connection authenticated with runtime credentials.
    // Independent cases above do authenticate as the dedicated runtime login.
    [Theory]
    [InlineData("valid",null)]
    [InlineData("revoked","TC004")]
    [InlineData("expired","TC004")]
    [InlineData("expired-after-begin","TC004")]
    [InlineData("disabled","TC004")]
    [InlineData("recovery-held","TC005")]
    [InlineData("global-held","TC005")]
    [InlineData("user-held","TC005")]
    [InlineData("account-held","TC005")]
    [InlineData("foreign-account","TC004")]
    [InlineData("writer-mismatch","TC005")]
    [InlineData("unsafe-schema-create","TC004")]
    public async Task ProspectiveAuthorityReadsRequireAllCurrentOwnedGates(string variant,string? expectedError)
    {
        await using var db=new NpgsqlConnection(Administration.AdministrativeTestConnection(Administration.AdministrativeConfiguration())); await db.OpenAsync();
        await using var inventory=new NpgsqlCommand(AuthorityInventorySql,db);
        var before=Assert.IsType<string>(await inventory.ExecuteScalarAsync());
        await using (var tx=await db.BeginTransactionAsync(System.Data.IsolationLevel.Serializable))
        {
            var f=await G02SchemaFixture.Seed(db,tx);
            await G02RetentionReadBoundaryPostgresTests.Prepare(db,tx,0);
            var deployment=Guid.NewGuid();var generation=Guid.NewGuid();var grant=Guid.NewGuid();var writer=Guid.NewGuid();
            var principal=Guid.NewGuid();var head=Guid.NewGuid();var permission=Guid.NewGuid();
            var expires=DateTime.UtcNow.AddHours(variant=="expired"?-1:1);
            if(variant=="expired-after-begin")
            {
                await using var timing=new NpgsqlCommand("SELECT transaction_timestamp()+interval '1 microsecond', clock_timestamp()>transaction_timestamp()+interval '1 microsecond'",db,tx);
                await using var time=await timing.ExecuteReaderAsync();Assert.True(await time.ReadAsync());expires=time.GetDateTime(0);
                Assert.True(time.GetBoolean(1),"Fixture must observe actual server expiry after BEGIN and before authorization; no client sleep or inferred expiry.");
            }
            if(variant=="unsafe-schema-create")
            {
                await using var unsafeGrant=new NpgsqlCommand("RESET ROLE; GRANT CREATE ON SCHEMA tc_finance TO tradecore_financial_test_runtime; SET LOCAL ROLE tradecore_paper_ledger_owner",db,tx);
                await unsafeGrant.ExecuteNonQueryAsync();
            }
            await using(var seed=f.Command(db,tx,"""
                INSERT INTO tc_finance."RecoveryGenerations" ("DeploymentId","GenerationId","ExpectedReference","IsolationEvidence","AuthorizerId")
                  VALUES (@deployment,@generation,'\x01','\x01',@principal);
                INSERT INTO tc_finance."RecoveryAuthorityHead" ("DeploymentId","GenerationId","Held","Version") VALUES (@deployment,@generation,@recoveryHeld,1);
                INSERT INTO tc_finance."ServiceAccountBindings" ("UserId","AccountId","VenueAccountId","DatabaseLogin","PrincipalId","DeploymentId","WriterId","Enabled")
                  VALUES (@u,@a,@v,'tradecore_financial_test_service',@principal,@deployment,@writer,@enabled);
                INSERT INTO tc_finance."AuthorizationAuthorityHeads" ("PrincipalKind","PrincipalId","ScopeKind","ScopeId","UserId","AccountId","VenueAccountId","Status","Version","Head","ExpiresUtc","PermissionRevision")
                  VALUES (2,@principal,2,@a,@u,@a,@v,@status,2,@head,@expires,@permission);
                INSERT INTO tc_finance."GlobalAuthorityHeads" ("AuthorityKind","AuthorityId","Version","Head","ProducingOperation","GenerationId","WriterGrantId","Held","Cause")
                  VALUES (1,@deployment,1,@head,@op,@generation,@grant,@globalHeld,'\x01');
                INSERT INTO tc_finance."UserAuthorityHeads" ("UserId","AuthorityKind","AuthorityId","Version","Head","ProducingOperation","GenerationId","WriterGrantId","Held","Cause")
                  VALUES (@u,1,@u,1,@head,@op,@generation,@grant,@userHeld,'\x01');
                INSERT INTO tc_finance."WriterGrants" ("UserId","AccountId","VenueAccountId","WriterGrantId","DeploymentId","GenerationId","Fence","WriterId","Cause")
                  VALUES (@u,@a,@v,@grant,@deployment,@generation,17,@grantWriter,'\x01');
                INSERT INTO tc_finance."WriterAuthorityHeads" ("UserId","AccountId","VenueAccountId","WriterGrantId","Version") VALUES (@u,@a,@v,@grant,3);
                INSERT INTO tc_finance."AccountAuthorityHeads" ("UserId","AccountId","VenueAccountId","Version","Head","ProducingOperation","GenerationId","WriterGrantId","Held","Cause")
                  VALUES (@u,@a,@v,4,@head,@op,@generation,@grant,@accountHeld,'\x01');
                GRANT EXECUTE ON FUNCTION tc_finance.retention_authority_v1(uuid,uuid,uuid) TO tradecore_financial_test_runtime;
                RESET ROLE;
                SET LOCAL SESSION AUTHORIZATION tradecore_financial_test_service;
                """))
            {
                foreach(var (name,value) in new (string,object)[]{("deployment",deployment),("generation",generation),("grant",grant),("writer",writer),
                    ("principal",principal),("head",head),("permission",permission),("grantWriter",variant=="writer-mismatch"?Guid.NewGuid():writer),
                    ("enabled",variant!="disabled"),("recoveryHeld",variant=="recovery-held"),("globalHeld",variant=="global-held"),
                    ("userHeld",variant=="user-held"),("accountHeld",variant=="account-held"),("status",variant=="revoked"?2:1),
                    ("expires",expires)}) seed.Parameters.AddWithValue(name,value);
                await seed.ExecuteNonQueryAsync();
            }
            await using var read=new NpgsqlCommand("SELECT tc_finance.retention_authority_v1(@u,@a,@v)::text",db,tx);
            read.Parameters.AddWithValue("u",f.User);read.Parameters.AddWithValue("a",variant=="foreign-account"?Guid.NewGuid():f.Account);read.Parameters.AddWithValue("v",f.Venue);
            if(expectedError is not null)
            {var error=await Assert.ThrowsAsync<PostgresException>(()=>read.ExecuteScalarAsync());Assert.Equal(expectedError,error.SqlState);}
            else
            {
                using var result=JsonDocument.Parse((string)(await read.ExecuteScalarAsync())!);
                Assert.Equal(principal,result.RootElement.GetProperty("principal").GetGuid());
                Assert.Equal(grant,result.RootElement.GetProperty("grant").GetGuid());
                Assert.Equal("17",result.RootElement.GetProperty("fence").GetString());
                Assert.Equal(permission,result.RootElement.GetProperty("permissionRevision").GetGuid());
            }
            await tx.RollbackAsync();
        }
        await using var fresh=new NpgsqlConnection(Provisioning.Connection(Provisioning.Configuration()));await fresh.OpenAsync();
        await using var restored=new NpgsqlCommand(AuthorityInventorySql,fresh);
        Assert.Equal(before,Assert.IsType<string>(await restored.ExecuteScalarAsync()));await Provisioning.VerifyAsync();
    }
}
