using System.Data;
using System.Text.Json;
using Npgsql;
using TradeCore.Application.FinancialArithmetic.Envelopes;
using TradeCore.Infrastructure.Persistence.G02;
using static TradeCore.IntegrationTests.IsolatedM06Fixture;

namespace TradeCore.IntegrationTests;

[Collection("TradeCore isolated M06")]
public sealed class IsolatedM06InstallationPostgresTests
{
    [Fact]
    public Task InstallExactComposedM06SqlInVerifiedIsolatedCluster()=>InstallAsync();
}

[Collection("TradeCore isolated M06")]
public sealed class IsolatedRetentionAdminApplicationPostgresTests
{
    private static RetentionAdminCommittedIntentData Intent(OriginalFixture f,Guid? decision=null)
        =>RetentionAdminCommittedIntentData.CreateData(f.Original,decision??Guid.NewGuid(),RetentionAttemptStatus.Committed);
    private static async Task<RetentionAdminApplicationResult> Apply(OriginalFixture f,RetentionAdminCommittedIntentData intent,
        TrustedRetentionResolutionIdentity? current=null,string login="tradecore_financial_test_operator")
    {
        await using var db=await IsolatedPaperTestConnection.OpenAsync(Target(login));
        return await IsolatedRetentionAdminApplication.ApplyAsync(db,current??f.Current,f.Original,intent,new(WriterEnvelopeCodec.OperationWork));
    }
    private static async Task<string> Snapshot(OriginalFixture f)
    {
        await using var db=await BootstrapAsync();
        await using var tx=await db.BeginTransactionAsync(IsolationLevel.Serializable);
        await using var query=f.Seed.Command(db,tx,"SELECT tc_finance.retention_admin_history_body_v1(@u,@a,@v,@op)::text");
        query.Parameters.AddWithValue("op",f.Original.Context.OriginalOperationId);var raw=(string)(await query.ExecuteScalarAsync())!;
        await tx.RollbackAsync();return raw;
    }

    [Fact]
    public async Task AuthenticatedFirstApplicationCommitsOneImmutableAuditAndExactReplayDoesNotRenewOriginal()
    {
        var f=await OriginalAsync();var intent=Intent(f);var original=f.Original.Encode();
        var applied=await Apply(f,intent);
        Assert.Equal(RetentionAdminApplicationResultKind.AppliedCommitted,applied.Kind);Assert.Equal(RetentionAttemptStatus.Committed,applied.AcknowledgedStatus);
        var after=await Snapshot(f);using var doc=JsonDocument.Parse(after);
        var history=IsolatedRetentionAdminApplication.ReadHistoryData(doc.RootElement,f.Original);
        Assert.Equal(3,history.Facts.Length);Assert.True(history.Held);Assert.Equal(intent.DecisionId,history.DecisionData!.DecisionId);
        var replay=await Apply(f,intent);
        Assert.Equal(RetentionAdminApplicationResultKind.ExactDecisionReplay,replay.Kind);Assert.Equal(RetentionAttemptStatus.Committed,replay.AcknowledgedStatus);
        Assert.Equal(after,await Snapshot(f));Assert.Equal(original,f.Original.Encode());
    }

    [Fact]
    public async Task DifferentDecisionCannotReplaceSuccessfulImmutableApplication()
    {
        var f=await OriginalAsync();var first=Intent(f);Assert.Equal(RetentionAdminApplicationResultKind.AppliedCommitted,(await Apply(f,first)).Kind);
        var before=await Snapshot(f);var conflict=await Apply(f,Intent(f));
        Assert.Equal(RetentionAdminApplicationResultKind.DecisionConflict,conflict.Kind);Assert.Equal(before,await Snapshot(f));
        Assert.Equal(first.DecisionId,conflict.DecisionId); // Historical result belongs to O, never the rejected request.
    }

