using System.Text.Json;
using Npgsql;
using TradeCore.Application.FinancialArithmetic.Envelopes;
using TradeCore.Application.FinancialArithmetic.Reservations;

namespace TradeCore.Infrastructure.Persistence.G02;

internal static class IsolatedRetentionAttempt
{
    internal sealed record ChargeResult(bool CommitAcknowledged,RetentionAttemptStatus? Status,RetentionAttemptStart Original,OneUsePermit? Permit);

    internal static Task<ChargeResult> ChargeAsync(IsolatedPaperTestConnection operational,RetentionAttemptStart start,
        CancellationToken cancellationToken=default)=>OneUsePermit.ChargeNewAsync(operational,start,cancellationToken);

    // Not decodable, restorable, registered, or available through transport.
    // The caller host owns its private financial transaction; StageCore does
    // neither transaction completion nor operational outcome recording.
    internal sealed class OneUsePermit : IAsyncDisposable
    {
        private readonly RetentionAttemptStart original;
        private IsolatedPaperTestConnection? financial;
        private NpgsqlTransaction? transaction;
        private readonly SemaphoreSlim lifecycle=new(1,1);
        private int consumed,finished,noPrior,staged,replay,completionAttempt,rollbackAcknowledged,disposed;
        private OneUsePermit(RetentionAttemptStart original)=>this.original=original;

        // Immutable scope DATA for this live invocation's request admission,
        // never rollback evidence or a way to restore the private capability.
        internal TrustedRetentionResolutionIdentity OriginalIdentityData=>new(original.Context.Owner,
            original.Context.Principal,original.Context.Deployment,original.Context.Writer);

        internal static async Task<ChargeResult> ChargeNewAsync(IsolatedPaperTestConnection operational,RetentionAttemptStart start,
            CancellationToken cancellationToken=default)
        {
            ArgumentNullException.ThrowIfNull(operational);ArgumentNullException.ThrowIfNull(start);
            var db=operational.Connection;var tx=await operational.BeginSerializableAsync(cancellationToken);var uncertain=false;
            try
            {
                await using var query=new NpgsqlCommand("""
                    SELECT created,operation_status,start_evidence,original_deadline,original_started,original_codec,original_attempt
                      FROM tc_finance.charge_retention_attempt_v1(@u,@a,@v,@op,@start,@envelope,@deadline,@started,@codec,@attempt)
                    """,db,tx);
                AddOriginal(query,start);
                query.Parameters.AddWithValue("deadline",start.OriginalDeadlineUtc);query.Parameters.AddWithValue("started",start.StartedUtc);query.Parameters.AddWithValue("codec",start.CodecWork);
                bool created;RetentionAttemptStatus status;RetentionAttemptStart original;
                await using(var rows=await query.ExecuteReaderAsync(cancellationToken))
                {
                    if(!await rows.ReadAsync(cancellationToken))throw Invalid();
                    created=rows.GetBoolean(0);status=(RetentionAttemptStatus)rows.GetInt32(1);original=RetentionAttemptStart.Decode(rows.GetFieldValue<byte[]>(2));
                    RetentionAttemptRepository.OneUsePermit.ValidateProjection(original,rows.GetFieldValue<DateTimeOffset>(3),rows.GetFieldValue<DateTimeOffset>(4),rows.GetInt64(5),rows.GetGuid(6));
                    if(await rows.ReadAsync(cancellationToken) || !Enum.IsDefined(status) || original.Context.Owner!=start.Context.Owner ||
                        original.Context.OriginalOperationId!=start.Context.OriginalOperationId ||
                        (created && (status!=RetentionAttemptStatus.Charged || !original.Encode().AsSpan().SequenceEqual(start.Encode()))))throw Invalid();
                    if(!original.Envelope.AsSpan().SequenceEqual(start.Envelope.AsSpan()) || !original.Command.AsSpan().SequenceEqual(start.Command.AsSpan()) ||
                        original.Work!=start.Work || original.CodecWork!=start.CodecWork)throw new RetentionAttemptConflictException();
                }
                await operational.VerifyAsync(tx,cancellationToken);
                try { await tx.CommitAsync(cancellationToken); }
                catch { uncertain=true;return new(false,null,original,null); }
                return new(true,status,original,created?OneUsePermit.FromAcknowledgedNewCharge(original):null);
            }
            finally {try {await tx.DisposeAsync();}catch when(uncertain){}}
        }


