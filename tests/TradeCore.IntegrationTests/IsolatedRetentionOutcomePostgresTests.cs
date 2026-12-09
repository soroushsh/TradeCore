using System.Data;
using System.Text.Json;
using Npgsql;
using TradeCore.Application.FinancialArithmetic.Envelopes;
using TradeCore.Infrastructure.Persistence.G02;
using static TradeCore.IntegrationTests.IsolatedM06Fixture;

namespace TradeCore.IntegrationTests;

[Collection("TradeCore isolated M06")]
public sealed class IsolatedM06ObserverInstallationPostgresTests
{
    [Fact]
    public async Task InstallObserverAndDispatchWithoutLeavingLegacyRuntimeBypass()
    {
        Directory.CreateDirectory(EvidenceDirectory);var sql=G02RetentionAdminObserverSql.Definitions;
        var path=Path.Combine(EvidenceDirectory,"m06-a6-observer.sql");Assert.False(File.Exists(path));await File.WriteAllTextAsync(path,sql);
        await using var db=await BootstrapAsync();await using var tx=await db.BeginTransactionAsync(IsolationLevel.Serializable);
        await using(var role=new NpgsqlCommand("SET LOCAL ROLE tradecore_paper_ledger_owner",db,tx))await role.ExecuteNonQueryAsync();
        await using(var install=new NpgsqlCommand(sql,db,tx))await install.ExecuteNonQueryAsync();
        await using(var grants=new NpgsqlCommand("""
            GRANT EXECUTE ON FUNCTION tc_finance.observe_retention_admin_aware_v1(uuid,uuid,uuid,uuid,bytea,bytea,bytea,bytea),
              tc_finance.retention_attempt_authority_v1(uuid,uuid,uuid),
              tc_finance.resolve_retention_attempt_v1(uuid,uuid,uuid,uuid,bytea,bytea) TO tradecore_financial_test_runtime;
            REVOKE EXECUTE ON FUNCTION tc_finance.observe_retention_attempt_v1(uuid,uuid,uuid,uuid,bytea,bytea,bytea) FROM tradecore_financial_test_runtime;
            """,db,tx))await grants.ExecuteNonQueryAsync();
        await tx.CommitAsync();
        await using var check=new NpgsqlCommand("""
            SELECT NOT has_function_privilege('tradecore_financial_test_service','tc_finance.observe_retention_attempt_v1(uuid,uuid,uuid,uuid,bytea,bytea,bytea)','EXECUTE')
              AND has_function_privilege('tradecore_financial_test_service','tc_finance.observe_retention_admin_aware_v1(uuid,uuid,uuid,uuid,bytea,bytea,bytea,bytea)','EXECUTE')
              AND NOT has_function_privilege('tradecore_financial_test_operator','tc_finance.observe_retention_admin_aware_v1(uuid,uuid,uuid,uuid,bytea,bytea,bytea,bytea)','EXECUTE')
              AND NOT has_function_privilege('public','tc_finance.retention_admin_anchor_matches_v1(uuid,uuid,uuid,uuid,bytea,bytea,bytea)','EXECUTE')
            """,db);
        Assert.True((bool)(await check.ExecuteScalarAsync())!);
    }
}