    [Theory]
    [InlineData("missing-receipt")]
    [InlineData("wrong-expected-admin")]
    [InlineData("service-caller")]
    [InlineData("revoked-admin")]
    public async Task DeniedApplicationCannotWriteAuditOrChangeUnknownHold(string fault)
    {
        var f=await OriginalAsync(fault!="missing-receipt");var before=await Snapshot(f);
        if(fault=="revoked-admin")
        {
            await using var db=await BootstrapAsync();await using var tx=await db.BeginTransactionAsync(IsolationLevel.Serializable);
            await using var revoke=f.Seed.Command(db,tx,"UPDATE tc_finance.\"AuthorizationAuthorityHeads\" SET \"Status\"=2 WHERE \"PrincipalId\"=@admin AND \"AccountId\"=@a");
            revoke.Parameters.AddWithValue("admin",f.Admin);Assert.Equal(1,await revoke.ExecuteNonQueryAsync());await tx.CommitAsync();
        }
        var error=await Record.ExceptionAsync(()=>Apply(f,Intent(f),fault=="wrong-expected-admin"?f.Current with{Principal=Guid.NewGuid()}:null,
            fault=="service-caller"?"tradecore_financial_test_service":"tradecore_financial_test_operator"));
        Assert.NotNull(error);Assert.True(error is InvalidOperationException or PostgresException);Assert.Equal(before,await Snapshot(f));
    }

    [Fact]
    public async Task RuntimeOperatorCannotDirectlyChangeControlOrInsertFacts()
    {
        var f=await OriginalAsync();var before=await Snapshot(f);
        await using var db=await IsolatedPaperTestConnection.OpenAsync(Target("tradecore_financial_test_operator"));
        await using var tx=await db.BeginSerializableAsync();
        await using var update=f.Seed.Command(db.Connection,tx,"UPDATE tc_finance.\"OperationControls\" SET \"Status\"=2 WHERE \"AccountId\"=@a");
        Assert.Equal("42501",(await Assert.ThrowsAsync<PostgresException>(()=>update.ExecuteNonQueryAsync())).SqlState);
        await tx.RollbackAsync();Assert.Equal(before,await Snapshot(f));
    }

    [Theory]
    [InlineData(false)]
    [InlineData(true)]
    public async Task AnchorFaultInvalidatesBeforeExactReplayOrConflictAndCannotRestoreCommitted(bool conflict)
    {
        var f=await OriginalAsync();var first=Intent(f);Assert.Equal(RetentionAdminApplicationResultKind.AppliedCommitted,(await Apply(f,first)).Kind);
        var accepted=await Snapshot(f);
        // Explicit owner-authorized corruption of this fixture's original only.
        // Trigger disable/re-enable are transactional; other identities untouched.
        await using(var db=await BootstrapAsync())
        {
            await using var tx=await db.BeginTransactionAsync(IsolationLevel.Serializable);
            await using var inject=f.Seed.Command(db,tx,"""
                ALTER TABLE tc_finance."FinancialOperationReceipts" DISABLE TRIGGER "immutable_T19";
                UPDATE tc_finance."FinancialOperationReceipts" SET "ResultBytes"="ResultBytes"||decode('00','hex')
                  WHERE "UserId"=@u AND "AccountId"=@a AND "VenueAccountId"=@v AND "OperationId"=@op;
                ALTER TABLE tc_finance."FinancialOperationReceipts" ENABLE TRIGGER "immutable_T19";
                """);
            inject.Parameters.AddWithValue("op",f.Original.Context.OriginalOperationId);await inject.ExecuteNonQueryAsync();await tx.CommitAsync();
        }
        var result=await Apply(f,conflict?Intent(f):first);
        Assert.Equal(conflict?RetentionAdminApplicationResultKind.DecisionConflict:RetentionAdminApplicationResultKind.ExactDecisionReplay,result.Kind);
        Assert.Equal(RetentionAttemptStatus.Unknown,result.AcknowledgedStatus);
        var invalidated=await Snapshot(f);using var json=JsonDocument.Parse(invalidated);
        var history=IsolatedRetentionAdminApplication.ReadHistoryData(json.RootElement,f.Original);
        Assert.True(history.Held);Assert.True(history.HasSafety);Assert.Equal(4,history.Facts.Length);Assert.Equal(first.DecisionId,history.DecisionData!.DecisionId);
        Assert.Equal(RetentionAttemptStatus.Unknown,(await Apply(f,first)).AcknowledgedStatus);Assert.Equal(invalidated,await Snapshot(f));
        using var prior=JsonDocument.Parse(accepted);
        Assert.Equal(IsolatedRetentionAdminApplication.ReadHistoryData(prior.RootElement,f.Original).DecisionData!.Encode(),history.DecisionData.Encode());
    }