        // Only ChargeAsync invokes this after actual COMMIT acknowledgement.
        private static OneUsePermit FromAcknowledgedNewCharge(RetentionAttemptStart original)=>new(original);

        internal async Task<RetainStageResult> StageAsync(IsolatedPaperTestConnection financialBoundary,CancellationToken cancellationToken=default)
        {
            if(Interlocked.Exchange(ref consumed,1)!=0)throw Invalid();
            await lifecycle.WaitAsync(CancellationToken.None);
            try
            {
                if(Volatile.Read(ref disposed)!=0)throw Invalid();
                ArgumentNullException.ThrowIfNull(financialBoundary);financial=financialBoundary;
                transaction=await financialBoundary.BeginSerializableAsync(cancellationToken);
                await using(var gate=new NpgsqlCommand("SELECT tc_finance.retention_require_original_dispatch_v1(@u,@a,@v,@op,@envelope,@start,@attempt)",financial.Connection,transaction))
                {AddOriginal(gate,original);if((bool?)await gate.ExecuteScalarAsync(cancellationToken)!=true)throw Invalid();}
                Volatile.Write(ref noPrior,1);
                var result=await StageCoreAsync(financial,transaction,original,cancellationToken);
                if(result is RetainStageResult.Replay)Volatile.Write(ref replay,1);
                if(result is RetainStageResult.Staged)Volatile.Write(ref staged,1);
                return result;
            }
            finally {Volatile.Write(ref finished,1);lifecycle.Release();}
        }

        internal async Task<bool> CommitFinancialAsync(CancellationToken cancellationToken=default)
        {
            await lifecycle.WaitAsync(CancellationToken.None);
            try
            {
            if(Volatile.Read(ref finished)!=1 || Volatile.Read(ref staged)!=1 || transaction is null ||
                Volatile.Read(ref disposed)!=0 || Interlocked.CompareExchange(ref completionAttempt,1,0)!=0)throw Invalid();
            try {await transaction.CommitAsync(cancellationToken);return true;}
            catch {return false;} // UNKNOWN, never retry or permit rollback proof.
            }
            finally {lifecycle.Release();}
        }

        internal Task<RetentionAttemptStart> AcknowledgeWholeRollbackAsync(CancellationToken cancellationToken=default)
            =>AcknowledgeWholeRollbackCoreAsync(null,null,null,cancellationToken);

        internal Task<RetentionAttemptStart> AcknowledgeWholeRollbackForObservationAsync(IsolatedPaperTestConnection operational,
            NpgsqlTransaction operationalTransaction,TrustedRetentionResolutionIdentity current,CancellationToken cancellationToken)
        {
            ArgumentNullException.ThrowIfNull(operational);ArgumentNullException.ThrowIfNull(operationalTransaction);
            ArgumentNullException.ThrowIfNull(current);
            return AcknowledgeWholeRollbackCoreAsync(operational,operationalTransaction,current,cancellationToken);
        }

        private async Task<RetentionAttemptStart> AcknowledgeWholeRollbackCoreAsync(IsolatedPaperTestConnection? operational,
            NpgsqlTransaction? operationalTransaction,TrustedRetentionResolutionIdentity? current,CancellationToken cancellationToken)
        {
            await lifecycle.WaitAsync(CancellationToken.None);
            try
            {
            if(Volatile.Read(ref finished)!=1 || Volatile.Read(ref noPrior)!=1 || Volatile.Read(ref replay)!=0 ||
                Volatile.Read(ref completionAttempt)==1 || Volatile.Read(ref disposed)!=0 || financial is null || transaction is null)throw Invalid();
            if(operational is not null)
            {
                if(current!=OriginalIdentityData || operationalTransaction is null)throw Invalid();
                await IsolatedRetentionOutcome.RequireRollbackObserverAsync(operational,operationalTransaction,cancellationToken);
            }
            if(Volatile.Read(ref rollbackAcknowledged)==1)return original;
            if(operational is not null)
            {
                // Dispatch already holds this original's authority/account locks.
                // Recheck on their owning transaction, never wait on those locks
                // from the operational connection before releasing finance.
                await financial.VerifyAsync(transaction,cancellationToken);
                const string savepoint="m06_rollback_authorization";
                await transaction.SaveAsync(savepoint,cancellationToken);
                try
                {
                    await using var query=new NpgsqlCommand("SELECT tc_finance.retention_attempt_authority_v1(@u,@a,@v)::text",financial.Connection,transaction);
                    AddOriginal(query,original);
                    using var authority=JsonDocument.Parse((string?)await query.ExecuteScalarAsync(cancellationToken) ?? throw Invalid());
                    var value=authority.RootElement;var context=original.Context;
                    if(value.GetProperty("principal").GetGuid()!=context.Principal || value.GetProperty("deployment").GetGuid()!=context.Deployment ||
                        value.GetProperty("writer").GetGuid()!=context.Writer || value.GetProperty("generation").GetGuid()!=context.Generation ||
                        value.GetProperty("grant").GetGuid()!=context.Grant || value.GetProperty("fence").GetString()!=context.Fence.ToString(System.Globalization.CultureInfo.InvariantCulture))throw Invalid();
                    await transaction.ReleaseAsync(savepoint,cancellationToken);
                }
                catch
                {
                    // A known authority denial must not abort the original staged
                    // transaction or consume its sole completion. No whole rollback
                    // evidence is created by restoring this read-only savepoint.
                    await transaction.RollbackAsync(savepoint,CancellationToken.None);
                    await transaction.ReleaseAsync(savepoint,CancellationToken.None);
                    throw;
                }
            }
            if(!ReferenceEquals(transaction.Connection,financial.Connection) || Interlocked.CompareExchange(ref completionAttempt,2,0)!=0)throw Invalid();
            await transaction.RollbackAsync(cancellationToken);
            Volatile.Write(ref rollbackAcknowledged,1);return original;
            }
            finally {lifecycle.Release();}
        }

