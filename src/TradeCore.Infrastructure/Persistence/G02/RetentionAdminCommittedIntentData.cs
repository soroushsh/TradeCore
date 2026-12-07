namespace TradeCore.Infrastructure.Persistence.G02;

/// <summary>Explicit intent DATA bound to one complete original TACT1. Creating
/// or restoring this object establishes no identity, permission, live proof,
/// application result or execution permit. Operator Abort remains unsupported.</summary>
internal sealed class RetentionAdminCommittedIntentData
{
    private readonly RetentionAttemptStart original;

    internal Guid DecisionId { get; }
    internal RetentionAttemptStatus Target => RetentionAttemptStatus.Committed;

    private RetentionAdminCommittedIntentData(RetentionAttemptStart original, Guid decisionId)
    {
        this.original = original;
        DecisionId = decisionId;
    }

    internal static RetentionAdminCommittedIntentData CreateData(
        RetentionAttemptStart original, Guid decisionId, RetentionAttemptStatus target)
    {
        ArgumentNullException.ThrowIfNull(original);
        if (target != RetentionAttemptStatus.Committed || decisionId == Guid.Empty)
            throw new ArgumentException("A stable Committed-only intent data identity is required.");
        return new(original, decisionId);
    }

    internal void RequireSameOriginalData(RetentionAttemptStart candidate)
    {
        ArgumentNullException.ThrowIfNull(candidate);
        // Full original bytes, including authority/work/deadline, are the binding.
        // A digest, matching owned IDs or reference equality is not sufficient.
        if (!original.Encode().AsSpan().SequenceEqual(candidate.Encode()))
            throw new ArgumentException("Intent data belongs to a different original attempt.");
    }
}
