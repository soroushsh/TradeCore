using System.Collections.Immutable;
using System.Data;
using System.Security.Cryptography;
using System.Text.Json;
using Npgsql;
using TradeCore.Application.FinancialArithmetic.Envelopes;
using TradeCore.Application.FinancialArithmetic.Reservations;

namespace TradeCore.Infrastructure.Persistence.G02;

// Created inside the authenticated host from configured identity and its locked
// capture. Deliberately unavailable to HTTP/JSON binding and application DI.
internal sealed record TrustedRetainContext(ReservationOwner Owner, Guid Principal, Guid Deployment,
    Guid Writer, Guid Generation, Guid Grant, System.Numerics.BigInteger Fence,
    Guid OriginalOperationId, RetentionRecordCodec.AuthorityTuple Expected);

internal abstract record RetainStageResult
{
    internal sealed record Staged(Guid OperationId,int Outcome,ImmutableArray<byte> Result,ProtectedDependencyWork Work):RetainStageResult;
    internal sealed record Replay(Guid OperationId,ImmutableArray<byte> Result):RetainStageResult;
    internal sealed record Rejected(string Code):RetainStageResult;
    internal sealed record Conflict(string Code):RetainStageResult;
}

/// <summary>Caller-owned provisional staging. Never opens a connection, begins or
/// commits a transaction, invokes SaveChanges, retries or acknowledges financial success.</summary>
internal static class RetentionTransactionParticipant
{
    internal static async Task<RetainStageResult> StageRetainAsync(NpgsqlConnection connection,NpgsqlTransaction transaction,
        TrustedRetainContext context,ImmutableArray<byte> originalTcwe,EntryLifecycleCommand originalCommand,
        ProtectedDependencyWork originalWork,CancellationToken cancellationToken=default)
    {
        ArgumentNullException.ThrowIfNull(connection);ArgumentNullException.ThrowIfNull(transaction);ArgumentNullException.ThrowIfNull(context);
        ArgumentNullException.ThrowIfNull(originalCommand);ArgumentNullException.ThrowIfNull(originalWork);
        if(connection.State!=ConnectionState.Open || !ReferenceEquals(transaction.Connection,connection) ||
            transaction.IsolationLevel!=IsolationLevel.Serializable || System.Transactions.Transaction.Current is not null ||
            connection.Host!="localhost" || connection.Port!=5432 || connection.Database!="tradecore_paper_test" ||
            new NpgsqlConnectionStringBuilder(connection.ConnectionString).Multiplexing)
            throw new InvalidOperationException("Dedicated caller-owned synthetic SERIALIZABLE transaction required.");
        if(originalTcwe.IsDefault || originalTcwe.Length>65_536 || !originalWork.IsWithinLimit ||
            originalCommand.Order?.Receipt.Identity.Owner!=context.Owner)return new RetainStageResult.Rejected("original-contract");
        var bytes=originalTcwe.ToArray();var commandBytes=RetentionRecordCodec.EncodeCommand(originalCommand);
        // Capture every request, including nullable variants, once before the first IO.
        var command=RetentionRecordCodec.DecodeCommand(commandBytes);
        var envelope=WriterEnvelopeCodec.Decode(bytes,new(context.Owner.UserId,context.Owner.AccountId,context.Owner.VenueAccountId),new(WriterEnvelopeCodec.OperationWork));
        RetentionSnapshotMaterializer.ValidateEnvelope(envelope,command,command.Dependency?.CapacityProfileId??"",command.ExpectedVersion);
        if(!RetentionSnapshotMaterializer.Covers(originalWork,envelope.Work.Cumulative) ||
            !RetentionSnapshotMaterializer.Covers(originalWork,envelope.Work.PrivatePlan) ||
            !RetentionSnapshotMaterializer.Covers(originalWork,envelope.Work.Capture))return new RetainStageResult.Rejected("original-work-floor");
        await using var read=new NpgsqlCommand("SELECT tc_finance.load_retention_v1(@u,@a,@v,@rid,@envelope,@command)::text",connection,transaction);
        Add(read,"u",context.Owner.UserId);Add(read,"a",context.Owner.AccountId);Add(read,"v",context.Owner.VenueAccountId);
        Add(read,"rid",command.Order.Receipt.Identity.ReservationId);Add(read,"envelope",bytes);Add(read,"command",commandBytes);
        var raw=(string?)await read.ExecuteScalarAsync(cancellationToken)??throw Integrity();
        if(raw.Length>4_194_304)throw Integrity();
        using var document=JsonDocument.Parse(raw);var root=document.RootElement;
        var auth=root.GetProperty("authority");
        if(auth.GetProperty("principal").GetGuid()!=context.Principal || auth.GetProperty("deployment").GetGuid()!=context.Deployment ||
            auth.GetProperty("writer").GetGuid()!=context.Writer || auth.GetProperty("generation").GetGuid()!=context.Generation ||
            auth.GetProperty("grant").GetGuid()!=context.Grant || auth.GetProperty("fence").GetString()!=context.Fence.ToString(System.Globalization.CultureInfo.InvariantCulture))
            throw Integrity();
        if(root.GetProperty("replay").GetBoolean())
        {
            var replay=RetentionOriginalReceiptVerifier.Verify(root,context.Owner,envelope,command,bytes,commandBytes);
            await ValidateDeferredAsync(connection,transaction,cancellationToken);
            return replay;
        }
        if(context.OriginalOperationId==Guid.Empty || command.OperationId!=context.OriginalOperationId)
            return new RetainStageResult.Rejected("original-operation");
        var materialized=RetentionSnapshotMaterializer.Decode(root,context.Owner,originalWork);
        if(materialized.Authority!=context.Expected || materialized.Snapshot.CurrentFence!=context.Fence)
            return new RetainStageResult.Conflict("authority-cas");
        var a=context.Expected;
        if(envelope.ExpectedVersions[0].Version!=a.AccountVersion || envelope.ExpectedVersions[1].Version!=a.ParentVersion ||
            envelope.ExpectedVersions[3].Version!=a.ReservationVersion ||
            !envelope.InnerPayload.AsSpan().SequenceEqual(ProtectedDependencyPersistenceCodec.Encode(materialized.Snapshot.Dependencies!)))
            return new RetainStageResult.Rejected("original-snapshot-binding");
        var prepared=EntryLifecyclePlan.Prepare(materialized.Snapshot,command,materialized.Work);
        if(prepared.Plan is not {} plan || plan.Effects.Count!=0 ||
            prepared.Dependency?.Outcome is not (ProtectedDependencyOutcome.Retain or ProtectedDependencyOutcome.Hold))
            return new RetainStageResult.Rejected(prepared.Reason);
        if(!plan.IsValidFor(materialized.Snapshot,out var work,prepared.Dependency.Work) ||
            !work.TryDebit(new(StagePasses:1,CommitPasses:1),out var finalWork))return new RetainStageResult.Rejected("plan-revalidation");
        var outcome=plan.Outcome==EntryLifecycleStatus.Held?2:1;
        var state=RetentionRecordCodec.EncodeState(plan.Next);
        var resultBytes=RetentionRecordCodec.EncodeResult(new(command.OperationId,outcome,plan.Next.Version,plan.Next.Head,
            a.DependencyVersion,a.DependencyHead,materialized.Snapshot.Reservation.Remaining,finalWork));
        await using var stage=new NpgsqlCommand("""
            SELECT original_operation_id,disposition,result_bytes FROM tc_finance.stage_retain_protection_v1(
              @u,@a,@v,@op,@envelope,@command,@recoveryVersion,@authorizationVersion,@authorizationHead,@permission,
              @accountVersion,@accountHead,@writerVersion,@generation,@grant,@fence,@lifecycleVersion,@lifecycleHead,
              @parentVersion,@parentHead,@reservationVersion,@reservationHead,@dependencyVersion,@dependencyHead,@state,@result,@work,@outcome)
            """,connection,transaction);
        foreach(var (name,value) in new (string,object)[]{("u",context.Owner.UserId),("a",context.Owner.AccountId),("v",context.Owner.VenueAccountId),
            ("op",command.OperationId),("envelope",bytes),("command",commandBytes),("recoveryVersion",a.RecoveryVersion),
            ("authorizationVersion",a.AuthorizationVersion),("authorizationHead",a.AuthorizationHead),("permission",a.PermissionRevision),
            ("accountVersion",a.AccountVersion),("accountHead",a.AccountHead),("writerVersion",a.WriterAuthorityVersion),
            ("generation",context.Generation),("grant",context.Grant),("fence",context.Fence),("lifecycleVersion",a.LifecycleVersion),("lifecycleHead",a.LifecycleHead),
            ("parentVersion",a.ParentVersion),("parentHead",a.ParentHead),("reservationVersion",a.ReservationVersion),("reservationHead",a.ReservationHead),
            ("dependencyVersion",a.DependencyVersion),("dependencyHead",a.DependencyHead),("state",state),("result",resultBytes),
            ("work",RetentionRecordCodec.EncodeWork(finalWork)),("outcome",outcome)})Add(stage,name,value);
        await using(var reader=await stage.ExecuteReaderAsync(cancellationToken))
        {
            if(!await reader.ReadAsync(cancellationToken) || reader.GetGuid(0)!=command.OperationId || reader.GetInt32(1)!=1 ||
                !reader.GetFieldValue<byte[]>(2).AsSpan().SequenceEqual(resultBytes) || await reader.ReadAsync(cancellationToken))throw Integrity();
        }
        await ValidateDeferredAsync(connection,transaction,cancellationToken);
        return new RetainStageResult.Staged(command.OperationId,outcome,[..resultBytes],finalWork);
    }

    private static async Task ValidateDeferredAsync(NpgsqlConnection connection,NpgsqlTransaction transaction,CancellationToken cancellationToken)
    {
        // Validate the entire caller's pending set, including same-transaction replay.
        // A failure escapes with the transaction aborted; only success restores continuation mode.
        await using var flush=new NpgsqlCommand("SET CONSTRAINTS ALL IMMEDIATE; SET CONSTRAINTS ALL DEFERRED",connection,transaction);
        await flush.ExecuteNonQueryAsync(cancellationToken);
    }

    private static void Add(NpgsqlCommand command,string name,object value)=>command.Parameters.AddWithValue(name,value);
    private static InvalidOperationException Integrity()=>new("Original retention financial evidence requires UNKNOWN reconciliation.");
}
