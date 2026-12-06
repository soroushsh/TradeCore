using System.Collections.Immutable;
using Npgsql;
using TradeCore.Application.FinancialArithmetic.Reservations;

namespace TradeCore.Infrastructure.Persistence.G02;

// Optional synthetic caller boundary. The participant itself never commits or
// rolls back. Staged/Replay remain provisional; this boundary never acknowledges
// financial success and never retries an infrastructure/serialization failure.
internal static class RetentionCallerBoundary
{
    internal static async Task<RetainStageResult> StageOrRollbackAsync(NpgsqlConnection connection,NpgsqlTransaction transaction,
        TrustedRetainContext context,ImmutableArray<byte> envelope,EntryLifecycleCommand command,ProtectedDependencyWork work,
        CancellationToken cancellationToken=default)
    {
        RetainStageResult result;
        try
        {
            result=await RetentionTransactionParticipant.StageRetainAsync(connection,transaction,context,envelope,command,work,cancellationToken);
        }
        catch(PostgresException error) when(IsMapped(error.SqlState))
        {
            return await RollbackAndMapAsync(transaction,error,cancellationToken);
        }
        if(result is RetainStageResult.Rejected or RetainStageResult.Conflict)
            await transaction.RollbackAsync(cancellationToken);
        return result;
    }

    internal static async Task<RetainStageResult> RollbackAndMapAsync(NpgsqlTransaction transaction,PostgresException error,
        CancellationToken cancellationToken=default)
    {
        if(!IsMapped(error.SqlState))throw new ArgumentException("Infrastructure/integrity failures cannot be mapped as business rejection.",nameof(error));
        // A failed rollback throws. No rejection/conflict can escape as if the
        // complete caller transaction had been rolled back successfully.
        await transaction.RollbackAsync(cancellationToken);
        return error.SqlState is "TC002" or "TC003"
            ? new RetainStageResult.Conflict(error.SqlState)
            : new RetainStageResult.Rejected(error.SqlState);
    }

    private static bool IsMapped(string code)=>code is "TC001" or "TC002" or "TC003" or "TC004" or "TC005" or "TC006";
}
