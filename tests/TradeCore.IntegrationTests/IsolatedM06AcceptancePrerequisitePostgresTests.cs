using System.Data;
using System.Text.Json;
using Microsoft.EntityFrameworkCore;
using Npgsql;
using TradeCore.Application.FinancialArithmetic.Envelopes;
using TradeCore.Infrastructure.Persistence.G02;
using static TradeCore.IntegrationTests.IsolatedM06Fixture;

namespace TradeCore.IntegrationTests;

[Collection("TradeCore isolated M06")]
public sealed class IsolatedM06AcceptancePrerequisitePostgresTests
{
    [Fact]
    public async Task ExactMigratorCanReadSixAppliedAndZeroPendingCompiledMigrationsWithoutOwnerRole()
    {
        await using var db=await MigratorAsync();
        await using var context=new G02FinancialDbContext(new DbContextOptionsBuilder<G02FinancialDbContext>()
            .UseNpgsql(db,options=>options.MigrationsHistoryTable("__G02MigrationsHistory","tc_finance")).Options);
        // Keep this historical test identity; the separate forward remediation
        // adds migration seven without rewriting any of the prior six entries.
        var applied=(await context.Database.GetAppliedMigrationsAsync()).ToArray();Assert.Equal(7,applied.Length);
        Assert.Equal("20261208190000_G02CurrentOriginalProof",applied[^1]);Assert.Equal(context.Database.GetMigrations(),applied);
        Assert.Empty(await context.Database.GetPendingMigrationsAsync());
        await using var actual=new NpgsqlCommand("SELECT current_user::text=session_user::text AND session_user='tradecore_paper_test_migrator'",db);
        Assert.True((bool)(await actual.ExecuteScalarAsync())!);
    }

    [Fact]
    public async Task CurrentAdminPermissionExpiryDuringActualRowLockWaitCannotApplyDecision()
    {
        var f=await OriginalAsync();await using var admin=await IsolatedPaperTestConnection.OpenAsync(Target("tradecore_financial_test_operator"));
        await using var db=await BootstrapAsync();
        await using(var setup=f.Seed.Command(db,null!,"UPDATE tc_finance.\"AuthorizationAuthorityHeads\" SET \"ExpiresUtc\"=clock_timestamp()+interval '2 seconds' WHERE \"PrincipalId\"=@admin AND \"AccountId\"=@a"))
        {setup.Parameters.AddWithValue("admin",f.Admin);Assert.Equal(1,await setup.ExecuteNonQueryAsync());}
        await using var blocker=await db.BeginTransactionAsync(IsolationLevel.Serializable);
        await using(var locked=f.Seed.Command(db,blocker,"SELECT 1 FROM tc_finance.\"AuthorizationAuthorityHeads\" WHERE \"PrincipalId\"=@admin AND \"AccountId\"=@a FOR UPDATE"))
        {locked.Parameters.AddWithValue("admin",f.Admin);Assert.NotNull(await locked.ExecuteScalarAsync());}
        var decision=RetentionAdminCommittedIntentData.CreateData(f.Original,Guid.NewGuid(),RetentionAttemptStatus.Committed);
        var apply=IsolatedRetentionAdminApplication.ApplyAsync(admin,f.Current,f.Original,decision,new(WriterEnvelopeCodec.OperationWork));
        var waited=false;Exception? error=null;
        try
        {
            var timeout=DateTime.UtcNow.AddSeconds(5);
            while(DateTime.UtcNow<timeout && !apply.IsCompleted)
            {
                await using var wait=new NpgsqlCommand("SELECT pg_stat_clear_snapshot(); SELECT wait_event_type='Lock' FROM pg_stat_activity WHERE pid=@pid",db,blocker);
                wait.Parameters.AddWithValue("pid",admin.Connection.ProcessID);
                // ExecuteReader advances past pg_stat_clear_snapshot's void row.
                await using var rows=await wait.ExecuteReaderAsync();
                Assert.True(await rows.ReadAsync());Assert.True(await rows.NextResultAsync());
                waited=await rows.ReadAsync() && !rows.IsDBNull(0) && rows.GetBoolean(0);
                if(waited)break;await Task.Delay(20);
            }
            Assert.True(waited,"No actual permission-row lock wait observed.");
            var expired=false;
            while(DateTime.UtcNow<timeout)
            {
                await using var clock=f.Seed.Command(db,blocker,"SELECT clock_timestamp()>=\"ExpiresUtc\" FROM tc_finance.\"AuthorizationAuthorityHeads\" WHERE \"PrincipalId\"=@admin AND \"AccountId\"=@a");clock.Parameters.AddWithValue("admin",f.Admin);
                expired=(bool)(await clock.ExecuteScalarAsync())!;if(expired)break;await Task.Delay(20);
            }
            Assert.True(expired);
        }
        finally
        {await blocker.RollbackAsync();error=await Record.ExceptionAsync(()=>apply);}
        Assert.Equal("TC004",Assert.IsType<PostgresException>(error).SqlState);
        await using var inspect=f.Seed.Command(db,null!,"SELECT tc_finance.retention_admin_history_body_v1(@u,@a,@v,@op)::text");inspect.Parameters.AddWithValue("op",f.Original.Context.OriginalOperationId);
        using var root=JsonDocument.Parse((string)(await inspect.ExecuteScalarAsync())!);var history=IsolatedRetentionAdminApplication.ReadHistoryData(root.RootElement,f.Original);
        Assert.Equal(RetentionAttemptStatus.Unknown,history.Status);Assert.True(history.Held);Assert.Null(history.DecisionData);Assert.Equal(2,history.Facts.Length);
    }
}
