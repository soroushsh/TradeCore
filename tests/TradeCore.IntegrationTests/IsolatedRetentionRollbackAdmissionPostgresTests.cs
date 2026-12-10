using TradeCore.Application.FinancialArithmetic.Envelopes;
using TradeCore.Infrastructure.Persistence.G02;
using static TradeCore.IntegrationTests.IsolatedM06Fixture;

namespace TradeCore.IntegrationTests;

[Collection("TradeCore isolated M06")]
public sealed class IsolatedRetentionRollbackAdmissionPostgresTests
{
    [Theory]
    [InlineData("user")]
    [InlineData("account")]
    [InlineData("venue")]
    [InlineData("principal")]
    [InlineData("deployment")]
    [InlineData("writer")]
    [InlineData("different-principal")]
    [InlineData("different-deployment")]
    [InlineData("different-writer")]
    [InlineData("missing-boundary")]
    [InlineData("disposed-boundary")]
    public async Task RejectedOperationalRequestCannotRollbackOrConsumeOriginalFinancialCompletion(string invalid)
    {
        var f=await NewAttemptAsync();
        await using var operational=await IsolatedPaperTestConnection.OpenAsync(Target("tradecore_financial_test_service"));
        var charge=await IsolatedRetentionAttempt.ChargeAsync(operational,f.Original);
        Assert.True(charge.CommitAcknowledged);
        await using var permit=Assert.IsType<IsolatedRetentionAttempt.OneUsePermit>(charge.Permit);
        await using var financial=await IsolatedPaperTestConnection.OpenAsync(Target("tradecore_financial_test_service"));
        var staged=Assert.IsType<RetainStageResult.Staged>(await permit.StageAsync(financial));
        var current=f.Current;
        IsolatedPaperTestConnection? requestBoundary=operational;
        switch(invalid)
        {
            case "user":current=current with{Owner=current.Owner with{UserId=Guid.NewGuid()}};break;
            case "account":current=current with{Owner=current.Owner with{AccountId=Guid.NewGuid()}};break;
            case "venue":current=current with{Owner=current.Owner with{VenueAccountId=Guid.NewGuid()}};break;
            case "principal":current=current with{Principal=Guid.Empty};break;
            case "deployment":current=current with{Deployment=Guid.Empty};break;
            case "writer":current=current with{Writer=Guid.Empty};break;
            case "different-principal":current=current with{Principal=Guid.NewGuid()};break;
            case "different-deployment":current=current with{Deployment=Guid.NewGuid()};break;
            case "different-writer":current=current with{Writer=Guid.NewGuid()};break;
            case "missing-boundary":requestBoundary=null;break;
            case "disposed-boundary":await operational.DisposeAsync();break;
            default:throw new ArgumentException("Unknown admission case.",nameof(invalid));
        }
        var committed=false;
        var resolved=false;
        try
        {
            var failure=await Record.ExceptionAsync(()=>IsolatedRetentionOutcome.ObserveWholeRollbackAsync(
                requestBoundary!,current,permit,Guid.NewGuid()));
            if(invalid=="missing-boundary")Assert.IsType<ArgumentNullException>(failure);
            else Assert.IsType<InvalidOperationException>(failure);
            // This is the original invocation's first completion, not a retry.
            // Rejection must occur before any financial ROLLBACK is attempted.
            committed=await permit.CommitFinancialAsync();
            Assert.True(committed);
            await using var observer=await IsolatedPaperTestConnection.OpenAsync(Target("tradecore_financial_test_service"));
            var result=await IsolatedRetentionOutcome.InspectOriginalReceiptAsync(observer,f.Current,f.Original,
                Guid.NewGuid(),new(WriterEnvelopeCodec.OperationWork));
            Assert.True(result.Acknowledged);
            Assert.Equal(RetentionAttemptStatus.Committed,result.Status);
            resolved=true;
            Assert.Equal(f.Original.Encode(),charge.Original.Encode());
            await using var db=await BootstrapAsync();
            await using var read=await db.BeginTransactionAsync(System.Data.IsolationLevel.Serializable);
            await using var query=f.Seed.Command(db,read,"""
                SELECT count(*)::integer FROM tc_finance."FinancialOperationReceipts"
                WHERE "UserId"=@u AND "AccountId"=@a AND "VenueAccountId"=@v
                  AND "OperationId"=@op AND "ResultBytes"=@result
                """);
            query.Parameters.AddWithValue("op",f.Original.Context.OriginalOperationId);
            query.Parameters.AddWithValue("result",staged.Result.ToArray());
            Assert.Equal(1,(int)(await query.ExecuteScalarAsync())!);
            await read.RollbackAsync();
            await Assert.ThrowsAsync<InvalidOperationException>(()=>permit.CommitFinancialAsync());
            await Assert.ThrowsAsync<InvalidOperationException>(()=>permit.StageAsync(financial));
        }
        finally
        {
            if(!resolved)
            {
                // Preserve genuine old-source failures without abandoning a
                // Charged fixture. Only an actually acknowledged whole rollback
                // may be recorded as Aborted; uncertain completion stays held.
                await using var cleanup=await IsolatedPaperTestConnection.OpenAsync(Target("tradecore_financial_test_service"));
                if(!committed)
                {
                    try
                    {
                        var result=await IsolatedRetentionOutcome.ObserveWholeRollbackAsync(cleanup,f.Current,permit,Guid.NewGuid());
                        Assert.True(result.Acknowledged);
                        Assert.Equal(RetentionAttemptStatus.Aborted,result.Status);
                    }
                    catch(InvalidOperationException)
                    {
                        var result=await IsolatedRetentionOutcome.ObserveUncertaintyAsync(cleanup,f.Current,f.Original,
                            Guid.NewGuid(),RetentionUncertainty.InfrastructureFailure);
                        Assert.True(result.Acknowledged);
                        Assert.Equal(RetentionAttemptStatus.Unknown,result.Status);
                    }
                }
                else
                {
                    var result=await IsolatedRetentionOutcome.InspectOriginalReceiptAsync(cleanup,f.Current,f.Original,
                        Guid.NewGuid(),new(WriterEnvelopeCodec.OperationWork));
                    Assert.True(result.Acknowledged);
                    Assert.Equal(RetentionAttemptStatus.Committed,result.Status);
                }
            }
        }
    }
}
