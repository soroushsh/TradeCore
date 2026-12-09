using System.Data;
using System.Text.Json;
using Npgsql;
using TradeCore.Application.FinancialArithmetic.Envelopes;
using TradeCore.Infrastructure.Persistence.G02;
using static TradeCore.IntegrationTests.IsolatedM06Fixture;

namespace TradeCore.IntegrationTests;

[Collection("TradeCore isolated M06")]
public sealed class IsolatedM06DispatchInstallationPostgresTests
{
    [Fact]
    public async Task InstallProtectedOriginalDispatchPrerequisiteOnlyForRuntimeCapability()
    {
        Directory.CreateDirectory(EvidenceDirectory);var sql=G02IsolatedRetentionDispatchSql.Definition;
        var path=Path.Combine(EvidenceDirectory,"m06-a7-original-dispatch.sql");Assert.False(File.Exists(path));await File.WriteAllTextAsync(path,sql);
        await using var db=await BootstrapAsync();await using var tx=await db.BeginTransactionAsync(IsolationLevel.Serializable);
        await using(var role=new NpgsqlCommand("SET LOCAL ROLE tradecore_paper_ledger_owner",db,tx))await role.ExecuteNonQueryAsync();
        await using(var install=new NpgsqlCommand(sql,db,tx))await install.ExecuteNonQueryAsync();
        await using(var grant=new NpgsqlCommand("GRANT EXECUTE ON FUNCTION tc_finance.retention_require_original_dispatch_v1(uuid,uuid,uuid,uuid,bytea,bytea,uuid) TO tradecore_financial_test_runtime",db,tx))await grant.ExecuteNonQueryAsync();
        await tx.CommitAsync();
    }
}

[Collection("TradeCore isolated M06")]
public sealed class IsolatedRetentionAttemptPostgresTests
{
    private static async Task<int> ReceiptCount(NewAttemptInput f)
    {
        await using var db=await BootstrapAsync();await using var tx=await db.BeginTransactionAsync(IsolationLevel.Serializable);
        await using var query=f.Seed.Command(db,tx,"SELECT count(*)::integer FROM tc_finance.\"FinancialOperationReceipts\" WHERE \"UserId\"=@u AND \"AccountId\"=@a AND \"VenueAccountId\"=@v AND \"OperationId\"=@op");query.Parameters.AddWithValue("op",f.Original.Context.OriginalOperationId);
        var count=(int)(await query.ExecuteScalarAsync())!;await tx.RollbackAsync();return count;
    }
    [Fact]
    public async Task AcknowledgedChargeMintsOneInvocationAndStoredOriginalNeverMintsAnother()
    {
        var f=await NewAttemptAsync();var before=f.Original.Encode();
        await using var operational=await IsolatedPaperTestConnection.OpenAsync(Target("tradecore_financial_test_service"));
        var charge=await IsolatedRetentionAttempt.ChargeAsync(operational,f.Original);
        Assert.True(charge.CommitAcknowledged);Assert.Equal(RetentionAttemptStatus.Charged,charge.Status);Assert.NotNull(charge.Permit);
        await using var permit=charge.Permit!;
        var restored=RetentionAttemptStart.Decode(f.Original.Encode());
        var replay=await IsolatedRetentionAttempt.ChargeAsync(operational,restored);
        Assert.True(replay.CommitAcknowledged);Assert.Null(replay.Permit);Assert.Equal(before,replay.Original.Encode());Assert.Equal(0,await ReceiptCount(f));
        Assert.Equal(RetentionAttemptStatus.Unknown,(await IsolatedRetentionOutcome.ObserveUncertaintyAsync(operational,f.Current,f.Original,Guid.NewGuid(),RetentionUncertainty.InfrastructureFailure)).Status);
    }

