using System.Security.Cryptography;
using System.Text.Json;
using TradeCore.Application.FinancialArithmetic.Envelopes;
using TradeCore.Infrastructure.Persistence.G02;
using static TradeCore.IntegrationTests.IsolatedM06Fixture;

namespace TradeCore.IntegrationTests;

[Collection("TradeCore isolated M06")]
public sealed class IsolatedRetentionFaultPreparationTests
{
    [Fact]
    public async Task PrepareOneNewOriginalForOwnedFaultWorker()
    {
        var input=await NewAttemptAsync();
        await File.WriteAllTextAsync(Path.Combine(EvidenceDirectory,"prepared.json"),JsonSerializer.Serialize(new
        {
            operation=input.Original.Context.OriginalOperationId,original=Convert.ToBase64String(input.Original.Encode()),
            originalSha256=Convert.ToHexString(SHA256.HashData(input.Original.Encode())),owner=input.Original.Context.Owner,
            principal=input.Seed.Principal,deployment=input.Seed.Deployment,writer=input.Seed.Writer,
            systemIdentifier="7716663408440891312",status="DATA only; no charge or invocation yet"
        }));
    }
}

// Dedicated deliberately interrupted test process, never included by ordinary
// focused filters. No opt-in request => fail closed, never silently PASS/SKIP.
[Collection("TradeCore isolated M06")]
public sealed class IsolatedRetentionOwnedFaultWorkerTests
{
    [Fact]
    public async Task RunOneExplicitOwnedFaultInvocation()
    {
        var requestPath=Environment.GetEnvironmentVariable("TRADECORE_M06_FAULT_REQUEST") ?? throw new InvalidOperationException("Owned fault request required.");
        var root=Path.GetFullPath(EvidenceDirectory)+Path.DirectorySeparatorChar;
        if(!Path.GetFullPath(requestPath).StartsWith(root,StringComparison.OrdinalIgnoreCase))throw new InvalidOperationException("Fault request must be inside exact owned evidence directory.");
        var bytes=await File.ReadAllBytesAsync(requestPath);using var request=JsonDocument.Parse(bytes);var r=request.RootElement;
        if(r.GetProperty("systemIdentifier").GetString()!="7716663408440891312")throw new InvalidOperationException("Wrong fault target.");
        var mode=r.GetProperty("mode").GetString();Assert.True(mode is "provisional-crash" or "committed-application-ack-loss" or "transport-commit-ack-loss" or "before-charge-crash" or "after-charge-crash");
        var original=RetentionAttemptStart.Decode(Convert.FromBase64String(r.GetProperty("original").GetString()!));
        Assert.Equal(r.GetProperty("originalSha256").GetString(),Convert.ToHexString(SHA256.HashData(original.Encode())));
        Assert.Equal(r.GetProperty("operation").GetGuid(),original.Context.OriginalOperationId);
        IsolatedPaperTestTargetData TargetForWorker()=>mode=="transport-commit-ack-loss"?TargetIPv4ForTransportFault("tradecore_financial_test_service"):Target("tradecore_financial_test_service");
        await using var operational=await IsolatedPaperTestConnection.OpenAsync(TargetForWorker());
        if(mode=="before-charge-crash"){await ChargeWindowBarrier(false);return;}
        var charge=await IsolatedRetentionAttempt.ChargeAsync(operational,original);Assert.True(charge.CommitAcknowledged);Assert.NotNull(charge.Permit);
        await using var permit=charge.Permit!;
        if(mode=="after-charge-crash"){await ChargeWindowBarrier(true);return;}
        await using var financial=await IsolatedPaperTestConnection.OpenAsync(TargetForWorker());
        var staged=Assert.IsType<RetainStageResult.Staged>(await permit.StageAsync(financial));
        var driverCommitAcknowledged=false;
        if(mode=="committed-application-ack-loss")
        {Assert.True(await permit.CommitFinancialAsync());driverCommitAcknowledged=true;}
        var barrier=new{workerPid=Environment.ProcessId,financialBackendPid=financial.Connection.ProcessID,
            originalOperation=original.Context.OriginalOperationId,originalSha256=Convert.ToHexString(SHA256.HashData(original.Encode())),
            requestSha256=Convert.ToHexString(SHA256.HashData(bytes)),mode,driverCommitAcknowledged,
            state=driverCommitAcknowledged?"COMMITTED_DRIVER_ACK_RECEIVED_APPLICATION_ACK_WITHHELD":mode=="transport-commit-ack-loss"?"STAGED_AWAITING_COMMIT_ARM":"STAGED_UNCOMMITTED",
            provisionalResult=Convert.ToBase64String(staged.Result.ToArray()),applicationAcknowledgementDelivered=false,utc=DateTimeOffset.UtcNow};
        var barrierPath=Path.Combine(EvidenceDirectory,"worker-barrier.json");Assert.False(File.Exists(barrierPath));
        await File.WriteAllTextAsync(barrierPath,JsonSerializer.Serialize(barrier));
        if(mode=="transport-commit-ack-loss")
        {
            var go=Path.Combine(EvidenceDirectory,"commit-go.txt");var timeout=DateTime.UtcNow.AddSeconds(30);
            while(!File.Exists(go) && DateTime.UtcNow<timeout)await Task.Delay(50);
            Assert.True(File.Exists(go),"Transport controller did not arm exact financial flow.");
            Assert.Equal(Convert.ToHexString(SHA256.HashData(bytes)),(await File.ReadAllTextAsync(go)).Trim());
            Assert.False(await permit.CommitFinancialAsync());
            await Assert.ThrowsAsync<InvalidOperationException>(()=>permit.AcknowledgeWholeRollbackAsync());
            await Assert.ThrowsAsync<InvalidOperationException>(()=>permit.StageAsync(financial));
            await File.WriteAllTextAsync(Path.Combine(EvidenceDirectory,"transport-result.json"),JsonSerializer.Serialize(new
            {
                originalOperation=original.Context.OriginalOperationId,barrier.financialBackendPid,
                commitAcknowledged=false,reported="UNKNOWN",rollbackProofDenied=true,invocationReuseDenied=true,
                requestSha256=Convert.ToHexString(SHA256.HashData(bytes)),utc=DateTimeOffset.UtcNow
            }));
            return;
        }
        // The external owner controller must kill this exact owned test worker
        // or crash only the verified dedicated cluster. A normal return would
        // invalidate the intended fault experiment, so timeout is a failure.
        await Task.Delay(TimeSpan.FromSeconds(60));
        Assert.Fail("Owned fault controller did not interrupt the worker; no fault success is inferred.");

        async Task ChargeWindowBarrier(bool acknowledged)
        {
            var path=Path.Combine(EvidenceDirectory,"worker-barrier.json");Assert.False(File.Exists(path));
            await File.WriteAllTextAsync(path,JsonSerializer.Serialize(new
            {
                workerPid=Environment.ProcessId,financialBackendPid=operational.Connection.ProcessID,
                originalOperation=original.Context.OriginalOperationId,originalSha256=Convert.ToHexString(SHA256.HashData(original.Encode())),
                requestSha256=Convert.ToHexString(SHA256.HashData(bytes)),mode,driverCommitAcknowledged=acknowledged,
                state=acknowledged?"CHARGE_ACKNOWLEDGED_FINANCIAL_INVOCATION_NOT_STARTED":"BEFORE_CHARGE_NO_FINANCIAL_INVOCATION",
                applicationAcknowledgementDelivered=false,utc=DateTimeOffset.UtcNow
            }));
            await Task.Delay(TimeSpan.FromSeconds(60));Assert.Fail("Owned controller did not interrupt the charge-window worker.");
        }
    }
}