    [Theory]
    [InlineData("drained")]
    [InlineData("released-child")]
    [InlineData("rolled-back-child")]
    [InlineData("parent-event-restored")]
    [InlineData("missing-O")]
    public async Task ActualEngineFirstAuditObligationsSurviveEarlyFiringAndSavepoints(string scenario)
    {
        var f=await OriginalAsync();var intent=Intent(f);byte[] audit;
        await using(var admin=await IsolatedPaperTestConnection.OpenAsync(Target("tradecore_financial_test_operator")))
        {
            await using var tx=await admin.BeginSerializableAsync();
            await using var proof=f.Seed.Command(admin.Connection,tx,"SELECT tc_finance.retention_admin_application_receipt_v1(@u,@a,@v,@rid,@envelope,@command,@start,@attempt,@decision)::text");
            proof.Parameters["envelope"].Value=f.Original.Envelope.ToArray();proof.Parameters.AddWithValue("command",f.Original.Command.ToArray());
            proof.Parameters.AddWithValue("start",f.Original.Encode());proof.Parameters.AddWithValue("attempt",f.Original.AttemptId);proof.Parameters.AddWithValue("decision",intent.DecisionId);
            audit=RetentionAdminApplicationEvidence.AssessProjectionData((string)(await proof.ExecuteScalarAsync())!,f.Current,f.Original,intent,new(WriterEnvelopeCodec.OperationWork)).EncodeCandidateAuditData();
            await tx.RollbackAsync();
        }
        var before=await Snapshot(f);
        // Privileged owner negative fixture tests only transaction integrity.
        // These direct writes are never counted as authenticated application.
        await using var db=await BootstrapAsync();await using var transaction=await db.BeginTransactionAsync(IsolationLevel.Serializable);
        await using(var locks=f.Seed.Command(db,transaction,"SELECT 1 FROM tc_finance.\"AccountAuthorityHeads\" WHERE \"AccountId\"=@a FOR UPDATE"))await locks.ExecuteScalarAsync();
        var update="UPDATE tc_finance.\"OperationControls\" SET \"Status\"=2 WHERE \"AccountId\"=@a AND \"OperationId\"=@op;";
        var insert="""
            INSERT INTO tc_finance."OperationAttemptFacts"("UserId","AccountId","VenueAccountId","OperationId","AttemptNumber","FactOrdinal","AttemptToken","Kind","Evidence","ObservedUtc")
              VALUES(@u,@a,@v,@op,1,10,@attempt,8,@audit,clock_timestamp());
            """;
        string sql=scenario switch
        {
            "missing-O"=>update,
            "parent-event-restored"=>update+"SAVEPOINT child;"+insert+"SET CONSTRAINTS ALL IMMEDIATE; ROLLBACK TO SAVEPOINT child;",
            "rolled-back-child"=>"SAVEPOINT child;"+update+insert+"SET CONSTRAINTS ALL IMMEDIATE; ROLLBACK TO SAVEPOINT child;",
            "released-child"=>"SAVEPOINT child;"+update+insert+"SET CONSTRAINTS ALL IMMEDIATE; RELEASE SAVEPOINT child;",
            _=>update+insert+"SET CONSTRAINTS ALL IMMEDIATE; SET CONSTRAINTS ALL IMMEDIATE;"
        };
        await using(var mutate=f.Seed.Command(db,transaction,sql))
        {
            mutate.Parameters.AddWithValue("op",f.Original.Context.OriginalOperationId);mutate.Parameters.AddWithValue("attempt",f.Original.AttemptId);mutate.Parameters.AddWithValue("audit",audit);
            await mutate.ExecuteNonQueryAsync();
        }
        if(scenario=="rolled-back-child")await transaction.CommitAsync();
        else if(scenario is "missing-O" or "parent-event-restored")
            Assert.Equal("TC006",(await Assert.ThrowsAsync<PostgresException>(()=>transaction.CommitAsync())).SqlState);
        else
        {
            await using var invalidate=f.Seed.Command(db,transaction,"UPDATE tc_finance.\"OperationControls\" SET \"Status\"=4 WHERE \"AccountId\"=@a AND \"OperationId\"=@op");
            invalidate.Parameters.AddWithValue("op",f.Original.Context.OriginalOperationId);
            Assert.Equal("TC006",(await Assert.ThrowsAsync<PostgresException>(()=>invalidate.ExecuteNonQueryAsync())).SqlState);
            await transaction.RollbackAsync();
        }
        Assert.Equal(before,await Snapshot(f));
    }

