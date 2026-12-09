using System.Security.Cryptography;
using System.Text.Json;
using Npgsql;
using TradeCore.Application.FinancialArithmetic.Envelopes;
using TradeCore.Infrastructure.Persistence.G02;
using static TradeCore.IntegrationTests.IsolatedM06Fixture;

namespace TradeCore.IntegrationTests;

// Dedicated controller-only tests. Missing opt-in fails closed; these are never
// part of an ordinary connected filter and never substitute an injected error.
internal static class IsolatedOperationalAckRequest
{
    internal static string Mode=>Environment.GetEnvironmentVariable("TRADECORE_M06_OPERATIONAL_ACK_MODE") is { } mode &&
        mode is "charge-transport-ack-loss" or "admin-transport-ack-loss" or "observer-transport-ack-loss"?mode:throw new InvalidOperationException("Exact owned operational ACK mode required.");
    internal static async Task<(byte[] Bytes,JsonDocument Document)> ReadAsync()
    {
        var path=Environment.GetEnvironmentVariable("TRADECORE_M06_FAULT_REQUEST")??throw new InvalidOperationException("Owned request required.");
        if(!Path.GetFullPath(path).StartsWith(Path.GetFullPath(EvidenceDirectory)+Path.DirectorySeparatorChar,StringComparison.OrdinalIgnoreCase))throw new InvalidOperationException("Request must be inside exact owned evidence directory.");
        var bytes=await File.ReadAllBytesAsync(path);var document=JsonDocument.Parse(bytes);
        if(document.RootElement.GetProperty("mode").GetString()!=Mode || document.RootElement.GetProperty("systemIdentifier").GetString()!="7716663408440891312")
        {document.Dispose();throw new InvalidOperationException("Wrong owned fault request.");}
        return(bytes,document);
    }
}

[Collection("TradeCore isolated M06")]
public sealed class IsolatedOperationalAckPreparationTests
{
    [Fact]
    public async Task PrepareExactOperationalAckOriginalWithoutRetry()
    {
        var mode=IsolatedOperationalAckRequest.Mode;
        var input=mode=="charge-transport-ack-loss"?await NewAttemptAsync():null;
        var admin=mode!="charge-transport-ack-loss"?await OriginalAsync():null;
        var original=input?.Original??admin!.Original;var seed=input?.Seed??admin!.Seed;
        await File.WriteAllTextAsync(Path.Combine(EvidenceDirectory,"prepared.json"),JsonSerializer.Serialize(new
        {
            mode,operation=original.Context.OriginalOperationId,original=Convert.ToBase64String(original.Encode()),
            originalSha256=Convert.ToHexString(SHA256.HashData(original.Encode())),principal=seed.Principal,
            deployment=seed.Deployment,writer=seed.Writer,admin=admin?.Admin,decision=Guid.NewGuid(),systemIdentifier="7716663408440891312"
        }));
    }
}

[Collection("TradeCore isolated M06")]
public sealed class IsolatedOperationalAckWorkerTests
{
    [Fact]
    public async Task ActualOperationalCommitResponseLossNeverReportsAcknowledgement()
    {
        var(bytes,document)=await IsolatedOperationalAckRequest.ReadAsync();using var request=document;var r=request.RootElement;
        var original=RetentionAttemptStart.Decode(Convert.FromBase64String(r.GetProperty("original").GetString()!));
        Assert.Equal(r.GetProperty("originalSha256").GetString(),Convert.ToHexString(SHA256.HashData(original.Encode())));
        Assert.Equal(r.GetProperty("operation").GetGuid(),original.Context.OriginalOperationId);
        var charge=IsolatedOperationalAckRequest.Mode=="charge-transport-ack-loss";
        var observer=IsolatedOperationalAckRequest.Mode=="observer-transport-ack-loss";
        await using var operational=await IsolatedPaperTestConnection.OpenAsync(TargetIPv4ForTransportFault(charge||observer?"tradecore_financial_test_service":"tradecore_financial_test_operator"));
        await File.WriteAllTextAsync(Path.Combine(EvidenceDirectory,"worker-ready.json"),JsonSerializer.Serialize(new
        {workerPid=Environment.ProcessId,backendPid=operational.Connection.ProcessID,originalOperation=original.Context.OriginalOperationId,
            requestSha256=Convert.ToHexString(SHA256.HashData(bytes)),utc=DateTimeOffset.UtcNow}));
        if(charge)
        {
            var result=await IsolatedRetentionAttempt.ChargeAsync(operational,original);
            Assert.False(result.CommitAcknowledged);Assert.Null(result.Status);Assert.Null(result.Permit);Assert.Equal(original.Encode(),result.Original.Encode());
        }
        else if(observer)
        {
            var current=new TrustedRetentionResolutionIdentity(original.Context.Owner,r.GetProperty("principal").GetGuid(),r.GetProperty("deployment").GetGuid(),r.GetProperty("writer").GetGuid());
            var result=await IsolatedRetentionOutcome.InspectOriginalReceiptAsync(operational,current,original,Guid.NewGuid(),new(WriterEnvelopeCodec.OperationWork));
            Assert.False(result.Acknowledged);Assert.Null(result.Request);Assert.Null(result.Status);Assert.Null(result.HistoricalApplicationResult);
            Assert.False(result.ObservationStoredThisCall);Assert.False(result.TransitionEligible);
        }
        else
        {
            var current=new TrustedRetentionResolutionIdentity(original.Context.Owner,r.GetProperty("admin").GetGuid(),r.GetProperty("deployment").GetGuid(),r.GetProperty("writer").GetGuid());
            var intent=RetentionAdminCommittedIntentData.CreateData(original,r.GetProperty("decision").GetGuid(),RetentionAttemptStatus.Committed);
            var result=await IsolatedRetentionAdminApplication.ApplyAsync(operational,current,original,intent,new(WriterEnvelopeCodec.OperationWork));
            Assert.Equal(RetentionAdminApplicationResultKind.UnknownCommit,result.Kind);Assert.Null(result.AcknowledgedStatus);
            Assert.Null(result.HistoricalApplicationResult);Assert.Null(result.AppliedDecisionId);Assert.False(result.TransitionEligible);
        }
        await File.WriteAllTextAsync(Path.Combine(EvidenceDirectory,"transport-result.json"),JsonSerializer.Serialize(new
        {requestSha256=Convert.ToHexString(SHA256.HashData(bytes)),commitAcknowledged=false,reported="UNKNOWN",permitCreated=false,
            financialInvocationStarted=false,automaticRetry=false,utc=DateTimeOffset.UtcNow}));
    }
}