    [Fact]
    public async Task ActualStagingIsProvisionalUntilExplicitCallerCommitAndReceiptInspection()
    {
        var f=await NewAttemptAsync();await using var operational=await IsolatedPaperTestConnection.OpenAsync(Target("tradecore_financial_test_service"));
        var charge=await IsolatedRetentionAttempt.ChargeAsync(operational,f.Original);Assert.NotNull(charge.Permit);await using var permit=charge.Permit!;
        await using var financial=await IsolatedPaperTestConnection.OpenAsync(Target("tradecore_financial_test_service"));
        Assert.IsType<RetainStageResult.Staged>(await permit.StageAsync(financial));Assert.Equal(0,await ReceiptCount(f));
        Assert.True(await permit.CommitFinancialAsync());Assert.Equal(1,await ReceiptCount(f));
        await Assert.ThrowsAsync<InvalidOperationException>(()=>IsolatedRetentionOutcome.ObserveWholeRollbackAsync(operational,f.Current,permit,Guid.NewGuid()));
        var result=await IsolatedRetentionOutcome.InspectOriginalReceiptAsync(operational,f.Current,f.Original,Guid.NewGuid(),new(WriterEnvelopeCodec.OperationWork));
        Assert.True(result.Acknowledged);Assert.Equal(RetentionAttemptStatus.Committed,result.Status);Assert.False(result.HasHistoricalApplication);
        Assert.Null((await IsolatedRetentionAttempt.ChargeAsync(operational,f.Original)).Permit);
        await Assert.ThrowsAsync<InvalidOperationException>(()=>permit.StageAsync(financial));
    }

    [Fact]
    public async Task GenuineCompleteFinancialRollbackAcknowledgementAloneCanProduceOrdinaryAborted()
    {
        var f=await NewAttemptAsync();await using var operational=await IsolatedPaperTestConnection.OpenAsync(Target("tradecore_financial_test_service"));
        var charge=await IsolatedRetentionAttempt.ChargeAsync(operational,f.Original);Assert.NotNull(charge.Permit);await using var permit=charge.Permit!;
        await using var financial=await IsolatedPaperTestConnection.OpenAsync(Target("tradecore_financial_test_service"));
        Assert.IsType<RetainStageResult.Staged>(await permit.StageAsync(financial));
        var result=await IsolatedRetentionOutcome.ObserveWholeRollbackAsync(operational,f.Current,permit,Guid.NewGuid());
        Assert.True(result.Acknowledged);Assert.Equal(RetentionAttemptStatus.Aborted,result.Status);Assert.Equal(0,await ReceiptCount(f));
        Assert.Null((await IsolatedRetentionAttempt.ChargeAsync(operational,f.Original)).Permit);
        await Assert.ThrowsAsync<InvalidOperationException>(()=>permit.CommitFinancialAsync());
    }

    [Fact]
    public async Task ConcurrentInvocationAttemptsConsumeOnlyOneOriginal()
    {
        var f=await NewAttemptAsync();await using var operational=await IsolatedPaperTestConnection.OpenAsync(Target("tradecore_financial_test_service"));
        var charge=await IsolatedRetentionAttempt.ChargeAsync(operational,f.Original);Assert.NotNull(charge.Permit);await using var permit=charge.Permit!;
        await using var first=await IsolatedPaperTestConnection.OpenAsync(Target("tradecore_financial_test_service"));await using var second=await IsolatedPaperTestConnection.OpenAsync(Target("tradecore_financial_test_service"));
        var release=new TaskCompletionSource<bool>(TaskCreationOptions.RunContinuationsAsynchronously);
        async Task<Exception?> Invoke(IsolatedPaperTestConnection connection)
        {await release.Task.ConfigureAwait(false);return await Record.ExceptionAsync(()=>permit.StageAsync(connection));}
        var firstAttempt=Invoke(first);var secondAttempt=Invoke(second);release.SetResult(true);
        var attempts=await Task.WhenAll(firstAttempt,secondAttempt);
        Assert.Equal(1,attempts.Count(x=>x is null));Assert.IsType<InvalidOperationException>(Assert.Single(attempts,x=>x is not null));
        var outcome=await IsolatedRetentionOutcome.ObserveWholeRollbackAsync(operational,f.Current,permit,Guid.NewGuid());
        Assert.Equal(RetentionAttemptStatus.Aborted,outcome.Status);Assert.Equal(0,await ReceiptCount(f));
    }

