using System.Security.Cryptography;
using System.Text.Json;
using Npgsql;
using TradeCore.Infrastructure.Persistence.G02;
using static TradeCore.IntegrationTests.IsolatedM06Fixture;

namespace TradeCore.IntegrationTests;

[Collection("TradeCore isolated M06")]
public sealed class IsolatedRetentionAuthorProbeRecoveryTests
{
    [Fact]
    public async Task CloseAbandonedAuthorProbeUncertaintyWithoutFinancialRetryOrInventedRollback()
    {
        if(Environment.GetEnvironmentVariable("TRADECORE_M06_HARNESS_RECOVERY")!="author-failed-or-abandoned-probes-only")throw new InvalidOperationException("Explicit sole-owner author probe recovery required.");
        Directory.CreateDirectory(EvidenceDirectory);await using var db=await BootstrapAsync();
        await using(var idle=new NpgsqlCommand("SELECT count(*)=0 FROM pg_stat_activity WHERE datname=current_database() AND pid<>pg_backend_pid() AND xact_start IS NOT NULL",db))Assert.True((bool)(await idle.ExecuteScalarAsync())!);
        var originals=new List<(RetentionAttemptStart Original,string Before)>();
        await using(var query=new NpgsqlCommand("""
            SELECT f."Evidence",tc_finance.retention_admin_history_body_v1(c."UserId",c."AccountId",c."VenueAccountId",c."OperationId")::text
            FROM tc_finance."OperationControls" c JOIN tc_finance."OperationAttemptFacts" f
              USING("UserId","AccountId","VenueAccountId","OperationId")
            WHERE c."Status"=1 AND c."Namespace"=convert_to('g02.retain-protection.v1','UTF8')
              AND c."PolicyRevision"=convert_to('g02.local.single-attempt.no-retry.v1','UTF8')
              AND f."FactOrdinal"=0 AND f."Kind"=1 AND f."AttemptNumber"=1
            ORDER BY c."OperationId" LIMIT 65
            """,db))
        await using(var rows=await query.ExecuteReaderAsync())
            while(await rows.ReadAsync())originals.Add((RetentionAttemptStart.Decode(rows.GetFieldValue<byte[]>(0)),rows.GetString(1)));
        Assert.InRange(originals.Count,0,64);
        foreach(var(original,before) in originals)
        {
            var path=Path.Combine(EvidenceDirectory,"recovery-"+original.Context.OriginalOperationId.ToString("N")+".json");Assert.False(File.Exists(path));
            await File.WriteAllTextAsync(path,JsonSerializer.Serialize(new{operation=original.Context.OriginalOperationId,
                originalSha256=Convert.ToHexString(SHA256.HashData(original.Encode())),before,status="STARTED genuine author infrastructure uncertainty; no financial retry/rollback proof"}));
            var current=new TrustedRetentionResolutionIdentity(original.Context.Owner,original.Context.Principal,original.Context.Deployment,original.Context.Writer);
            await using var operational=await IsolatedPaperTestConnection.OpenAsync(Target("tradecore_financial_test_service"));
            var outcome=await IsolatedRetentionOutcome.ObserveUncertaintyAsync(operational,current,original,Guid.NewGuid(),RetentionUncertainty.InfrastructureFailure);
            Assert.True(outcome.Acknowledged);Assert.Equal(RetentionAttemptStatus.Unknown,outcome.Status);
            await using var inspect=new NpgsqlCommand("SELECT tc_finance.retention_admin_history_body_v1(@u,@a,@v,@op)::text",db);
            inspect.Parameters.AddWithValue("u",original.Context.Owner.UserId);inspect.Parameters.AddWithValue("a",original.Context.Owner.AccountId);
            inspect.Parameters.AddWithValue("v",original.Context.Owner.VenueAccountId);inspect.Parameters.AddWithValue("op",original.Context.OriginalOperationId);
            var after=(string)(await inspect.ExecuteScalarAsync())!;using var history=JsonDocument.Parse(after);
            var actual=IsolatedRetentionAdminApplication.ReadHistoryData(history.RootElement,original);
            Assert.True(actual.Held);Assert.Equal(RetentionAttemptStatus.Unknown,actual.Status);Assert.Null(actual.DecisionData);
            await File.WriteAllTextAsync(Path.Combine(EvidenceDirectory,"completed-"+original.Context.OriginalOperationId.ToString("N")+".json"),
                JsonSerializer.Serialize(new{operation=original.Context.OriginalOperationId,before,after,originalStartPreserved=true,
                    status="AUTHOR UNKNOWN/Held recorded; no charge/invocation/retry/Abort/hold release"}));
        }
        await File.WriteAllTextAsync(Path.Combine(EvidenceDirectory,"RECOVERED.json"),JsonSerializer.Serialize(new
        {count=originals.Count,scope="sole owned isolated author probes",noFinancialInvocation=true,noChargeOrRollbackProof=true,utc=DateTimeOffset.UtcNow}));
    }
}
