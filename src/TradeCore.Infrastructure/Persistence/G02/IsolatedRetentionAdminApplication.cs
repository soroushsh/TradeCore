using System.Text.Json;
using Npgsql;
using TradeCore.Application.FinancialArithmetic.Envelopes;

namespace TradeCore.Infrastructure.Persistence.G02;

internal enum RetentionAdminApplicationResultKind { AppliedCommitted,ExactDecisionReplay,DecisionConflict,UnknownCommit }

// Operational acknowledgement only. Never an execution permit or hold release.
internal sealed record RetentionAdminApplicationResult(RetentionAdminApplicationResultKind Kind,Guid DecisionId,
    RetentionAttemptStatus? AcknowledgedStatus)
{
    // On acknowledgement this is the immutable stored O's identity, including
    // conflict responses. UNKNOWN has no acknowledged historical identity.
    internal Guid? AppliedDecisionId=>Kind==RetentionAdminApplicationResultKind.UnknownCommit?null:DecisionId;
    internal string? HistoricalApplicationResult=>Kind==RetentionAdminApplicationResultKind.UnknownCommit?null:"AppliedCommitted";
    internal string? CurrentDisposition=>AcknowledgedStatus switch
    { RetentionAttemptStatus.Committed=>"CommittedHeld",RetentionAttemptStatus.Unknown=>"UnknownHeld",_=>null };
    internal bool Replay=>Kind==RetentionAdminApplicationResultKind.ExactDecisionReplay;
    internal bool TransitionEligible=>false; // An acknowledged O never authorizes another transition.
}

/// <summary>Unregistered isolated ADMIN host. Receives intent DATA, captures the
/// actual current authority and complete prior proof itself, and reports success
/// only after its own operational transaction COMMIT acknowledgement.</summary>
internal static class IsolatedRetentionAdminApplication
{
    internal static async Task<RetentionAdminApplicationResult> ApplyAsync(IsolatedPaperTestConnection boundary,
        TrustedRetentionResolutionIdentity current,RetentionAttemptStart original,RetentionAdminCommittedIntentData intent,
        WriterCodecBudget queryBudget,CancellationToken cancellationToken=default)
    {
        ArgumentNullException.ThrowIfNull(boundary);ArgumentNullException.ThrowIfNull(current);
        ArgumentNullException.ThrowIfNull(original);ArgumentNullException.ThrowIfNull(intent);ArgumentNullException.ThrowIfNull(queryBudget);
        intent.RequireSameOriginalData(original);
        if(current.Owner!=original.Context.Owner)throw Invalid();
        var db=boundary.Connection;
        var tx=await boundary.BeginSerializableAsync(cancellationToken);
        var uncertainCommit=false;
        try
        {
            // Validate asserted expected identity before probe can invalidate an
            // existing decision. DATA never supplies this actual authority.
            await using(var auth=Command("SELECT tc_finance.retention_admin_application_authority_v1(@u,@a,@v)::text"))
            {
                var raw=(string?)await auth.ExecuteScalarAsync(cancellationToken) ?? throw Invalid();
                using var document=JsonDocument.Parse(raw);RequireAuthority(document.RootElement,current);
            }
            var before=await Read("SELECT tc_finance.retention_admin_decision_probe_v1(@u,@a,@v,@operation,@envelope,@command,@start,@attempt,@decision)::text");
            RetentionAdminHistoryData after;
            RetentionAdminApplicationResultKind kind;
            if(before.Request=="Prepare")
            {
                // This private local capture has no caller-supplied actor/proof
                // path. Accepted A3 assessment supplies DATA only, consumed here
                // in the actual same SERIALIZABLE connection and transaction.
                await boundary.VerifyAsync(tx,cancellationToken);
                RetentionAdminCommittedAuditAssessment candidate;
                await using(var proof=Command("SELECT tc_finance.retention_admin_application_receipt_v1(@u,@a,@v,@rid,@envelope,@command,@start,@attempt,@decision)::text"))
                {
                    var raw=(string?)await proof.ExecuteScalarAsync(cancellationToken) ?? throw Invalid();
                    candidate=RetentionAdminApplicationEvidence.AssessProjectionData(raw,current,original,intent,queryBudget);
                }
                if(RetentionAdminApplicationRules.EvaluateDecisionData(before.History,candidate,
                    RetentionAdminAnchorData.MatchingPrior).Request!=RetentionAdminRequestData.FirstApplicationPrepared)throw Invalid();
                var applied=await Read("SELECT tc_finance.apply_retention_admin_committed_v1(@u,@a,@v,@rid,@operation,@envelope,@command,@start,@attempt,@decision,@audit)::text",candidate.EncodeCandidateAuditData());
                if(applied.Request!="AppliedCommitted")throw Invalid();
                after=applied.History;
                RetentionAdminApplicationRules.RequireFirstApplicationCompletionData(before.History,after,candidate);
                kind=RetentionAdminApplicationResultKind.AppliedCommitted;
            }
            else
            {
                after=before.History;
                if(after.DecisionData is null)throw Invalid();
                // Replay/conflict must establish the same complete original P
                // as first application. The SQL probe is only a locked DATA
                // projection; digest equality cannot acknowledge current T.
                var proof=await IsolatedRetentionOriginalProof.CaptureAsync(boundary,tx,current,original,
                    after,queryBudget,true,cancellationToken);
                if(proof.Receipt is null)
                    after=await IsolatedRetentionOriginalProof.InvalidateAsync(boundary,tx,current,original,after,cancellationToken);
                RetentionAdminApplicationRules.RequirePostDecisionCompletionData(before.History,after);
                var storedDecision=after.DecisionData ?? throw Invalid();
                kind=before.Request switch
                {
                    "ExactDecisionReplay" when storedDecision.DecisionId==intent.DecisionId=>RetentionAdminApplicationResultKind.ExactDecisionReplay,
                    "DecisionConflict" when storedDecision.DecisionId!=intent.DecisionId=>RetentionAdminApplicationResultKind.DecisionConflict,
                    _=>throw Invalid()
                };
            }
            await boundary.VerifyAsync(tx,cancellationToken);
            try { await tx.CommitAsync(cancellationToken); }
            catch
            {
                // The original decision is retained. No query or application
                // retry follows an uncertain acknowledgement on this boundary.
                uncertainCommit=true;
                return new(RetentionAdminApplicationResultKind.UnknownCommit,intent.DecisionId,null);
            }
            return new(kind,after.DecisionData!.DecisionId,after.Status);
        }
        finally
        {
            try { await tx.DisposeAsync(); }
            catch when(uncertainCommit) { /* Disposal cannot turn UNKNOWN into a false result. */ }
        }

        NpgsqlCommand Command(string sql,byte[]? audit=null)
        {
            var owner=current.Owner;var command=RetentionRecordCodec.DecodeCommand(original.Command.ToArray());
            var query=new NpgsqlCommand(sql,db,tx);
            foreach(var (name,value) in new (string,object)[]{("u",owner.UserId),("a",owner.AccountId),("v",owner.VenueAccountId),
                ("rid",command.Order.Receipt.Identity.ReservationId),("operation",original.Context.OriginalOperationId),
                ("envelope",original.Envelope.ToArray()),("command",original.Command.ToArray()),("start",original.Encode()),
                ("attempt",original.AttemptId),("decision",intent.DecisionId)})query.Parameters.AddWithValue(name,value);
            if(audit is not null)query.Parameters.AddWithValue("audit",audit);
            return query;
        }
        async Task<(string Request,RetentionAdminHistoryData History)> Read(string sql,byte[]? audit=null)
        {
            await using var query=Command(sql,audit);
            var raw=(string?)await query.ExecuteScalarAsync(cancellationToken) ?? throw Invalid();
            if(raw.Length is <2 or >2_097_152)throw Invalid();
            using var document=JsonDocument.Parse(raw);var root=document.RootElement;
            RequireAuthority(root.GetProperty("authority"),current);
            return(root.GetProperty("request").GetString() ?? throw Invalid(),ReadHistoryData(root.GetProperty("history"),original));
        }
    }