    [Fact]
    public async Task CommitAndWholeRollbackCompeteForOneAtomicCompletionSlot()
    {
        var f=await NewAttemptAsync();await using var operational=await IsolatedPaperTestConnection.OpenAsync(Target("tradecore_financial_test_service"));
        var charge=await IsolatedRetentionAttempt.ChargeAsync(operational,f.Original);Assert.NotNull(charge.Permit);await using var permit=charge.Permit!;
        await using var financial=await IsolatedPaperTestConnection.OpenAsync(Target("tradecore_financial_test_service"));Assert.IsType<RetainStageResult.Staged>(await permit.StageAsync(financial));
        var release=new TaskCompletionSource<bool>(TaskCreationOptions.RunContinuationsAsynchronously);
        async Task<Exception?> Commit(){await release.Task.ConfigureAwait(false);return await Record.ExceptionAsync(async()=>Assert.True(await permit.CommitFinancialAsync()));}
        async Task<Exception?> Rollback(){await release.Task.ConfigureAwait(false);return await Record.ExceptionAsync(async()=>Assert.Equal(RetentionAttemptStatus.Aborted,(await IsolatedRetentionOutcome.ObserveWholeRollbackAsync(operational,f.Current,permit,Guid.NewGuid())).Status));}
        var commit=Commit();var rollback=Rollback();release.SetResult(true);
        var outcomes=await Task.WhenAll(commit,rollback);Assert.Equal(1,outcomes.Count(x=>x is null));Assert.IsType<InvalidOperationException>(Assert.Single(outcomes,x=>x is not null));
        Assert.Equal(outcomes[0] is null?1:0,await ReceiptCount(f));
        if(outcomes[0] is null)Assert.Equal(RetentionAttemptStatus.Committed,(await IsolatedRetentionOutcome.InspectOriginalReceiptAsync(operational,f.Current,f.Original,Guid.NewGuid(),new(WriterEnvelopeCodec.OperationWork))).Status);
    }

    [Fact]
    public async Task CancelledInvocationCannotBeReusedOrClaimRollbackWithoutValidatedDispatch()
    {
        var f=await NewAttemptAsync();await using var operational=await IsolatedPaperTestConnection.OpenAsync(Target("tradecore_financial_test_service"));
        var charge=await IsolatedRetentionAttempt.ChargeAsync(operational,f.Original);Assert.NotNull(charge.Permit);await using var permit=charge.Permit!;
        await using var financial=await IsolatedPaperTestConnection.OpenAsync(Target("tradecore_financial_test_service"));using var cancelled=new CancellationTokenSource();cancelled.Cancel();
        await Assert.ThrowsAnyAsync<OperationCanceledException>(()=>permit.StageAsync(financial,cancelled.Token));
        await Assert.ThrowsAsync<InvalidOperationException>(()=>permit.StageAsync(financial));
        await Assert.ThrowsAsync<InvalidOperationException>(()=>IsolatedRetentionOutcome.ObserveWholeRollbackAsync(operational,f.Current,permit,Guid.NewGuid()));
        Assert.Equal(0,await ReceiptCount(f));Assert.Null((await IsolatedRetentionAttempt.ChargeAsync(operational,f.Original)).Permit);
        Assert.Equal(RetentionAttemptStatus.Unknown,(await IsolatedRetentionOutcome.ObserveUncertaintyAsync(operational,f.Current,f.Original,Guid.NewGuid(),RetentionUncertainty.InfrastructureFailure)).Status);
    }

    [Fact]
    public async Task ConcurrentOperationalChargesNeverCreateTwoInvocationsOrAutomaticallyRetry()
    {
        var f=await NewAttemptAsync();await using var first=await IsolatedPaperTestConnection.OpenAsync(Target("tradecore_financial_test_service"));
        await using var second=await IsolatedPaperTestConnection.OpenAsync(Target("tradecore_financial_test_service"));
        var release=new TaskCompletionSource<bool>(TaskCreationOptions.RunContinuationsAsynchronously);
        async Task<(IsolatedRetentionAttempt.ChargeResult? Result,Exception? Error)> Charge(IsolatedPaperTestConnection connection)
        {
            await release.Task.ConfigureAwait(false);
            try{return(await IsolatedRetentionAttempt.ChargeAsync(connection,f.Original),null);}
            catch(Exception error){return(null,error);}
        }
        var a=Charge(first);var b=Charge(second);release.SetResult(true);var results=await Task.WhenAll(a,b);
        var invocations=results.Where(x=>x.Result?.Permit is not null).Select(x=>x.Result!.Permit!).ToArray();Assert.Single(invocations);
        foreach(var result in results)
            if(result.Error is not null)Assert.Contains(Assert.IsType<PostgresException>(result.Error).SqlState,new[]{"40001","23505"});
            else Assert.True(result.Result!.CommitAcknowledged);
        await invocations[0].DisposeAsync();Assert.Equal(0,await ReceiptCount(f));
        Assert.Null((await IsolatedRetentionAttempt.ChargeAsync(first,f.Original)).Permit);
        Assert.Equal(RetentionAttemptStatus.Unknown,(await IsolatedRetentionOutcome.ObserveUncertaintyAsync(first,f.Current,f.Original,Guid.NewGuid(),RetentionUncertainty.InfrastructureFailure)).Status);
    }

