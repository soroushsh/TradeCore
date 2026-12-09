using System.Text.Json;
using Npgsql;
using TradeCore.Application.FinancialArithmetic.Envelopes;

namespace TradeCore.Infrastructure.Persistence.G02;

internal sealed record IsolatedRetentionOutcomeResult(bool Acknowledged,string? Request,RetentionAttemptStatus? Status,
    bool ObservationStoredThisCall,bool HasHistoricalApplication)
{
    internal string? HistoricalApplicationResult=>Acknowledged && HasHistoricalApplication?"AppliedCommitted":null;
    internal string? CurrentDisposition=>!Acknowledged || !HasHistoricalApplication?null:
        Status==RetentionAttemptStatus.Committed?"CommittedHeld":"UnknownHeld";
    internal bool TransitionEligible=>false;
}

// Explicit isolated operational host. No byte-input positive proof, financial
// execution/permit, retry, owner Abort, or hold/work/attempt/deadline release.
internal static class IsolatedRetentionOutcome
{
    internal static async Task<IsolatedRetentionOutcomeResult> ObserveWholeRollbackAsync(IsolatedPaperTestConnection boundary,
        TrustedRetentionResolutionIdentity current,IsolatedRetentionAttempt.OneUsePermit invocation,Guid observation,
        CancellationToken cancellationToken=default)
    {
        ArgumentNullException.ThrowIfNull(invocation);
        if(observation==Guid.Empty)throw Invalid();
        var original=await invocation.AcknowledgeWholeRollbackAsync(cancellationToken);
        var record=RetentionOutcomeRecordCodec.Encode(original,new(observation,RetentionAttemptFactKind.WholeRollback,
            RetentionAttemptObservation.ProvenWholeRollback,RetentionUncertainty.None,[]));
        return await ObserveAsync(boundary,current,original,observation,record,null,cancellationToken);
    }

    internal static Task<IsolatedRetentionOutcomeResult> ObserveUncertaintyAsync(IsolatedPaperTestConnection boundary,
        TrustedRetentionResolutionIdentity current,RetentionAttemptStart original,Guid observation,RetentionUncertainty reason,
        CancellationToken cancellationToken=default)
        =>ObserveAsync(boundary,current,original,observation,RetentionOutcomeEvidence.Uncertain(original,observation,reason).Encode(),null,cancellationToken);

    internal static Task<IsolatedRetentionOutcomeResult> InspectOriginalReceiptAsync(IsolatedPaperTestConnection boundary,
        TrustedRetentionResolutionIdentity current,RetentionAttemptStart original,Guid observation,WriterCodecBudget budget,
        CancellationToken cancellationToken=default)
    {
        ArgumentNullException.ThrowIfNull(budget);
        return ObserveAsync(boundary,current,original,observation,null,budget,cancellationToken);
    }