[Collection("TradeCore isolated M06")]
public sealed class IsolatedRetentionOutcomePostgresTests
{
    private static TrustedRetentionResolutionIdentity Service(OriginalFixture f)=>new(f.Original.Context.Owner,f.Seed.Principal,f.Seed.Deployment,f.Seed.Writer);
    private static async Task<string> Snapshot(OriginalFixture f)
    {
        await using var db=await BootstrapAsync();await using var tx=await db.BeginTransactionAsync(IsolationLevel.Serializable);
        await using var query=f.Seed.Command(db,tx,"SELECT tc_finance.retention_admin_history_body_v1(@u,@a,@v,@op)::text");query.Parameters.AddWithValue("op",f.Original.Context.OriginalOperationId);
        var raw=(string)(await query.ExecuteScalarAsync())!;await tx.RollbackAsync();return raw;
    }
    private static async Task ApplyAdmin(OriginalFixture f)
    {
        await using var admin=await IsolatedPaperTestConnection.OpenAsync(Target("tradecore_financial_test_operator"));
        var intent=RetentionAdminCommittedIntentData.CreateData(f.Original,Guid.NewGuid(),RetentionAttemptStatus.Committed);
        Assert.Equal(RetentionAdminApplicationResultKind.AppliedCommitted,(await IsolatedRetentionAdminApplication.ApplyAsync(admin,f.Current,f.Original,intent,new(WriterEnvelopeCodec.OperationWork))).Kind);
    }
    private static async Task FaultAnchor(OriginalFixture f,bool structurallyBadSeal=false)
    {
        await using var db=await BootstrapAsync();await using var tx=await db.BeginTransactionAsync(IsolationLevel.Serializable);
        var table=structurallyBadSeal?"OperationSeals":"FinancialOperationReceipts";var trigger=structurallyBadSeal?"immutable_T21":"immutable_T19";
        var assignment=structurallyBadSeal?"\"CanonicalWriteSet\"=\"CanonicalWriteSet\"||decode('00','hex'),\"Digest\"=sha256(\"CanonicalWriteSet\"||decode('00','hex'))":"\"ResultBytes\"=\"ResultBytes\"||decode('00','hex')";
        await using var fault=f.Seed.Command(db,tx,$"""
            ALTER TABLE tc_finance."{table}" DISABLE TRIGGER "{trigger}";
            UPDATE tc_finance."{table}" SET {assignment} WHERE "UserId"=@u AND "AccountId"=@a AND "VenueAccountId"=@v AND "OperationId"=@op;
            ALTER TABLE tc_finance."{table}" ENABLE TRIGGER "{trigger}";
            """);fault.Parameters.AddWithValue("op",f.Original.Context.OriginalOperationId);await fault.ExecuteNonQueryAsync();await tx.CommitAsync();
    }
    private static RetentionStoredObservation Old(OriginalFixture f,string raw)
    {
        using var doc=JsonDocument.Parse(raw);var history=IsolatedRetentionAdminApplication.ReadHistoryData(doc.RootElement,f.Original);
        return RetentionOutcomeRecordCodec.Decode(f.Original,history.At(1)!.Evidence.ToArray());
    }

    [Fact]
    public async Task NewMatchingLiveReceiptIsExplicitlyNotStoredAfterDecision()
    {
        var f=await OriginalAsync();await ApplyAdmin(f);var before=await Snapshot(f);
        await using var service=await IsolatedPaperTestConnection.OpenAsync(Target("tradecore_financial_test_service"));
        var result=await IsolatedRetentionOutcome.InspectOriginalReceiptAsync(service,Service(f),f.Original,Guid.NewGuid(),new(WriterEnvelopeCodec.OperationWork));
        Assert.True(result.Acknowledged);Assert.Equal("NotStoredAfterDecision",result.Request);Assert.Equal("CommittedHeld",result.CurrentDisposition);
        Assert.False(result.ObservationStoredThisCall);Assert.Equal(before,await Snapshot(f));
    }

    [Theory]
    [InlineData(false)]
    [InlineData(true)]
    public async Task OldObservationIsDistinctFromChangedBytesUnderItsId(bool conflict)
    {
        var f=await OriginalAsync();await ApplyAdmin(f);var before=await Snapshot(f);var old=Old(f,before);
        await using var service=await IsolatedPaperTestConnection.OpenAsync(Target("tradecore_financial_test_service"));
        var result=await IsolatedRetentionOutcome.ObserveUncertaintyAsync(service,Service(f),f.Original,old.ObservationId,conflict?RetentionUncertainty.Restart:old.Reason);
        Assert.Equal(conflict?"ObservationConflict":"OldObservation",result.Request);Assert.Equal("CommittedHeld",result.CurrentDisposition);
        Assert.False(result.ObservationStoredThisCall);Assert.Equal(before,await Snapshot(f));
    }

    [Fact]
    public async Task FreshTrustedUncertaintyInvalidatesAndFreshPositiveReceiptNeverRestoresCommitted()
    {
        var f=await OriginalAsync();await ApplyAdmin(f);
        await using var service=await IsolatedPaperTestConnection.OpenAsync(Target("tradecore_financial_test_service"));
        var uncertainty=await IsolatedRetentionOutcome.ObserveUncertaintyAsync(service,Service(f),f.Original,Guid.NewGuid(),RetentionUncertainty.Restart);
        Assert.Equal("NewInvalidatingObservation",uncertainty.Request);Assert.Equal("UnknownHeld",uncertainty.CurrentDisposition);var after=await Snapshot(f);
        var matching=await IsolatedRetentionOutcome.InspectOriginalReceiptAsync(service,Service(f),f.Original,Guid.NewGuid(),new(WriterEnvelopeCodec.OperationWork));
        Assert.Equal("NotStoredAfterDecision",matching.Request);Assert.Equal("UnknownHeld",matching.CurrentDisposition);Assert.Equal(after,await Snapshot(f));
    }