    [Fact]
    public async Task DisposalWaitsForActiveInvocationAndCannotRaceItsPrivateTransaction()
    {
        var f=await NewAttemptAsync();await using var operational=await IsolatedPaperTestConnection.OpenAsync(Target("tradecore_financial_test_service"));
        var charge=await IsolatedRetentionAttempt.ChargeAsync(operational,f.Original);await using var permit=Assert.IsType<IsolatedRetentionAttempt.OneUsePermit>(charge.Permit);
        await using var financial=await IsolatedPaperTestConnection.OpenAsync(Target("tradecore_financial_test_service"));
        await using var db=await BootstrapAsync();await using var blocker=await db.BeginTransactionAsync(IsolationLevel.Serializable);
        await using(var locked=f.Seed.Command(db,blocker,"SELECT 1 FROM tc_finance.\"AccountAuthorityHeads\" WHERE \"UserId\"=@u AND \"AccountId\"=@a AND \"VenueAccountId\"=@v FOR UPDATE"))
            Assert.NotNull(await locked.ExecuteScalarAsync());
        var stage=permit.StageAsync(financial);Task? disposal=null;Exception? stageError=null;Exception? disposalError=null;
        try
        {
            var waiting=false;var timeout=DateTime.UtcNow.AddSeconds(5);
            while(DateTime.UtcNow<timeout && !stage.IsCompleted)
            {
                await using var wait=new NpgsqlCommand("SELECT pg_stat_clear_snapshot(); SELECT wait_event_type='Lock' FROM pg_stat_activity WHERE pid=@pid",db,blocker);
                wait.Parameters.AddWithValue("pid",financial.Connection.ProcessID);
                await using var rows=await wait.ExecuteReaderAsync();Assert.True(await rows.ReadAsync());Assert.True(await rows.NextResultAsync());
                waiting=await rows.ReadAsync() && !rows.IsDBNull(0) && rows.GetBoolean(0);if(waiting)break;await Task.Delay(20);
            }
            Assert.True(waiting,"No actual invocation row-lock wait observed.");
            disposal=permit.DisposeAsync().AsTask();await Task.Delay(50);
            Assert.False(disposal.IsCompleted,"Disposal must await the active invocation, without touching its in-progress driver command.");
        }
        finally
        {
            await blocker.RollbackAsync();stageError=await Record.ExceptionAsync(()=>stage);
            if(disposal is not null)disposalError=await Record.ExceptionAsync(()=>disposal);
        }
        Assert.Null(stageError);Assert.Null(disposalError);Assert.Equal(0,await ReceiptCount(f));
        await Assert.ThrowsAsync<InvalidOperationException>(()=>permit.CommitFinancialAsync());
        await Assert.ThrowsAsync<InvalidOperationException>(()=>permit.AcknowledgeWholeRollbackAsync());
        Assert.Equal(RetentionAttemptStatus.Unknown,(await IsolatedRetentionOutcome.ObserveUncertaintyAsync(operational,f.Current,f.Original,Guid.NewGuid(),RetentionUncertainty.InfrastructureFailure)).Status);
    }

    [Fact]
    public async Task ChangedOriginalCommandCannotConsumeOrReplaceExistingAttempt()
    {
        var f=await NewAttemptAsync();await using var operational=await IsolatedPaperTestConnection.OpenAsync(Target("tradecore_financial_test_service"));
        var charge=await IsolatedRetentionAttempt.ChargeAsync(operational,f.Original);await using var permit=Assert.IsType<IsolatedRetentionAttempt.OneUsePermit>(charge.Permit);
        var command=RetentionRecordCodec.DecodeCommand(f.Original.Command.ToArray()) with{ConsumeOperationId=Guid.NewGuid()};
        var changed=RetentionAttemptStart.Create(f.Original.Context,Guid.NewGuid(),f.Original.StartedUtc,f.Original.Envelope,command,f.Original.Work,f.Original.CodecWork);
        await Assert.ThrowsAsync<RetentionAttemptConflictException>(()=>IsolatedRetentionAttempt.ChargeAsync(operational,changed));
        var original=await IsolatedRetentionAttempt.ChargeAsync(operational,f.Original);
        Assert.Null(original.Permit);Assert.Equal(f.Original.Encode(),original.Original.Encode());Assert.Equal(0,await ReceiptCount(f));
        Assert.Equal(RetentionAttemptStatus.Unknown,(await IsolatedRetentionOutcome.ObserveUncertaintyAsync(operational,f.Current,f.Original,Guid.NewGuid(),RetentionUncertainty.InfrastructureFailure)).Status);
    }

