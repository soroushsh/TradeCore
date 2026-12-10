using System.Data;
using Npgsql;
using TradeCore.Application.FinancialArithmetic.Envelopes;
using TradeCore.Infrastructure.Persistence.G02;
using static TradeCore.IntegrationTests.IsolatedM06Fixture;

namespace TradeCore.IntegrationTests;

[Collection("TradeCore isolated M06")]
public sealed class IsolatedRetentionOperationalAdmissionPostgresTests
{
    [Theory]
    [InlineData("tradecore_paper_test_runner","original")]
    [InlineData("tradecore_financial_test_operator","original")]
    [InlineData("tradecore_paper_test_runner","principal")]
    [InlineData("tradecore_financial_test_operator","deployment")]
    [InlineData("tradecore_financial_test_service","active-transaction")]
    [InlineData("tradecore_financial_test_service","expired-permission")]
    public async Task OperationalDenialPreservesOriginalFinancialCompletion(string login,string denial)
    {
        var f=await NewAttemptAsync();
        DateTime? expires=null;DateTime? denyAfter=null;
        async Task SetExpiry(DateTime value)
        {
            await using var db=await BootstrapAsync();await using var tx=await db.BeginTransactionAsync(IsolationLevel.Serializable);
            await using var q=f.Seed.Command(db,tx,"""
                UPDATE tc_finance."AuthorizationAuthorityHeads" SET "ExpiresUtc"=@expires
                WHERE "UserId"=@u AND "AccountId"=@a AND "VenueAccountId"=@v AND "PrincipalId"=@principal
                """);q.Parameters.AddWithValue("expires",value);q.Parameters.AddWithValue("principal",f.Seed.Principal);
            Assert.Equal(1,await q.ExecuteNonQueryAsync());await tx.CommitAsync();
        }
        if(denial=="expired-permission")
        {
            await using var db=await BootstrapAsync();await using var tx=await db.BeginTransactionAsync(IsolationLevel.Serializable);
            await using var q=f.Seed.Command(db,tx,"""
                SELECT "ExpiresUtc",clock_timestamp()+interval '5 seconds' FROM tc_finance."AuthorizationAuthorityHeads"
                WHERE "UserId"=@u AND "AccountId"=@a AND "VenueAccountId"=@v AND "PrincipalId"=@principal
                """);q.Parameters.AddWithValue("principal",f.Seed.Principal);
            await using(var rows=await q.ExecuteReaderAsync()){Assert.True(await rows.ReadAsync());expires=rows.GetDateTime(0);denyAfter=rows.GetDateTime(1);}
            await tx.RollbackAsync();await SetExpiry(denyAfter.Value);
        }
        await using var service=await IsolatedPaperTestConnection.OpenAsync(Target("tradecore_financial_test_service"));
        var charge=await IsolatedRetentionAttempt.ChargeAsync(service,f.Original);Assert.True(charge.CommitAcknowledged);
        await using var permit=Assert.IsType<IsolatedRetentionAttempt.OneUsePermit>(charge.Permit);
        await using var financial=await IsolatedPaperTestConnection.OpenAsync(Target("tradecore_financial_test_service"));
        var staged=Assert.IsType<RetainStageResult.Staged>(await permit.StageAsync(financial));
        await using var request=await IsolatedPaperTestConnection.OpenAsync(Target(login));
        // Genuine safe, pinned role admission is distinct from ordinary observer
        // authority. Runner and operator have no valid ordinary-observer grant;
        // even exact service identity DATA cannot confer that capability.
        await request.VerifyAsync(null);
        await using(var q=new NpgsqlCommand("""
            SELECT session_user::text,pg_catalog.has_function_privilege(session_user,
              (SELECT p.oid FROM pg_catalog.pg_proc p JOIN pg_catalog.pg_namespace n ON n.oid=p.pronamespace
               WHERE n.nspname='tc_finance' AND p.proname='observe_retention_admin_aware_v1'),'EXECUTE')
            """,request.Connection))
        {
            await using var rows=await q.ExecuteReaderAsync();Assert.True(await rows.ReadAsync());
            Assert.Equal(login,rows.GetString(0));Assert.Equal(login=="tradecore_financial_test_service",rows.GetBoolean(1));
        }
        var current=denial switch{
            "principal"=>f.Current with{Principal=Guid.NewGuid()},
            "deployment"=>f.Current with{Deployment=Guid.NewGuid()},_=>f.Current};
        NpgsqlTransaction? occupied=null;
        if(denial=="active-transaction")occupied=await request.BeginSerializableAsync();
        if(denyAfter is {} until){var wait=until-DateTime.UtcNow;if(wait>TimeSpan.Zero)await Task.Delay(wait+TimeSpan.FromMilliseconds(100));}
        var committed=false;var resolved=false;var expiryRestored=false;
        try
        {
            var failure=await Record.ExceptionAsync(()=>IsolatedRetentionOutcome.ObserveWholeRollbackAsync(request,current,permit,Guid.NewGuid()));
            Assert.NotNull(failure);
            if(occupied is not null){await occupied.DisposeAsync();occupied=null;}
            // First original COMMIT, never a retry. A denied observer cannot
            // consume its slot, abort its transaction or append a rollback fact.
            committed=await permit.CommitFinancialAsync();Assert.True(committed);
            if(expires is {} restore){await SetExpiry(restore);expiryRestored=true;}
            var result=await IsolatedRetentionOutcome.InspectOriginalReceiptAsync(service,f.Current,f.Original,Guid.NewGuid(),new(WriterEnvelopeCodec.OperationWork));
            Assert.True(result.Acknowledged);Assert.Equal(RetentionAttemptStatus.Committed,result.Status);resolved=true;
            Assert.Equal(f.Original.Encode(),charge.Original.Encode());
            await using var db=await BootstrapAsync();await using var tx=await db.BeginTransactionAsync(IsolationLevel.Serializable);
            await using var q=f.Seed.Command(db,tx,"""
                SELECT (SELECT count(*)::integer FROM tc_finance."FinancialOperationReceipts"
                  WHERE "UserId"=@u AND "AccountId"=@a AND "VenueAccountId"=@v AND "OperationId"=@op AND "ResultBytes"=@result),
                  tc_finance.retention_admin_history_body_v1(@u,@a,@v,@op)::text
                """);q.Parameters.AddWithValue("op",f.Original.Context.OriginalOperationId);q.Parameters.AddWithValue("result",staged.Result.ToArray());
            await using(var rows=await q.ExecuteReaderAsync())
            {
                Assert.True(await rows.ReadAsync());Assert.Equal(1,rows.GetInt32(0));
                using var doc=System.Text.Json.JsonDocument.Parse(rows.GetString(1));
                var history=IsolatedRetentionAdminApplication.ReadHistoryData(doc.RootElement,f.Original);
                Assert.DoesNotContain(history.Facts,x=>x.Kind==RetentionAttemptFactKind.WholeRollback);
            }
            await tx.RollbackAsync();
            await Assert.ThrowsAsync<InvalidOperationException>(()=>permit.CommitFinancialAsync());
            await Assert.ThrowsAsync<InvalidOperationException>(()=>permit.StageAsync(financial));
            Assert.Null((await IsolatedRetentionAttempt.ChargeAsync(service,f.Original)).Permit);
        }
        finally
        {
            if(occupied is not null)await occupied.DisposeAsync();
            if(!resolved)
            {
                // Old-source red failures genuinely rolled back. Release only
                // this invocation's IO, restore its synthetic permission, then
                // record genuine rollback or conservative uncertainty.
                if(!committed)
                {
                    RetentionAttemptStart? rolledBack=null;
                    try{rolledBack=await permit.AcknowledgeWholeRollbackAsync();}catch(InvalidOperationException){}
                    if(rolledBack is null)await permit.DisposeAsync();
                    if(expires is {} restore && !expiryRestored){await SetExpiry(restore);expiryRestored=true;}
                    var result=rolledBack is not null
                        ? await IsolatedRetentionOutcome.ObserveWholeRollbackAsync(service,f.Current,permit,Guid.NewGuid())
                        : await IsolatedRetentionOutcome.ObserveUncertaintyAsync(service,f.Current,f.Original,Guid.NewGuid(),RetentionUncertainty.InfrastructureFailure);
                    Assert.True(result.Acknowledged);
                }
                else
                {
                    if(expires is {} restore && !expiryRestored){await SetExpiry(restore);expiryRestored=true;}
                    Assert.True((await IsolatedRetentionOutcome.InspectOriginalReceiptAsync(service,f.Current,f.Original,Guid.NewGuid(),new(WriterEnvelopeCodec.OperationWork))).Acknowledged);
                }
            }
        }
    }
}
