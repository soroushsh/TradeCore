using System.Data;
using Npgsql;
using TradeCore.Application.FinancialArithmetic.Reservations;

namespace TradeCore.Infrastructure.Persistence.G02;

internal sealed class RetentionAttemptConflictException():ArgumentException("Original retention attempt payload conflict.");

// Operational transactions are deliberately separate from caller-owned finance.
// No registration/transport/automatic retry or outcome-resolution staging fallback.
internal static class RetentionAttemptRepository
{
    internal sealed record ChargeResult(RetentionAttemptStatus Status,RetentionAttemptStart Original,OneUsePermit? Permit);

    internal static Task<ChargeResult> ChargeAsync(NpgsqlConnection operational,RetentionAttemptStart start,CancellationToken cancellationToken=default)
        =>OneUsePermit.ChargeAsync(operational,start,cancellationToken);

    internal sealed class OneUsePermit
    {
        private readonly RetentionAttemptStart original;
        private int consumed;
        private NpgsqlConnection? financialConnection;
        private NpgsqlTransaction? financialTransaction;
        private int rollbackAttempted;
        private int rollbackAcknowledged;
        private int replayObserved;
        private int invocationCompleted;
        private OneUsePermit(RetentionAttemptStart original)=>this.original=original;

        internal static async Task<ChargeResult> ChargeAsync(NpgsqlConnection operational,RetentionAttemptStart start,CancellationToken cancellationToken)
        {
            ArgumentNullException.ThrowIfNull(operational);ArgumentNullException.ThrowIfNull(start);
            if(operational.State!=ConnectionState.Open || operational.Host!="localhost" || operational.Port!=5432 ||
                operational.Database!="tradecore_paper_test" || System.Transactions.Transaction.Current is not null ||
                new NpgsqlConnectionStringBuilder(operational.ConnectionString).Multiplexing)
                throw new InvalidOperationException("Separate dedicated development operational connection required.");
            await using var tx=await operational.BeginTransactionAsync(IsolationLevel.Serializable,cancellationToken);
            var owner=start.Context.Owner;
            await using var command=new NpgsqlCommand("""
                SELECT created,operation_status,start_evidence,original_deadline,original_started,original_codec,original_attempt FROM tc_finance.charge_retention_attempt_v1(
                  @u,@a,@v,@operation,@start,@envelope,@deadline,@started,@codec,@attempt)
                """,operational,tx);
            foreach(var (name,value) in new (string,object)[]{("u",owner.UserId),("a",owner.AccountId),("v",owner.VenueAccountId),
                ("operation",start.Context.OriginalOperationId),("start",start.Encode()),("envelope",start.Envelope.ToArray()),
                ("deadline",start.OriginalDeadlineUtc),("started",start.StartedUtc),("codec",start.CodecWork),("attempt",start.AttemptId)})
                command.Parameters.AddWithValue(name,value);
            bool created;RetentionAttemptStatus status;RetentionAttemptStart original;
            await using(var reader=await command.ExecuteReaderAsync(cancellationToken))
            {
                if(!await reader.ReadAsync(cancellationToken))throw Integrity();
                created=reader.GetBoolean(0);status=(RetentionAttemptStatus)reader.GetInt32(1);
                original=RetentionAttemptStart.Decode(reader.GetFieldValue<byte[]>(2));
                ValidateProjection(original,reader.GetFieldValue<DateTimeOffset>(3),reader.GetFieldValue<DateTimeOffset>(4),reader.GetInt64(5),reader.GetGuid(6));
                if(await reader.ReadAsync(cancellationToken) || !Enum.IsDefined(status) ||
                    original.Context.Owner!=owner || original.Context.OriginalOperationId!=start.Context.OriginalOperationId ||
                    (created && (status!=RetentionAttemptStatus.Charged || !original.Encode().AsSpan().SequenceEqual(start.Encode()))))throw Integrity();
                if(!original.Envelope.AsSpan().SequenceEqual(start.Envelope.AsSpan()) ||
                    !original.Command.AsSpan().SequenceEqual(start.Command.AsSpan()) || original.Work!=start.Work || original.CodecWork!=start.CodecWork)
                    throw new RetentionAttemptConflictException();
            }
            // ACK loss throws before a permit can be constructed. A subsequent call
            // sees the durable original and returns no permit, including after restart.
            await tx.CommitAsync(cancellationToken);
            return new(status,original,created?new OneUsePermit(original):null);
        }