[Collection("TradeCore isolated M06")]
public sealed class IsolatedOperationalAckRestartTests
{
    [Fact]
    public async Task PersistedOperationalCommitSurvivesActualRestartWithoutPermitOrDecisionReapplication()
    {
        var(_,document)=await IsolatedOperationalAckRequest.ReadAsync();using var request=document;var r=request.RootElement;
        var original=RetentionAttemptStart.Decode(Convert.FromBase64String(r.GetProperty("original").GetString()!));
        var current=new TrustedRetentionResolutionIdentity(original.Context.Owner,r.GetProperty("principal").GetGuid(),r.GetProperty("deployment").GetGuid(),r.GetProperty("writer").GetGuid());
        var admin=IsolatedOperationalAckRequest.Mode=="admin-transport-ack-loss";
        if(admin || IsolatedOperationalAckRequest.Mode=="observer-transport-ack-loss")
        {
            await using var db=await BootstrapAsync();await using var query=new NpgsqlCommand("SELECT tc_finance.retention_admin_history_body_v1(@u,@a,@v,@op)::text",db);
            query.Parameters.AddWithValue("u",original.Context.Owner.UserId);query.Parameters.AddWithValue("a",original.Context.Owner.AccountId);
            query.Parameters.AddWithValue("v",original.Context.Owner.VenueAccountId);query.Parameters.AddWithValue("op",original.Context.OriginalOperationId);
            using var history=JsonDocument.Parse((string)(await query.ExecuteScalarAsync())!);
            var actual=IsolatedRetentionAdminApplication.ReadHistoryData(history.RootElement,original);
            Assert.True(actual.Held);
            if(admin){Assert.Equal(RetentionAttemptStatus.Committed,actual.Status);Assert.Equal(r.GetProperty("decision").GetGuid(),actual.DecisionData!.DecisionId);}
            else{Assert.Equal(RetentionAttemptStatus.Unknown,actual.Status);Assert.Null(actual.DecisionData);Assert.Equal(3,actual.Facts.Length);Assert.Equal(RetentionAttemptFactKind.VerifiedReceipt,actual.Facts[2].Kind);}
        }
        await using var operational=await IsolatedPaperTestConnection.OpenAsync(Target("tradecore_financial_test_service"));
        var recovered=await IsolatedRetentionAttempt.ChargeAsync(operational,original);Assert.True(recovered.CommitAcknowledged);
        Assert.Null(recovered.Permit);Assert.Equal(original.Encode(),recovered.Original.Encode());
        var result=await IsolatedRetentionOutcome.ObserveUncertaintyAsync(operational,current,original,Guid.NewGuid(),RetentionUncertainty.CommitAcknowledgementLost);
        Assert.True(result.Acknowledged);Assert.Equal(RetentionAttemptStatus.Unknown,result.Status);Assert.Equal(admin,result.HasHistoricalApplication);
        Assert.False(result.TransitionEligible);
    }
}