    [Theory]
    [InlineData("old")]
    [InlineData("conflict")]
    [InlineData("malformed")]
    public async Task IndependentCurrentAnchorInvalidationPrecedesEarlyObservationReturns(string variant)
    {
        var f=await OriginalAsync();await ApplyAdmin(f);var old=Old(f,await Snapshot(f));await FaultAnchor(f);
        await using var service=await IsolatedPaperTestConnection.OpenAsync(Target("tradecore_financial_test_service"));
        if(variant=="malformed")
        {
            await using var tx=await service.BeginSerializableAsync();
            await using var query=f.Seed.Command(service.Connection,tx,"SELECT tc_finance.observe_retention_admin_aware_v1(@u,@a,@v,@op,@e0,@start,@command,@e)::text");
            query.Parameters.AddWithValue("op",f.Original.Context.OriginalOperationId);query.Parameters.AddWithValue("e0",f.Original.Envelope.ToArray());query.Parameters.AddWithValue("start",f.Original.Encode());query.Parameters.AddWithValue("command",f.Original.Command.ToArray());query.Parameters.AddWithValue("e",new byte[]{1,2,3});
            using var result=JsonDocument.Parse((string)(await query.ExecuteScalarAsync())!);
            Assert.Equal("MalformedObservation",result.RootElement.GetProperty("request").GetString());Assert.Equal(4,result.RootElement.GetProperty("history").GetProperty("status").GetInt32());await tx.CommitAsync();
        }
        else
        {
            var result=await IsolatedRetentionOutcome.ObserveUncertaintyAsync(service,Service(f),f.Original,old.ObservationId,variant=="conflict"?RetentionUncertainty.Restart:old.Reason);
            Assert.Equal(variant=="conflict"?"ObservationConflict":"OldObservation",result.Request);Assert.Equal("UnknownHeld",result.CurrentDisposition);
        }
        using var doc=JsonDocument.Parse(await Snapshot(f));var history=IsolatedRetentionAdminApplication.ReadHistoryData(doc.RootElement,f.Original);
        Assert.Equal(RetentionAttemptStatus.Unknown,history.Status);Assert.True(history.HasSafety);Assert.True(history.Held);Assert.NotNull(history.DecisionData);
    }

    [Fact]
    public async Task FailedFullLiveProofCaptureBecomesTrustedUncertaintyWithoutLosingSafety()
    {
        var f=await OriginalAsync();await ApplyAdmin(f);await FaultAnchor(f,true);
        await using var service=await IsolatedPaperTestConnection.OpenAsync(Target("tradecore_financial_test_service"));
        var result=await IsolatedRetentionOutcome.InspectOriginalReceiptAsync(service,Service(f),f.Original,Guid.NewGuid(),new(WriterEnvelopeCodec.OperationWork));
        Assert.True(result.Acknowledged);Assert.Equal("NewInvalidatingObservation",result.Request);Assert.Equal("UnknownHeld",result.CurrentDisposition);
        using var doc=JsonDocument.Parse(await Snapshot(f));Assert.True(IsolatedRetentionAdminApplication.ReadHistoryData(doc.RootElement,f.Original).HasSafety);
    }

    [Theory]
    [InlineData(false)]
    [InlineData(true)]
    public async Task UnknownOrAppliedOriginalCannotDispatchAnotherFinancialReceipt(bool applied)
    {
        var f=await OriginalAsync();if(applied)await ApplyAdmin(f);var before=await Snapshot(f);
        await using var db=await BootstrapAsync();await using var tx=await db.BeginTransactionAsync(IsolationLevel.Serializable);
        await using(var account=f.Seed.Command(db,tx,"SELECT 1 FROM tc_finance.\"AccountAuthorityHeads\" WHERE \"AccountId\"=@a FOR UPDATE"))await account.ExecuteScalarAsync();
        await using var dispatch=f.Seed.Command(db,tx,"INSERT INTO tc_finance.\"FinancialOperationReceipts\" SELECT * FROM tc_finance.\"FinancialOperationReceipts\" WHERE \"UserId\"=@u AND \"AccountId\"=@a AND \"VenueAccountId\"=@v AND \"OperationId\"=@op");dispatch.Parameters.AddWithValue("op",f.Original.Context.OriginalOperationId);
        Assert.Equal("TC006",(await Assert.ThrowsAsync<PostgresException>(()=>dispatch.ExecuteNonQueryAsync())).SqlState);await tx.RollbackAsync();Assert.Equal(before,await Snapshot(f));
    }
}