    // Untrusted DATA parser; does not open a transaction or confer acceptance.
    internal static RetentionAdminHistoryData ReadHistoryData(JsonElement root,RetentionAttemptStart original)
    {
        var array=root.GetProperty("facts");
        if(array.ValueKind!=JsonValueKind.Array || array.GetArrayLength() is <1 or >11)throw Invalid();
        var facts=new List<RetentionAdminHistoryData.FactInput>();
        foreach(var fact in array.EnumerateArray())
        {
            var encoded=fact.GetProperty("evidence").GetString() ?? throw Invalid();
            // Largest original start, including PostgreSQL base64 line breaks.
            // Validate before allocating decoded caller-sized evidence.
            if(encoded.Length is <1 or >200_000)throw Invalid();
            facts.Add(new(fact.GetProperty("ordinal").GetInt32(),(RetentionAttemptFactKind)fact.GetProperty("kind").GetInt32(),
                Convert.FromBase64String(encoded)));
        }
        return RetentionAdminHistoryData.CaptureData(original,(RetentionAttemptStatus)root.GetProperty("status").GetInt32(),
            root.GetProperty("held").GetBoolean(),facts.ToArray());
    }
    private static void RequireAuthority(JsonElement authority,TrustedRetentionResolutionIdentity current)
    {
        if(current.Principal==Guid.Empty || current.Deployment==Guid.Empty || current.Writer==Guid.Empty ||
            authority.GetProperty("principal").GetGuid()!=current.Principal || authority.GetProperty("deployment").GetGuid()!=current.Deployment ||
            authority.GetProperty("writer").GetGuid()!=current.Writer ||
            authority.GetProperty("actorDatabaseLogin").GetString()!="tradecore_financial_test_operator" ||
            authority.GetProperty("authorityPurpose").GetString()!=RetentionAdminCommittedAuditAssessment.CandidateApplicationPurpose)throw Invalid();
    }
    private static InvalidOperationException Invalid()=>new("Current owned administrative application and original completion are not established.");
}