    [Fact]
    public async Task ActualStatementTimeoutConsumesInvocationWithoutInventingWholeRollbackProof()
    {
        var f=await NewAttemptAsync();await using var operational=await IsolatedPaperTestConnection.OpenAsync(Target("tradecore_financial_test_service"));
        var charge=await IsolatedRetentionAttempt.ChargeAsync(operational,f.Original);await using var permit=Assert.IsType<IsolatedRetentionAttempt.OneUsePermit>(charge.Permit);
        await using var financial=await IsolatedPaperTestConnection.OpenAsync(Target("tradecore_financial_test_service"));
        await using(var narrow=new NpgsqlCommand("SET statement_timeout='100ms'",financial.Connection))await narrow.ExecuteNonQueryAsync();
        await using var db=await BootstrapAsync();await using var blocker=await db.BeginTransactionAsync(IsolationLevel.Serializable);
        await using(var locked=f.Seed.Command(db,blocker,"SELECT 1 FROM tc_finance.\"AccountAuthorityHeads\" WHERE \"UserId\"=@u AND \"AccountId\"=@a AND \"VenueAccountId\"=@v FOR UPDATE"))
            Assert.NotNull(await locked.ExecuteScalarAsync());
        try
        {
            var failure=await Assert.ThrowsAsync<PostgresException>(()=>permit.StageAsync(financial));Assert.Equal("57014",failure.SqlState);
            await Assert.ThrowsAsync<InvalidOperationException>(()=>permit.StageAsync(financial));
            await Assert.ThrowsAsync<InvalidOperationException>(()=>permit.AcknowledgeWholeRollbackAsync());
        }
        finally {await blocker.RollbackAsync();await permit.DisposeAsync();}
        Assert.Equal(0,await ReceiptCount(f));Assert.Null((await IsolatedRetentionAttempt.ChargeAsync(operational,f.Original)).Permit);
        Assert.Equal(RetentionAttemptStatus.Unknown,(await IsolatedRetentionOutcome.ObserveUncertaintyAsync(operational,f.Current,f.Original,Guid.NewGuid(),RetentionUncertainty.InfrastructureFailure)).Status);
    }

    private static async Task RequireActualLockWait(NpgsqlConnection db,NpgsqlTransaction blocker,Task stage,int backend)
    {
        var waiting=false;var timeout=DateTime.UtcNow.AddSeconds(5);
        while(DateTime.UtcNow<timeout && !stage.IsCompleted)
        {
            await using var query=new NpgsqlCommand("SELECT pg_stat_clear_snapshot(); SELECT wait_event_type='Lock' FROM pg_stat_activity WHERE pid=@pid",db,blocker);
            query.Parameters.AddWithValue("pid",backend);await using var rows=await query.ExecuteReaderAsync();
            Assert.True(await rows.ReadAsync());Assert.True(await rows.NextResultAsync());
            waiting=await rows.ReadAsync() && !rows.IsDBNull(0) && rows.GetBoolean(0);if(waiting)break;await Task.Delay(20);
        }
        Assert.True(waiting,"Actual financial prerequisite lock wait not observed.");
    }

    [Fact]
    public async Task ActualSerializationFailureCannotRetryConsumedFinancialInvocation()
    {
        var f=await NewAttemptAsync();await using var operational=await IsolatedPaperTestConnection.OpenAsync(Target("tradecore_financial_test_service"));
        var charge=await IsolatedRetentionAttempt.ChargeAsync(operational,f.Original);await using var permit=Assert.IsType<IsolatedRetentionAttempt.OneUsePermit>(charge.Permit);
        await using var financial=await IsolatedPaperTestConnection.OpenAsync(Target("tradecore_financial_test_service"));
        await using var db=await BootstrapAsync();await using var blocker=await db.BeginTransactionAsync(IsolationLevel.Serializable);
        // A no-value-change update creates a genuine competing committed row
        // version, without changing an authority value or financial resource.
        await using(var update=f.Seed.Command(db,blocker,"UPDATE tc_finance.\"AccountAuthorityHeads\" SET \"Version\"=\"Version\" WHERE \"UserId\"=@u AND \"AccountId\"=@a AND \"VenueAccountId\"=@v"))Assert.Equal(1,await update.ExecuteNonQueryAsync());
        var stage=permit.StageAsync(financial);Exception? failure=null;var competitorCommitted=false;
        try {await RequireActualLockWait(db,blocker,stage,financial.Connection.ProcessID);await blocker.CommitAsync();competitorCommitted=true;}
        finally
        {
            try {if(!competitorCommitted)await blocker.RollbackAsync();}
            finally {failure=await Record.ExceptionAsync(()=>stage);}
        }
        Assert.Equal("40001",Assert.IsType<PostgresException>(failure).SqlState);
        await Assert.ThrowsAsync<InvalidOperationException>(()=>permit.StageAsync(financial));
        await Assert.ThrowsAsync<InvalidOperationException>(()=>permit.AcknowledgeWholeRollbackAsync());await permit.DisposeAsync();
        Assert.Equal(0,await ReceiptCount(f));Assert.Null((await IsolatedRetentionAttempt.ChargeAsync(operational,f.Original)).Permit);
        Assert.Equal(RetentionAttemptStatus.Unknown,(await IsolatedRetentionOutcome.ObserveUncertaintyAsync(operational,f.Current,f.Original,Guid.NewGuid(),RetentionUncertainty.InfrastructureFailure)).Status);
    }

