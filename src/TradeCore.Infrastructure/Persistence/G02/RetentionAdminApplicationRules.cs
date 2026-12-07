namespace TradeCore.Infrastructure.Persistence.G02;

// These categories describe supplied data, never authenticated live evidence.
internal enum RetentionAdminAnchorData { MatchingPrior = 1, Missing = 2, Provisional = 3, Contradictory = 4 }
internal enum RetentionAdminRequestData
{
    FirstApplicationPrepared, FirstApplicationRejected, ExactDecisionReplay, DecisionConflict,
    OldObservation, ObservationConflict, NotStoredAfterDecision, NewInvalidatingObservation, MalformedObservation
}

/// <summary>Offline proposal only. No result here means AppliedCommitted, grants
/// permission, changes state or proves operational commit. Live authorization,
/// original evidence, locks and transaction-event guards remain mandatory.</summary>
internal sealed record RetentionAdminPlanData(
    RetentionAdminRequestData Request, RetentionAttemptStatus ProposedStatus,
    bool ExistingDecisionData, bool ExactReplay, bool RequiresInvalidation)
{
    internal const string Classification = "data-plan-pending-live-boundary-validation-and-commit";
}

internal static class RetentionAdminApplicationRules
{
    internal static RetentionAdminPlanData EvaluateDecisionData(RetentionAdminHistoryData history,
        RetentionAdminCommittedAuditAssessment candidate, RetentionAdminAnchorData anchors)
    {
        ArgumentNullException.ThrowIfNull(history);
        ArgumentNullException.ThrowIfNull(candidate);
        RequireAnchorCategory(anchors);
        var bytes = candidate.EncodeCandidateAuditData();
        RetentionOperatorDecisionRecord decision;
        try { decision = RetentionOperatorDecisionRecord.DecodeData(history.Original, bytes); }
        catch (ArgumentException) when (history.DecisionData is not null)
        {
            return Plan(history, anchors, RetentionAdminRequestData.DecisionConflict);
        }
        if (history.DecisionData is not null)
        {
            var exact = history.DecisionData.Encode().AsSpan().SequenceEqual(bytes);
            return Plan(history, anchors, exact ? RetentionAdminRequestData.ExactDecisionReplay :
                RetentionAdminRequestData.DecisionConflict, exact);
        }
        var proof = RetentionOutcomeRecordCodec.Decode(history.Original, decision.OriginalObservation.ToArray());
        var conflictingOldPositive = history.Facts.Where(f => f.Ordinal is >= 1 and <= 8)
            .Select(f => RetentionOutcomeRecordCodec.Decode(history.Original, f.Evidence.ToArray()))
            .Any(o => o.Kind == RetentionAttemptFactKind.WholeRollback ||
                (o.Kind == RetentionAttemptFactKind.VerifiedReceipt && !o.Payload.AsSpan().SequenceEqual(proof.Payload.AsSpan())));
        var ready = history.Status == RetentionAttemptStatus.Unknown && history.Held &&
            history.OrdinaryCount >= 1 && anchors == RetentionAdminAnchorData.MatchingPrior && !conflictingOldPositive &&
            !history.Facts.Any(f => f.Ordinal != 0 && ObservationId(history, f) == decision.DecisionId);
        return new(ready ? RetentionAdminRequestData.FirstApplicationPrepared : RetentionAdminRequestData.FirstApplicationRejected,
            ready ? RetentionAttemptStatus.Committed : history.Status, false, false, false);
    }

    internal static RetentionAdminPlanData EvaluatePostDecisionObservationData(RetentionAdminHistoryData history,
        byte[]? observationData, RetentionAdminAnchorData anchors)
    {
        ArgumentNullException.ThrowIfNull(history);
        RequireAnchorCategory(anchors);
        if (history.DecisionData is null) throw new ArgumentException("Decision history DATA required.");
        RetentionStoredObservation observation;
        try
        {
            if (observationData is null) throw new ArgumentException("Missing observation DATA.");
            observation = RetentionOutcomeRecordCodec.Decode(history.Original, observationData);
        }
        catch (ArgumentException)
        {
            // Invalid caller bytes cannot supply proof. Separately described
            // current-anchor invalidation must survive this rejection plan.
            return Plan(history, anchors, RetentionAdminRequestData.MalformedObservation);
        }
        // Compare the validated detached record, never re-read mutable caller
        // bytes after Decode has captured and checked its canonical image.
        var canonicalObservation = RetentionOutcomeRecordCodec.Encode(history.Original, observation);
        var old = history.Facts.FirstOrDefault(f => f.Ordinal != 0 && ObservationId(history, f) == observation.ObservationId);
        if (old is not null)
            return Plan(history, anchors, old.Evidence.AsSpan().SequenceEqual(canonicalObservation) ?
                RetentionAdminRequestData.OldObservation : RetentionAdminRequestData.ObservationConflict);
        var prior = RetentionOutcomeRecordCodec.Decode(history.Original, history.DecisionData.OriginalObservation.ToArray());
        var matching = observation.Kind == RetentionAttemptFactKind.VerifiedReceipt &&
            observation.Payload.AsSpan().SequenceEqual(prior.Payload.AsSpan());
        return Plan(history, anchors, matching ? RetentionAdminRequestData.NotStoredAfterDecision :
            RetentionAdminRequestData.NewInvalidatingObservation, invalidateObservation: !matching);
    }