[Collection("TradeCore isolated M06")]
public sealed class IsolatedRetentionRestartVerificationTests
{
    [Fact]
    public async Task RestartedOriginalNeverMintsPermitAndUncertaintyRemainsHeld()
    {
        var requestPath=Environment.GetEnvironmentVariable("TRADECORE_M06_FAULT_REQUEST") ?? throw new InvalidOperationException("Owned restart request required.");
        using var request=JsonDocument.Parse(await File.ReadAllBytesAsync(requestPath));var r=request.RootElement;
        var original=RetentionAttemptStart.Decode(Convert.FromBase64String(r.GetProperty("original").GetString()!));
        Assert.Equal(r.GetProperty("originalSha256").GetString(),Convert.ToHexString(SHA256.HashData(original.Encode())));
        var current=new TrustedRetentionResolutionIdentity(original.Context.Owner,r.GetProperty("principal").GetGuid(),r.GetProperty("deployment").GetGuid(),r.GetProperty("writer").GetGuid());
        var mode=r.GetProperty("mode").GetString();
        if(mode=="before-charge-crash")
        {
            await using var db=await BootstrapAsync();await using var absent=new Npgsql.NpgsqlCommand("""
                SELECT NOT EXISTS(SELECT 1 FROM tc_finance."OperationControls" WHERE "OperationId"=@op)
                  AND NOT EXISTS(SELECT 1 FROM tc_finance."OperationAttemptFacts" WHERE "OperationId"=@op)
                  AND NOT EXISTS(SELECT 1 FROM tc_finance."FinancialOperationReceipts" WHERE "OperationId"=@op)
                """,db);absent.Parameters.AddWithValue("op",original.Context.OriginalOperationId);
            Assert.True((bool)(await absent.ExecuteScalarAsync())!);
            // This verification does not call charge, create a permit, or infer
            // rollback/outcome authority from absence of a durable attempt.
            return;
        }
        await using var operational=await IsolatedPaperTestConnection.OpenAsync(Target("tradecore_financial_test_service"));
        var recovered=await IsolatedRetentionAttempt.ChargeAsync(operational,original);
        Assert.True(recovered.CommitAcknowledged);Assert.Null(recovered.Permit);Assert.Equal(original.Encode(),recovered.Original.Encode());
        var unknown=await IsolatedRetentionOutcome.ObserveUncertaintyAsync(operational,current,original,Guid.NewGuid(),
            mode is "provisional-crash" or "after-charge-crash"?RetentionUncertainty.Restart:RetentionUncertainty.CommitAcknowledgementLost);
        Assert.True(unknown.Acknowledged);Assert.Equal(RetentionAttemptStatus.Unknown,unknown.Status);
        var inspected=await IsolatedRetentionOutcome.InspectOriginalReceiptAsync(operational,current,original,Guid.NewGuid(),new(WriterEnvelopeCodec.OperationWork));
        Assert.True(inspected.Acknowledged);Assert.Equal(RetentionAttemptStatus.Unknown,inspected.Status);
        Assert.Null((await IsolatedRetentionAttempt.ChargeAsync(operational,original)).Permit);
        await File.WriteAllTextAsync(Path.Combine(EvidenceDirectory,"restart-verification.json"),JsonSerializer.Serialize(new{mode,
            originalSha256=Convert.ToHexString(SHA256.HashData(original.Encode())),status="UNKNOWN/Held; no permit after actual cluster restart",utc=DateTimeOffset.UtcNow}));
    }
}