    [Fact]
    public async Task SaturatedSafetyAndAuditRemainImmutableThroughInvalidation()
    {
        var f=await OriginalAsync();var intent=Intent(f);
        await using(var service=await IsolatedPaperTestConnection.OpenAsync(Target("tradecore_financial_test_service")))
        {
            for(var i=0;i<8;i++)
            {
                await using var tx=await service.BeginSerializableAsync();
                await using var observe=f.Seed.Command(service.Connection,tx,"SELECT tc_finance.observe_retention_admin_aware_v1(@u,@a,@v,@op,@e0,@start,@command,@e)::text");
                observe.Parameters.AddWithValue("op",f.Original.Context.OriginalOperationId);observe.Parameters.AddWithValue("start",f.Original.Encode());observe.Parameters.AddWithValue("command",f.Original.Command.ToArray());
                observe.Parameters.AddWithValue("e0",f.Original.Envelope.ToArray());
                observe.Parameters.AddWithValue("e",RetentionOutcomeEvidence.Uncertain(f.Original,Guid.NewGuid(),RetentionUncertainty.Restart).Encode());
                using var observed=JsonDocument.Parse((string)(await observe.ExecuteScalarAsync())!);
                Assert.Equal(4,observed.RootElement.GetProperty("history").GetProperty("status").GetInt32());await tx.CommitAsync();
            }
        }
        Assert.Equal(RetentionAdminApplicationResultKind.AppliedCommitted,(await Apply(f,intent)).Kind);
        using var root=JsonDocument.Parse(await Snapshot(f));var history=IsolatedRetentionAdminApplication.ReadHistoryData(root.RootElement,f.Original);
        Assert.Equal(11,history.Facts.Length);Assert.Equal(8,history.OrdinaryCount);Assert.True(history.HasSafety);
        var before=await Snapshot(f);Assert.Equal(RetentionAdminApplicationResultKind.ExactDecisionReplay,(await Apply(f,intent)).Kind);Assert.Equal(before,await Snapshot(f));
        await using(var db=await BootstrapAsync())
        {
            await using var tx=await db.BeginTransactionAsync(IsolationLevel.Serializable);
            await using var invalidate=f.Seed.Command(db,tx,"SELECT tc_finance.retention_admin_invalidate_v1(@u,@a,@v,@op,@start,@attempt)");
            invalidate.Parameters.AddWithValue("op",f.Original.Context.OriginalOperationId);invalidate.Parameters.AddWithValue("start",f.Original.Encode());invalidate.Parameters.AddWithValue("attempt",f.Original.AttemptId);
            await invalidate.ExecuteNonQueryAsync();await tx.CommitAsync();
        }
        var result=await Apply(f,intent);Assert.Equal("AppliedCommitted",result.HistoricalApplicationResult);Assert.Equal("UnknownHeld",result.CurrentDisposition);
        Assert.True(result.Replay);Assert.False(result.TransitionEligible);
        using var after=JsonDocument.Parse(await Snapshot(f));var invalidated=IsolatedRetentionAdminApplication.ReadHistoryData(after.RootElement,f.Original);
        Assert.Equal(11,invalidated.Facts.Length);Assert.Equal(history.Facts.Select(x=>Convert.ToHexString(x.Evidence.ToArray())),invalidated.Facts.Select(x=>Convert.ToHexString(x.Evidence.ToArray())));
    }
}
