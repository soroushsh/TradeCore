namespace TradeCore.Infrastructure.Persistence.G02;

/// <summary>Bounded candidate TAOD1 DATA only. A syntactically valid observation
/// and claimed login do not authenticate an operator, verify a prior committed
/// receipt or establish the immutable AppliedCommitted result. Only the future
/// live application boundary may establish those facts.</summary>
internal sealed class RetentionAdminCommittedAuditAssessment
{
    private readonly RetentionOperatorDecisionRecord candidate;

    internal const string CandidateApplicationPurpose = "g02.retention.operator-application.v1";
    internal const string Classification = "candidate-data-pending-live-authorization-and-application";
    internal Guid DecisionId => candidate.DecisionId;
    internal string ClaimedActorDatabaseLogin => candidate.ActorDatabaseLogin;

    private RetentionAdminCommittedAuditAssessment(RetentionOperatorDecisionRecord candidate)
        => this.candidate = candidate;

    internal static RetentionAdminCommittedAuditAssessment AssessData(
        RetentionAdminCommittedIntentData intent, RetentionAttemptStart original,
        string claimedActorDatabaseLogin, byte[] originalObservationData)
    {
        ArgumentNullException.ThrowIfNull(intent);
        intent.RequireSameOriginalData(original);
        // Reuse the accepted grammar and preallocation bounds without adding a
        // codec, proof constructor, authority check, audit store or state writer.
        return new(RetentionOperatorDecisionRecord.CreateData(original, intent.DecisionId,
            claimedActorDatabaseLogin, RetentionAttemptStatus.Committed, originalObservationData));
    }

    internal byte[] EncodeCandidateAuditData() => candidate.Encode();
}
