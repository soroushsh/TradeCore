using System.Data;
using System.Text.Json;
using Npgsql;
using TradeCore.Application.FinancialArithmetic.Envelopes;
using TradeCore.Application.FinancialArithmetic.Reservations;

namespace TradeCore.Infrastructure.Persistence.G02;

internal sealed record TrustedRetentionResolutionIdentity(ReservationOwner Owner,Guid Principal,Guid Deployment,Guid Writer);
internal abstract record RetentionReceiptObservation
{
    internal sealed record Missing:RetentionReceiptObservation;
    internal sealed record Provisional(RetainStageResult.Replay Original):RetentionReceiptObservation;
    internal sealed record Committed(RetainStageResult.Replay Original):RetentionReceiptObservation;
}

// Resolution-only reader. No snapshot/staging fallback, permit factory or
// commit/retry path is reachable here.
internal static class RetentionAttemptReceiptReader
{
    internal static Task<RetentionReceiptObservation> ReadAsync(NpgsqlConnection connection,NpgsqlTransaction transaction,
        TrustedRetentionResolutionIdentity current,RetentionAttemptStart original,WriterCodecBudget codecBudget,CancellationToken cancellationToken=default)
        =>ReadCoreAsync(connection,transaction,current,original,codecBudget,false,cancellationToken);

    // Inspection under a different, current owned administrative principal is
    // neither an explicit human decision nor a resolution/execution permission.
    internal static Task<RetentionReceiptObservation> ReadForOperatorAsync(NpgsqlConnection connection,NpgsqlTransaction transaction,
        TrustedRetentionResolutionIdentity current,RetentionAttemptStart original,WriterCodecBudget codecBudget,CancellationToken cancellationToken=default)
        =>ReadCoreAsync(connection,transaction,current,original,codecBudget,true,cancellationToken);

    private static async Task<RetentionReceiptObservation> ReadCoreAsync(NpgsqlConnection connection,NpgsqlTransaction transaction,
        TrustedRetentionResolutionIdentity current,RetentionAttemptStart original,WriterCodecBudget codecBudget,bool operatorInspection,CancellationToken cancellationToken)
    {
        ArgumentNullException.ThrowIfNull(connection);ArgumentNullException.ThrowIfNull(transaction);ArgumentNullException.ThrowIfNull(current);
        ArgumentNullException.ThrowIfNull(original);ArgumentNullException.ThrowIfNull(codecBudget);
        if(connection.State!=ConnectionState.Open || !ReferenceEquals(transaction.Connection,connection) ||
            transaction.IsolationLevel!=IsolationLevel.Serializable || System.Transactions.Transaction.Current is not null ||
            connection.Host!="localhost" || connection.Port!=5432 || connection.Database!="tradecore_paper_test" ||
            new NpgsqlConnectionStringBuilder(connection.ConnectionString).Multiplexing || current.Owner!=original.Context.Owner ||
            new[]{current.Principal,current.Deployment,current.Writer}.Any(g=>g==Guid.Empty))throw Integrity();
        var command=RetentionRecordCodec.DecodeCommand(original.Command.ToArray());var owner=current.Owner;
        var envelope=WriterEnvelopeCodec.Decode(original.Envelope.AsSpan(),new(owner.UserId,owner.AccountId,owner.VenueAccountId),codecBudget);
        var sql=operatorInspection
            ?"SELECT tc_finance.retention_operator_receipt_v1(@u,@a,@v,@rid,@envelope,@command)::text"
            :"SELECT tc_finance.resolve_retention_attempt_v1(@u,@a,@v,@rid,@envelope,@command)::text";
        await using var query=new NpgsqlCommand(sql,connection,transaction);
        foreach(var (name,value) in new (string,object)[]{("u",owner.UserId),("a",owner.AccountId),("v",owner.VenueAccountId),
            ("rid",command.Order.Receipt.Identity.ReservationId),("envelope",original.Envelope.ToArray()),("command",original.Command.ToArray())})
            query.Parameters.AddWithValue(name,value);
        var raw=(string?)await query.ExecuteScalarAsync(cancellationToken)??throw Integrity();if(raw.Length>4_194_304)throw Integrity();
        using var document=JsonDocument.Parse(raw);var root=document.RootElement;var authority=root.GetProperty("authority");
        if(authority.GetProperty("principal").GetGuid()!=current.Principal || authority.GetProperty("deployment").GetGuid()!=current.Deployment ||
            authority.GetProperty("writer").GetGuid()!=current.Writer)throw Integrity();
        if(operatorInspection && (authority.GetProperty("actorDatabaseLogin").GetString()!="tradecore_financial_test_operator" ||
            authority.GetProperty("authorityPurpose").GetString()!="g02.retention.operator-inspection.v1"))throw Integrity();
        if(!root.GetProperty("replay").GetBoolean())return new RetentionReceiptObservation.Missing();
        var replay=RetentionOriginalReceiptVerifier.Verify(root,owner,envelope,command,original.Envelope.ToArray(),original.Command.ToArray());
        if(!RetentionSnapshotMaterializer.Covers(RetentionRecordCodec.DecodeResult(replay.Result.ToArray()).Work,original.Work))throw Integrity();
        // A receipt visible only in this caller's still-uncommitted financial
        // transaction never becomes committed-outcome evidence.
        return root.GetProperty("sameTransaction").GetBoolean()
            ?new RetentionReceiptObservation.Provisional(replay):new RetentionReceiptObservation.Committed(replay);
    }
    private static InvalidOperationException Integrity()=>new("Current owned original outcome requires UNKNOWN reconciliation.");
}
