using System.Text.Json;
using Npgsql;
using TradeCore.Application.FinancialArithmetic.Envelopes;

namespace TradeCore.Infrastructure.Persistence.G02;

// Only these hosts capture live proof. Projection assessment remains DATA;
// neither a SQL digest predicate nor a decoded audit is positive authority.
internal static class IsolatedRetentionOriginalProof
{
    internal sealed record CaptureData(RetainStageResult.Replay? Receipt,RetentionUncertainty Failure);

    internal static async Task<CaptureData> CaptureAsync(IsolatedPaperTestConnection boundary,
        NpgsqlTransaction transaction, TrustedRetentionResolutionIdentity current, RetentionAttemptStart original,
        RetentionAdminHistoryData? history, WriterCodecBudget budget, bool admin, CancellationToken cancellationToken)
    {
        await boundary.VerifyAsync(transaction,cancellationToken);
        await Execute("SAVEPOINT current_original_proof");
        try
        {
            var decision=history?.DecisionData?.DecisionId ?? Guid.Empty;
            if(admin && decision==Guid.Empty)throw Invalid();
            var sql=admin
                ? "SELECT tc_finance.retention_admin_application_receipt_v1(@u,@a,@v,@rid,@envelope,@command,@start,@attempt,@decision)::text"
                : "SELECT tc_finance.resolve_retention_attempt_v1(@u,@a,@v,@rid,@envelope,@command)::text";
            await using var query=Create(sql,boundary,transaction,current,original);
            query.Parameters.AddWithValue("decision",decision);
            var raw=(string?)await query.ExecuteScalarAsync(cancellationToken) ?? throw Invalid();
            using(var projection=JsonDocument.Parse(raw.Length<=RetentionAdminApplicationEvidence.MaximumProjectionCharacters?raw:throw Invalid()))
            {
                if(!projection.RootElement.GetProperty("replay").GetBoolean())
                {
                    await Execute("RELEASE SAVEPOINT current_original_proof");
                    return new(null,RetentionUncertainty.MissingReceipt);
                }
                if(projection.RootElement.GetProperty("sameTransaction").GetBoolean())
                {
                    await Execute("RELEASE SAVEPOINT current_original_proof");
                    return new(null,RetentionUncertainty.ProvisionalReceipt);
                }
            }
            var result=AssessProjectionData(raw,current,original,history,budget,admin);
            await Execute("RELEASE SAVEPOINT current_original_proof");
            return new(result,RetentionUncertainty.None);
        }
        catch(Exception error) when(error is ArgumentException or InvalidOperationException or JsonException or FormatException or KeyNotFoundException or PostgresException)
        {
            // Only the failed read is undone. Previously established independent
            // invalidation survives; failure never becomes positive evidence.
            await Execute("ROLLBACK TO SAVEPOINT current_original_proof; RELEASE SAVEPOINT current_original_proof");
            return new(null,RetentionUncertainty.InfrastructureFailure);
        }
        async Task Execute(string sql)
        {
            await using var query=new NpgsqlCommand(sql,boundary.Connection,transaction);
            await query.ExecuteNonQueryAsync(cancellationToken);
        }
    }