        public async ValueTask DisposeAsync()
        {
            // Disposing may roll back, but it never manufactures acknowledged
            // WholeRollback evidence and cannot reset invocation/commit state.
            Interlocked.Exchange(ref disposed,1);
            // Wait even for repeated disposal: no caller may observe cleanup
            // completed while an invocation or completion still owns the IO.
            await lifecycle.WaitAsync(CancellationToken.None);
            try
            {
                if(transaction is not null){await transaction.DisposeAsync();transaction=null;}
            }
            finally {lifecycle.Release();}
        }
    }

    private static async Task<RetainStageResult> StageCoreAsync(IsolatedPaperTestConnection boundary,NpgsqlTransaction tx,
        RetentionAttemptStart original,CancellationToken cancellationToken)
    {
        await boundary.VerifyAsync(tx,cancellationToken);
        var db=boundary.Connection;var context=original.Context;var owner=context.Owner;
        var command=RetentionRecordCodec.DecodeCommand(original.Command.ToArray());var bytes=original.Envelope.ToArray();var commandBytes=original.Command.ToArray();
        var envelope=WriterEnvelopeCodec.Decode(bytes,new(owner.UserId,owner.AccountId,owner.VenueAccountId),new(WriterEnvelopeCodec.OperationWork));
        RetentionSnapshotMaterializer.ValidateEnvelope(envelope,command,command.Dependency?.CapacityProfileId??"",command.ExpectedVersion);
        await using var read=new NpgsqlCommand("SELECT tc_finance.load_retention_v1(@u,@a,@v,@rid,@envelope,@command)::text",db,tx);
        AddOriginal(read,original);read.Parameters.AddWithValue("rid",command.Order.Receipt.Identity.ReservationId);read.Parameters.AddWithValue("command",commandBytes);
        var raw=(string?)await read.ExecuteScalarAsync(cancellationToken) ?? throw Invalid();if(raw.Length is <2 or >4_194_304)throw Invalid();
        using var document=JsonDocument.Parse(raw);var root=document.RootElement;var auth=root.GetProperty("authority");
        if(auth.GetProperty("principal").GetGuid()!=context.Principal || auth.GetProperty("deployment").GetGuid()!=context.Deployment ||
            auth.GetProperty("writer").GetGuid()!=context.Writer || auth.GetProperty("generation").GetGuid()!=context.Generation ||
            auth.GetProperty("grant").GetGuid()!=context.Grant || auth.GetProperty("fence").GetString()!=context.Fence.ToString(System.Globalization.CultureInfo.InvariantCulture))throw Invalid();
        if(root.GetProperty("replay").GetBoolean())
            return RetentionOriginalReceiptVerifier.Verify(root,owner,envelope,command,bytes,commandBytes);
        var materialized=RetentionSnapshotMaterializer.Decode(root,owner,original.Work);
        if(materialized.Authority!=context.Expected || materialized.Snapshot.CurrentFence!=context.Fence)return new RetainStageResult.Conflict("authority-cas");
        var a=context.Expected;
        if(envelope.ExpectedVersions[0].Version!=a.AccountVersion || envelope.ExpectedVersions[1].Version!=a.ParentVersion ||
            envelope.ExpectedVersions[3].Version!=a.ReservationVersion ||
            !envelope.InnerPayload.AsSpan().SequenceEqual(ProtectedDependencyPersistenceCodec.Encode(materialized.Snapshot.Dependencies!)))return new RetainStageResult.Rejected("original-snapshot-binding");
        var prepared=EntryLifecyclePlan.Prepare(materialized.Snapshot,command,materialized.Work);
        if(prepared.Plan is not {} plan || plan.Effects.Count!=0 || prepared.Dependency?.Outcome is not (ProtectedDependencyOutcome.Retain or ProtectedDependencyOutcome.Hold))
            return new RetainStageResult.Rejected(prepared.Reason);
        if(!plan.IsValidFor(materialized.Snapshot,out var work,prepared.Dependency.Work) ||
            !work.TryDebit(new(StagePasses:1,CommitPasses:1),out var finalWork))return new RetainStageResult.Rejected("plan-revalidation");
        var outcome=plan.Outcome==EntryLifecycleStatus.Held?2:1;
        var result=RetentionRecordCodec.EncodeResult(new(command.OperationId,outcome,plan.Next.Version,plan.Next.Head,
            a.DependencyVersion,a.DependencyHead,materialized.Snapshot.Reservation.Remaining,finalWork));
        await using var stage=new NpgsqlCommand("""
            SELECT original_operation_id,disposition,result_bytes FROM tc_finance.stage_retain_protection_v1(
              @u,@a,@v,@op,@envelope,@command,@recoveryVersion,@authorizationVersion,@authorizationHead,@permission,
              @accountVersion,@accountHead,@writerVersion,@generation,@grant,@fence,@lifecycleVersion,@lifecycleHead,
              @parentVersion,@parentHead,@reservationVersion,@reservationHead,@dependencyVersion,@dependencyHead,@state,@result,@work,@outcome)
            """,db,tx);
        AddOriginal(stage,original);
        foreach(var (name,value) in new (string,object)[]{("command",commandBytes),("recoveryVersion",a.RecoveryVersion),("authorizationVersion",a.AuthorizationVersion),
            ("authorizationHead",a.AuthorizationHead),("permission",a.PermissionRevision),("accountVersion",a.AccountVersion),("accountHead",a.AccountHead),
            ("writerVersion",a.WriterAuthorityVersion),("generation",context.Generation),("grant",context.Grant),("fence",context.Fence),
            ("lifecycleVersion",a.LifecycleVersion),("lifecycleHead",a.LifecycleHead),("parentVersion",a.ParentVersion),("parentHead",a.ParentHead),
            ("reservationVersion",a.ReservationVersion),("reservationHead",a.ReservationHead),("dependencyVersion",a.DependencyVersion),("dependencyHead",a.DependencyHead),
            ("state",RetentionRecordCodec.EncodeState(plan.Next)),("result",result),("work",RetentionRecordCodec.EncodeWork(finalWork)),("outcome",outcome)})stage.Parameters.AddWithValue(name,value);
        await using(var rows=await stage.ExecuteReaderAsync(cancellationToken))
        {
            if(!await rows.ReadAsync(cancellationToken) || rows.GetGuid(0)!=command.OperationId || rows.GetInt32(1)!=1 ||
                !rows.GetFieldValue<byte[]>(2).AsSpan().SequenceEqual(result) || await rows.ReadAsync(cancellationToken))throw Invalid();
        }
        await using(var flush=new NpgsqlCommand("SET CONSTRAINTS ALL IMMEDIATE; SET CONSTRAINTS ALL DEFERRED",db,tx))await flush.ExecuteNonQueryAsync(cancellationToken);
        return new RetainStageResult.Staged(command.OperationId,outcome,[..result],finalWork);
    }
    private static void AddOriginal(NpgsqlCommand query,RetentionAttemptStart original)
    {
        var o=original.Context.Owner;
        foreach(var (name,value) in new (string,object)[]{("u",o.UserId),("a",o.AccountId),("v",o.VenueAccountId),("op",original.Context.OriginalOperationId),
            ("start",original.Encode()),("envelope",original.Envelope.ToArray()),("attempt",original.AttemptId)})query.Parameters.AddWithValue(name,value);
    }
    private static InvalidOperationException Invalid()=>new("Sole original financial invocation or acknowledged whole rollback is not established.");
}