    [Fact]
    public async Task ActualDatabaseDeadlockNeverBecomesAutomaticFinancialRetryOrFabricatedAbort()
    {
        var f=await NewAttemptAsync();await using var operational=await IsolatedPaperTestConnection.OpenAsync(Target("tradecore_financial_test_service"));
        var charge=await IsolatedRetentionAttempt.ChargeAsync(operational,f.Original);await using var permit=Assert.IsType<IsolatedRetentionAttempt.OneUsePermit>(charge.Permit);
        await using var financial=await IsolatedPaperTestConnection.OpenAsync(Target("tradecore_financial_test_service"));
        await using var db=await BootstrapAsync();await using var blocker=await db.BeginTransactionAsync(IsolationLevel.Serializable);
        await using(var local=new NpgsqlCommand("SET LOCAL deadlock_timeout='10s'",db,blocker))await local.ExecuteNonQueryAsync();
        await using(var locked=f.Seed.Command(db,blocker,"SELECT 1 FROM tc_finance.\"AccountAuthorityHeads\" WHERE \"UserId\"=@u AND \"AccountId\"=@a AND \"VenueAccountId\"=@v FOR UPDATE"))Assert.NotNull(await locked.ExecuteScalarAsync());
        var stage=permit.StageAsync(financial);Exception? stageError=null;Exception? competingError=null;
        try
        {
            await RequireActualLockWait(db,blocker,stage,financial.Connection.ProcessID);
            // Deliberately invert the normal authorization-before-account order
            // in this privileged synthetic competitor, creating an actual cycle.
            await using var update=f.Seed.Command(db,blocker,"UPDATE tc_finance.\"AuthorizationAuthorityHeads\" SET \"Version\"=\"Version\" WHERE \"UserId\"=@u AND \"AccountId\"=@a AND \"PrincipalId\"=@principal");
            var competitor=update.ExecuteNonQueryAsync();
            await Task.WhenAny(stage,competitor);
            if(stage.IsCompleted)stageError=await Record.ExceptionAsync(()=>stage);
            competingError=await Record.ExceptionAsync(()=>competitor);
        }
        finally {await blocker.RollbackAsync();stageError??=await Record.ExceptionAsync(()=>stage);}
        var errors=new[]{stageError,competingError}.Where(x=>x is not null).ToArray();Assert.Single(errors);Assert.Equal("40P01",Assert.IsType<PostgresException>(errors[0]).SqlState);
        if(stageError is not null)
        {
            await Assert.ThrowsAsync<InvalidOperationException>(()=>permit.AcknowledgeWholeRollbackAsync());await permit.DisposeAsync();
            Assert.Equal(RetentionAttemptStatus.Unknown,(await IsolatedRetentionOutcome.ObserveUncertaintyAsync(operational,f.Current,f.Original,Guid.NewGuid(),RetentionUncertainty.InfrastructureFailure)).Status);
        }
        else Assert.Equal(RetentionAttemptStatus.Aborted,(await IsolatedRetentionOutcome.ObserveWholeRollbackAsync(operational,f.Current,permit,Guid.NewGuid())).Status);
        Assert.Equal(0,await ReceiptCount(f));Assert.Null((await IsolatedRetentionAttempt.ChargeAsync(operational,f.Original)).Permit);
        await Assert.ThrowsAsync<InvalidOperationException>(()=>permit.StageAsync(financial));
    }
}