    internal static RetainStageResult.Replay AssessProjectionData(string raw,TrustedRetentionResolutionIdentity current,
        RetentionAttemptStart original,RetentionAdminHistoryData? history,WriterCodecBudget budget,bool admin)
    {
        if(raw.Length is <2 or >RetentionAdminApplicationEvidence.MaximumProjectionCharacters || current.Owner!=original.Context.Owner)
            throw Invalid();
        if(admin)
        {
            var stored=history?.DecisionData ?? throw Invalid();
            var intent=RetentionAdminCommittedIntentData.CreateData(original,stored.DecisionId,RetentionAttemptStatus.Committed);
            var candidate=RetentionAdminApplicationEvidence.AssessProjectionData(raw,current,original,intent,budget);
            if(!candidate.EncodeCandidateAuditData().AsSpan().SequenceEqual(stored.Encode()))throw Invalid();
            var observation=RetentionOutcomeRecordCodec.Decode(original,stored.OriginalObservation.ToArray());
            return new(original.Context.OriginalOperationId,observation.Payload);
        }
        using var document=JsonDocument.Parse(raw);var root=document.RootElement;var authority=root.GetProperty("authority");
        if(current.Principal==Guid.Empty || current.Deployment==Guid.Empty || current.Writer==Guid.Empty ||
            authority.GetProperty("principal").GetGuid()!=current.Principal || authority.GetProperty("deployment").GetGuid()!=current.Deployment ||
            authority.GetProperty("writer").GetGuid()!=current.Writer || !root.GetProperty("replay").GetBoolean() ||
            root.GetProperty("sameTransaction").GetBoolean())throw Invalid();
        var owner=current.Owner;var command=RetentionRecordCodec.DecodeCommand(original.Command.ToArray());
        var envelope=WriterEnvelopeCodec.Decode(original.Envelope.AsSpan(),new(owner.UserId,owner.AccountId,owner.VenueAccountId),budget);
        var receipt=RetentionOriginalReceiptVerifier.Verify(root,owner,envelope,command,original.Envelope.ToArray(),original.Command.ToArray());
        if(!RetentionSnapshotMaterializer.Covers(RetentionRecordCodec.DecodeResult(receipt.Result.ToArray()).Work,original.Work))throw Invalid();
        if(history?.DecisionData is { } storedDecision)
        {
            var stored=RetentionOutcomeRecordCodec.Decode(original,storedDecision.OriginalObservation.ToArray());
            if(!stored.Payload.AsSpan().SequenceEqual(receipt.Result.AsSpan()))throw Invalid();
        }
        return receipt;
    }

    internal static async Task<RetentionAdminHistoryData> InvalidateAsync(IsolatedPaperTestConnection boundary,
        NpgsqlTransaction transaction,TrustedRetentionResolutionIdentity current,RetentionAttemptStart original,
        RetentionAdminHistoryData before,CancellationToken cancellationToken)
    {
        await boundary.VerifyAsync(transaction,cancellationToken);
        await using var query=Create("SELECT tc_finance.retention_original_unestablished_v2(@u,@a,@v,@operation,@envelope,@command,@start,@attempt)::text",
            boundary,transaction,current,original);
        var raw=(string?)await query.ExecuteScalarAsync(cancellationToken) ?? throw Invalid();
        if(raw.Length is <2 or >2_097_152)throw Invalid();
        using var document=JsonDocument.Parse(raw);
        var after=IsolatedRetentionAdminApplication.ReadHistoryData(document.RootElement,original);
        RetentionAdminApplicationRules.RequirePostDecisionCompletionData(before,after);
        if(after.Status!=RetentionAttemptStatus.Unknown)throw Invalid();
        return after;
    }

    private static NpgsqlCommand Create(string sql,IsolatedPaperTestConnection boundary,NpgsqlTransaction transaction,
        TrustedRetentionResolutionIdentity current,RetentionAttemptStart original)
    {
        var owner=current.Owner;var command=RetentionRecordCodec.DecodeCommand(original.Command.ToArray());
        var query=new NpgsqlCommand(sql,boundary.Connection,transaction);
        foreach(var (name,value) in new (string,object)[]{("u",owner.UserId),("a",owner.AccountId),("v",owner.VenueAccountId),
            ("rid",command.Order.Receipt.Identity.ReservationId),("operation",original.Context.OriginalOperationId),
            ("envelope",original.Envelope.ToArray()),("command",original.Command.ToArray()),("start",original.Encode()),("attempt",original.AttemptId)})
            query.Parameters.AddWithValue(name,value);
        return query;
    }
    private static InvalidOperationException Invalid()=>new("Complete current original evidence is not established.");
}