    private static async Task<IsolatedRetentionOutcomeResult> ObserveAsync(IsolatedPaperTestConnection boundary,
        TrustedRetentionResolutionIdentity current,RetentionAttemptStart original,Guid observation,byte[]? uncertainty,
        WriterCodecBudget? budget,CancellationToken cancellationToken)
    {
        ArgumentNullException.ThrowIfNull(boundary);ArgumentNullException.ThrowIfNull(current);ArgumentNullException.ThrowIfNull(original);
        if(observation==Guid.Empty || current.Owner!=original.Context.Owner)throw Invalid();
        var db=boundary.Connection;var tx=await boundary.BeginSerializableAsync(cancellationToken);var uncertainCommit=false;
        try
        {
            await using(var query=Command("SELECT tc_finance.retention_attempt_authority_v1(@u,@a,@v)::text"))
            {
                using var auth=JsonDocument.Parse((string?)await query.ExecuteScalarAsync(cancellationToken) ?? throw Invalid());
                RequireAuthority(auth.RootElement,current);
            }
            // Every path, including supplied old/conflicting uncertainty, first
            // establishes current original P when O exists. SQL anchor DATA is
            // necessary but is never a substitute for complete canonical proof.
            await using var probe=Command("SELECT tc_finance.observe_retention_admin_aware_v1(@u,@a,@v,@op,@envelope,@start,@command,@observation)::text");
            probe.Parameters.AddWithValue("observation",NpgsqlTypes.NpgsqlDbType.Bytea,DBNull.Value);
            var preflight=(string?)await probe.ExecuteScalarAsync(cancellationToken) ?? throw Invalid();
            if(preflight.Length is <2 or >4_194_304)throw Invalid();
            using var checkedProbe=JsonDocument.Parse(preflight);var checkedRoot=checkedProbe.RootElement;
            RequireAuthority(checkedRoot.GetProperty("authority"),current);
            var beforeProbe=IsolatedRetentionAdminApplication.ReadHistoryData(checkedRoot.GetProperty("before"),original);
            var afterProbe=IsolatedRetentionAdminApplication.ReadHistoryData(checkedRoot.GetProperty("history"),original);
            RetainStageResult.Replay? live=null;
            var failure=RetentionUncertainty.InfrastructureFailure;
            var originalEstablished=false;
            if(beforeProbe.DecisionData is not null)
            {
                RetentionAdminApplicationRules.RequirePostDecisionCompletionData(beforeProbe,afterProbe);
                var captured=await IsolatedRetentionOriginalProof.CaptureAsync(boundary,tx,current,original,afterProbe,
                    budget ?? new WriterCodecBudget(WriterEnvelopeCodec.OperationWork),false,cancellationToken);
                live=captured.Receipt;failure=captured.Failure;
                originalEstablished=live is not null;
                if(!originalEstablished)
                    afterProbe=await IsolatedRetentionOriginalProof.InvalidateAsync(boundary,tx,current,original,afterProbe,cancellationToken);
            }
            else if(uncertainty is null)
            {
                var captured=await IsolatedRetentionOriginalProof.CaptureAsync(boundary,tx,current,original,null,budget!,false,cancellationToken);
                live=captured.Receipt;failure=captured.Failure;
            }
            var record=uncertainty ?? (live is not null
                ? RetentionOutcomeRecordCodec.Encode(original,new(observation,RetentionAttemptFactKind.VerifiedReceipt,
                    RetentionAttemptObservation.OriginalCommittedReceipt,RetentionUncertainty.None,live.Result))
                : RetentionOutcomeEvidence.Uncertain(original,observation,failure).Encode());
            await boundary.VerifyAsync(tx,cancellationToken);
            await using var observe=Command("SELECT tc_finance.observe_retention_admin_aware_v1(@u,@a,@v,@op,@envelope,@start,@command,@observation)::text");
            observe.Parameters.AddWithValue("observation",record);
            var projection=(string?)await observe.ExecuteScalarAsync(cancellationToken) ?? throw Invalid();
            if(projection.Length is <2 or >4_194_304)throw Invalid();
            using var result=JsonDocument.Parse(projection);var value=result.RootElement;RequireAuthority(value.GetProperty("authority"),current);
            RetentionAttemptRepository.OneUsePermit.ValidateProjection(original,value.GetProperty("originalDeadline").GetDateTimeOffset(),
                value.GetProperty("originalStarted").GetDateTimeOffset(),value.GetProperty("originalCodec").GetInt64(),value.GetProperty("attempt").GetGuid());
            var before=IsolatedRetentionAdminApplication.ReadHistoryData(value.GetProperty("before"),original);
            var after=IsolatedRetentionAdminApplication.ReadHistoryData(value.GetProperty("history"),original);
            var request=value.GetProperty("request").GetString() ?? throw Invalid();
            if(before.DecisionData is not null)
            {
                RetentionAdminApplicationRules.RequirePostDecisionCompletionData(before,after);
                var expected=RetentionAdminApplicationRules.EvaluatePostDecisionObservationData(before,record,
                    originalEstablished && value.GetProperty("anchorsMatching").GetBoolean()?RetentionAdminAnchorData.MatchingPrior:RetentionAdminAnchorData.Contradictory);
                if(request!=expected.Request.ToString() || after.Status!=expected.ProposedStatus)throw Invalid();
            }
            else if(request!="BeforeDecision" || after.DecisionData is not null)throw Invalid();
            var stored=before.DecisionData is null && after.Facts.Any(f=>before.At(f.Ordinal) is null && f.Evidence.AsSpan().SequenceEqual(record));
            await boundary.VerifyAsync(tx,cancellationToken);
            try { await tx.CommitAsync(cancellationToken); }
            catch { uncertainCommit=true;return new(false,null,null,false,false); }
            return new(true,request,after.Status,stored,after.DecisionData is not null);
        }
        finally
        {
            try { await tx.DisposeAsync(); }
            catch when(uncertainCommit) { /* Preserve UNKNOWN; never synthesize acknowledgement. */ }
        }

        NpgsqlCommand Command(string sql)
        {
            var command=RetentionRecordCodec.DecodeCommand(original.Command.ToArray());var owner=current.Owner;
            var query=new NpgsqlCommand(sql,db,tx);
            foreach(var (name,value) in new (string,object)[]{("u",owner.UserId),("a",owner.AccountId),("v",owner.VenueAccountId),
                ("rid",command.Order.Receipt.Identity.ReservationId),("op",original.Context.OriginalOperationId),
                ("envelope",original.Envelope.ToArray()),("command",original.Command.ToArray()),("start",original.Encode())})query.Parameters.AddWithValue(name,value);
            return query;
        }
    }
    private static void RequireAuthority(JsonElement authority,TrustedRetentionResolutionIdentity current)
    {
        if(current.Principal==Guid.Empty || current.Deployment==Guid.Empty || current.Writer==Guid.Empty ||
            authority.GetProperty("principal").GetGuid()!=current.Principal || authority.GetProperty("deployment").GetGuid()!=current.Deployment ||
            authority.GetProperty("writer").GetGuid()!=current.Writer)throw Invalid();
    }
    private static InvalidOperationException Invalid()=>new("Current owned original observation and completion are not established.");
}