        internal static void ValidateProjection(RetentionAttemptStart original,DateTimeOffset deadline,DateTimeOffset started,long codecWork,Guid attempt)
        {
            // PostgreSQL timestamps are microsecond projections. Exact original UTC
            // ticks remain authoritative in TACT1 and are never reconstructed here.
            if(deadline!=Project(original.OriginalDeadlineUtc) || started!=Project(original.StartedUtc) ||
                codecWork!=original.CodecWork || attempt!=original.AttemptId)throw Integrity();
            static DateTimeOffset Project(DateTimeOffset value)
            {
                var epoch=new DateTimeOffset(2000,1,1,0,0,0,TimeSpan.Zero).Ticks;
                return new(value.Ticks-(value.Ticks-epoch)%10,TimeSpan.Zero);
            }
        }

        internal async Task<RetainStageResult> StageAsync(NpgsqlConnection financial,NpgsqlTransaction transaction,CancellationToken cancellationToken=default)
        {
            // Cancellation, validation, rollback and infrastructure failures never
            // replenish the sole invocation. No bytes/token can recreate this object.
            if(Interlocked.Exchange(ref consumed,1)!=0)throw new InvalidOperationException("Original financial attempt already invoked.");
            financialConnection=financial;financialTransaction=transaction;
            try
            {
                var command=RetentionRecordCodec.DecodeCommand(original.Command.ToArray());
                var result=await RetentionCallerBoundary.StageOrRollbackAsync(financial,transaction,original.Context,original.Envelope,command,original.Work,cancellationToken);
                if(result is RetainStageResult.Replay)Volatile.Write(ref replayObserved,1);
                if(result is RetainStageResult.Rejected or RetainStageResult.Conflict)Volatile.Write(ref rollbackAcknowledged,1);
                return result;
            }
            finally { Volatile.Write(ref invocationCompleted,1); }
        }

        internal async Task<RetentionAttemptStart> AcknowledgeWholeRollbackAsync(CancellationToken cancellationToken)
        {
            // Publish the disposition before any concurrent rollback proof request.
            if(Volatile.Read(ref invocationCompleted)!=1)
                throw new InvalidOperationException("Financial invocation must finish before rollback acknowledgement.");
            if(Volatile.Read(ref rollbackAcknowledged)==1)return OriginalRollbackProof();
            if(Volatile.Read(ref consumed)!=1 || financialConnection is null || financialTransaction is null ||
                !ReferenceEquals(financialTransaction.Connection,financialConnection) ||
                Interlocked.CompareExchange(ref rollbackAttempted,1,0)!=0)
                throw new InvalidOperationException("Whole original financial rollback acknowledgement not established.");
            // Explicit caller rollback helper, outside the staging participant.
            // A thrown/lost acknowledgement never creates an Aborted proof.
            await financialTransaction.RollbackAsync(cancellationToken);
            Volatile.Write(ref rollbackAcknowledged,1);
            return OriginalRollbackProof();
        }

        private RetentionAttemptStart OriginalRollbackProof()
        {
            // Rolling back this caller cannot undo an earlier committed replay.
            // Finish its rollback, but never classify the original as Aborted.
            if(Volatile.Read(ref replayObserved)==1)
                throw new InvalidOperationException("Caller replay rollback cannot prove the original operation aborted.");
            return original;
        }
    }

    private static InvalidOperationException Integrity()=>new("Original durable attempt conflicts; UNKNOWN reconciliation required.");
}