    // Structural before/after checks cannot prove that a real U->T event and
    // insertion occurred in one transaction. Each live transition/insertion
    // still needs its separate deferred SQL event obligation and authority.
    internal static void RequireFirstApplicationCompletionData(RetentionAdminHistoryData before,
        RetentionAdminHistoryData after, RetentionAdminCommittedAuditAssessment candidate)
    {
        ArgumentNullException.ThrowIfNull(before); ArgumentNullException.ThrowIfNull(after);
        RequireSameOriginal(before, after);
        if (before.DecisionData is not null ||
            EvaluateDecisionData(before, candidate, RetentionAdminAnchorData.MatchingPrior).Request != RetentionAdminRequestData.FirstApplicationPrepared ||
            after.Status != RetentionAttemptStatus.Committed || !after.Held || after.DecisionData is null ||
            !after.DecisionData.Encode().AsSpan().SequenceEqual(candidate.EncodeCandidateAuditData()) ||
            after.Facts.Length != before.Facts.Length + 1) throw InvalidCompletion();
        RequirePreservedFacts(before, after);
    }

    internal static void RequirePostDecisionCompletionData(RetentionAdminHistoryData before, RetentionAdminHistoryData after)
    {
        ArgumentNullException.ThrowIfNull(before); ArgumentNullException.ThrowIfNull(after);
        RequireSameOriginal(before, after);
        if (before.DecisionData is null || after.DecisionData is null || !after.Held ||
            (before.Status == RetentionAttemptStatus.Unknown && after.Status != RetentionAttemptStatus.Unknown) ||
            after.OrdinaryCount != before.OrdinaryCount) throw InvalidCompletion();
        RequirePreservedFacts(before, after);
        // Only a first canonical safety9 may be added, never another ordinary
        // observation or audit. Capture has already validated its grammar/bounds.
        var additions = after.Facts.Where(f => before.At(f.Ordinal) is null).ToArray();
        if (additions.Length > 1 || additions.Any(f => f.Ordinal != 9 ||
            after.Status != RetentionAttemptStatus.Unknown)) throw InvalidCompletion();
    }

    private static RetentionAdminPlanData Plan(RetentionAdminHistoryData history, RetentionAdminAnchorData anchors,
        RetentionAdminRequestData request, bool exact = false, bool invalidateObservation = false)
    {
        var invalidate = history.Status == RetentionAttemptStatus.Committed &&
            (anchors != RetentionAdminAnchorData.MatchingPrior || invalidateObservation);
        return new(request, invalidate ? RetentionAttemptStatus.Unknown : history.Status, true, exact, invalidate);
    }

    private static Guid ObservationId(RetentionAdminHistoryData history, RetentionAdminHistoryData.FactData fact)
        => fact.Ordinal switch
        {
            >= 1 and <= 8 => RetentionOutcomeRecordCodec.Decode(history.Original, fact.Evidence.ToArray()).ObservationId,
            9 => new Guid(fact.Evidence.AsSpan().Slice(38, 16), bigEndian: true),
            10 => history.DecisionData!.DecisionId,
            _ => throw InvalidCompletion()
        };

    private static void RequireAnchorCategory(RetentionAdminAnchorData anchors)
    {
        if (!Enum.IsDefined(anchors)) throw new ArgumentException("Closed anchor DATA category required.");
    }

    private static void RequireSameOriginal(RetentionAdminHistoryData before, RetentionAdminHistoryData after)
    {
        if (!before.Original.Encode().AsSpan().SequenceEqual(after.Original.Encode())) throw InvalidCompletion();
    }

    private static void RequirePreservedFacts(RetentionAdminHistoryData before, RetentionAdminHistoryData after)
    {
        foreach (var fact in before.Facts)
        {
            var retained = after.At(fact.Ordinal);
            if (retained is null || retained.Kind != fact.Kind ||
                !retained.Evidence.AsSpan().SequenceEqual(fact.Evidence.AsSpan())) throw InvalidCompletion();
        }
    }

    private static ArgumentException InvalidCompletion() => new("Invalid administrative completion DATA.");
}
