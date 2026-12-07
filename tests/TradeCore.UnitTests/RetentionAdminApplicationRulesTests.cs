using System.Security.Cryptography;
using TradeCore.Application.FinancialArithmetic.Reservations;
using TradeCore.Infrastructure.Persistence.G02;
using static TradeCore.Infrastructure.Persistence.G02.RetentionAdminHistoryData;

namespace TradeCore.UnitTests;

public sealed class RetentionAdminApplicationRulesTests
{
    private static readonly Guid DecisionId = Guid.Parse("83ccae8f-a0da-4a6d-955a-f96fa09a8831");
    private static readonly Guid SafetyId = Guid.Parse("77f1f121-c4d8-468c-8a83-98246571c02b");
    private static readonly RetentionAdminAnchorData Matching = RetentionAdminAnchorData.MatchingPrior;
    private static Guid Id(int n) => new(n, 2, 3, 4, 5, 6, 7, 8, 9, 10, 11);

    // Synthetic representation fixtures: no live proof, authentication, prior
    // commit, successful application, transaction or operational ACK is created.
    private static byte[] Receipt(RetentionAttemptStart original, Guid id, int variant = 0)
    {
        var command = RetentionRecordCodec.DecodeCommand(original.Command.ToArray());
        var result = RetentionRecordCodec.EncodeResult(new(original.Context.OriginalOperationId, 1,
            command.ExpectedVersion + 1 + variant, original.Context.OriginalOperationId,
            original.Context.Expected.DependencyVersion, original.Context.Expected.DependencyHead,
            ReservationAmounts.Zero, original.Work + new ProtectedDependencyWork(StagePasses: 1, CommitPasses: 1)));
        return RetentionOutcomeRecordCodec.Encode(original, new(id, RetentionAttemptFactKind.VerifiedReceipt,
            RetentionAttemptObservation.OriginalCommittedReceipt, RetentionUncertainty.None, [.. result]));
    }

    private static byte[] Uncertain(RetentionAttemptStart original, Guid id, bool rollback = false)
        => RetentionOutcomeRecordCodec.Encode(original, new(id,
            rollback ? RetentionAttemptFactKind.WholeRollback : RetentionAttemptFactKind.Uncertain,
            rollback ? RetentionAttemptObservation.ProvenWholeRollback : RetentionAttemptObservation.Uncertain,
            rollback ? RetentionUncertainty.None : RetentionUncertainty.Restart, []));

    private static byte[] Safety(RetentionAttemptStart original, bool exhausted = true)
        => [.. (exhausted ? "TAEX1\0"u8.ToArray() : "TACN1\0"u8.ToArray()),
            .. SHA256.HashData(original.Encode()), .. SafetyId.ToByteArray(bigEndian: true), .. new byte[32]];

    private static RetentionAdminCommittedAuditAssessment Candidate(RetentionAttemptStart original,
        Guid? id = null, string actor = "asserted_operator")
        => RetentionAdminCommittedAuditAssessment.AssessData(
            RetentionAdminCommittedIntentData.CreateData(original, id ?? DecisionId, RetentionAttemptStatus.Committed),
            original, actor, Receipt(original, Id(100)));

    private static FactInput[] Prefix(RetentionAttemptStart original, int k = 1, bool safety = false)
    {
        var facts = new List<FactInput> { new(0, RetentionAttemptFactKind.Start, original.Encode()) };
        for (var n = 1; n <= k; n++) facts.Add(new(n, RetentionAttemptFactKind.Uncertain, Uncertain(original, Id(n))));
        if (safety) facts.Add(new(9, RetentionAttemptFactKind.Exhausted, Safety(original)));
        return facts.ToArray();
    }

    private static RetentionAdminHistoryData History(RetentionAttemptStart original, FactInput[] facts,
        RetentionAttemptStatus status = RetentionAttemptStatus.Unknown, bool held = true)
        => CaptureData(original, status, held, facts);

    private static FactInput[] WithDecision(FactInput[] prefix, RetentionAdminCommittedAuditAssessment candidate)
        => [.. prefix, new(10, RetentionAttemptFactKind.OperatorDecision, candidate.EncodeCandidateAuditData())];

    [Theory]
    [InlineData(1, false)]
    [InlineData(1, true)]
    [InlineData(8, true)]
    public void FirstApplicationThenInvalidationThenPositiveReplayNeverRestores(int ordinary, bool safety)
    {
        var original = RetentionAttemptProtocolTests.Start();
        var candidate = Candidate(original);
        var prefix = Prefix(original, ordinary, safety);
        var before = History(original, prefix);
        var first = RetentionAdminApplicationRules.EvaluateDecisionData(before, candidate, Matching);
        Assert.Equal(RetentionAdminRequestData.FirstApplicationPrepared, first.Request);
        Assert.Equal(RetentionAttemptStatus.Committed, first.ProposedStatus);
        Assert.False(first.ExistingDecisionData);
        var after = History(original, WithDecision(prefix, candidate), first.ProposedStatus);
        RetentionAdminApplicationRules.RequireFirstApplicationCompletionData(before, after, candidate);
        Assert.Equal(1 + ordinary + (safety ? 1 : 0) + 1, after.Facts.Length);
        var invalidate = RetentionAdminApplicationRules.EvaluateDecisionData(after, candidate, RetentionAdminAnchorData.Contradictory);
        Assert.True(invalidate.RequiresInvalidation);
        Assert.True(invalidate.ExactReplay);
        var unknown = History(original, WithDecision(prefix, candidate), invalidate.ProposedStatus);
        RetentionAdminApplicationRules.RequirePostDecisionCompletionData(after, unknown);
        var replay = RetentionAdminApplicationRules.EvaluateDecisionData(unknown, candidate, Matching);
        Assert.Equal(RetentionAdminRequestData.ExactDecisionReplay, replay.Request);
        Assert.Equal(RetentionAttemptStatus.Unknown, replay.ProposedStatus);
        Assert.True(replay.ExistingDecisionData);
        Assert.True(replay.ExactReplay);
        Assert.False(replay.RequiresInvalidation);
        var newPositive = RetentionAdminApplicationRules.EvaluatePostDecisionObservationData(unknown, Receipt(original, Id(200)), Matching);
        Assert.Equal(RetentionAdminRequestData.NotStoredAfterDecision, newPositive.Request);
        Assert.Equal(RetentionAttemptStatus.Unknown, newPositive.ProposedStatus);
        Assert.Equal(after.EvidenceBytes, unknown.EvidenceBytes);
        Assert.Equal(after.Facts.SelectMany(f => f.Evidence), unknown.Facts.SelectMany(f => f.Evidence));
        Assert.Equal(RetentionAttemptStatus.Unknown, before.Status);
        Assert.Equal("data-plan-pending-live-boundary-validation-and-commit", RetentionAdminPlanData.Classification);
    }

    [Theory]
    [InlineData(2)]
    [InlineData(3)]
    [InlineData(4)]
    public void NonpositiveCurrentAnchorDataPreventsFirstApplicationAndInvalidatesReplay(int anchorValue)
    {
        var anchors = (RetentionAdminAnchorData)anchorValue;
        var original = RetentionAttemptProtocolTests.Start(); var candidate = Candidate(original); var prefix = Prefix(original);
        var noDecision = History(original, prefix);
        Assert.Equal(RetentionAdminRequestData.FirstApplicationRejected,
            RetentionAdminApplicationRules.EvaluateDecisionData(noDecision, candidate, anchors).Request);
        var decided = History(original, WithDecision(prefix, candidate), RetentionAttemptStatus.Committed);
        var replay = RetentionAdminApplicationRules.EvaluateDecisionData(decided, candidate, anchors);
        Assert.True(replay.RequiresInvalidation);
        Assert.Equal(RetentionAttemptStatus.Unknown, replay.ProposedStatus);
    }

    [Theory]
    [InlineData(false)]
    [InlineData(true)]
    public void ContradictoryOldPositiveDataPreventsFirstApplication(bool rollback)
    {
        var original = RetentionAttemptProtocolTests.Start();
        var positive = rollback ? Uncertain(original, Id(1), true) : Receipt(original, Id(1), 1);
        var facts = new FactInput[] { new(0, RetentionAttemptFactKind.Start, original.Encode()),
            new(1, rollback ? RetentionAttemptFactKind.WholeRollback : RetentionAttemptFactKind.VerifiedReceipt, positive) };
        Assert.Equal(RetentionAdminRequestData.FirstApplicationRejected,
            RetentionAdminApplicationRules.EvaluateDecisionData(History(original, facts), Candidate(original), Matching).Request);
    }

    [Theory]
    [InlineData(1)]
    [InlineData(2)]
    [InlineData(3)]
    public void NonUnknownHistoryCannotPrepareAnOperatorApplication(int statusValue)
    {
        var original = RetentionAttemptProtocolTests.Start();
        Assert.Equal(RetentionAdminRequestData.FirstApplicationRejected,
            RetentionAdminApplicationRules.EvaluateDecisionData(History(original, Prefix(original), (RetentionAttemptStatus)statusValue), Candidate(original), Matching).Request);
    }

    [Theory]
    [InlineData("id")]
    [InlineData("actor")]
    [InlineData("original")]
    public void ChangedDecisionConflictsWithoutLosingSeparateCurrentInvalidation(string change)
    {
        var original = RetentionAttemptProtocolTests.Start(); var candidate = Candidate(original);
        var history = History(original, WithDecision(Prefix(original), candidate), RetentionAttemptStatus.Committed);
        var changedOriginal = RetentionAttemptStart.Create(original.Context, Guid.NewGuid(), original.StartedUtc,
            original.Envelope, RetentionRecordCodec.DecodeCommand(original.Command.ToArray()), original.Work, original.CodecWork);
        var changed = change switch { "id" => Candidate(original, Id(201)), "actor" => Candidate(original, actor: "other"), _ => Candidate(changedOriginal) };
        var conflict = RetentionAdminApplicationRules.EvaluateDecisionData(history, changed, Matching);
        Assert.Equal(RetentionAdminRequestData.DecisionConflict, conflict.Request);
        Assert.Equal(RetentionAttemptStatus.Committed, conflict.ProposedStatus);
        var unsafeConflict = RetentionAdminApplicationRules.EvaluateDecisionData(history, changed, RetentionAdminAnchorData.Contradictory);
        Assert.Equal(RetentionAdminRequestData.DecisionConflict, unsafeConflict.Request);
        Assert.True(unsafeConflict.RequiresInvalidation);
        Assert.False(unsafeConflict.ExactReplay);
        Assert.Equal(RetentionAttemptStatus.Unknown, unsafeConflict.ProposedStatus);
    }

    [Fact]
    public void OldUncertaintyIsHistoricalButNewUncertaintyInvalidatesWithoutAppending()
    {
        var original = RetentionAttemptProtocolTests.Start(); var prefix = Prefix(original); var candidate = Candidate(original);
        var history = History(original, WithDecision(prefix, candidate), RetentionAttemptStatus.Committed);
        var old = RetentionAdminApplicationRules.EvaluatePostDecisionObservationData(history, prefix[1].Evidence, Matching);
        Assert.Equal(RetentionAdminRequestData.OldObservation, old.Request);
        Assert.False(old.RequiresInvalidation);
        var newEvent = RetentionAdminApplicationRules.EvaluatePostDecisionObservationData(history, Uncertain(original, Id(50)), Matching);
        Assert.Equal(RetentionAdminRequestData.NewInvalidatingObservation, newEvent.Request);
        Assert.True(newEvent.RequiresInvalidation);
        Assert.Equal(3, history.Facts.Length);
        Assert.False(history.HasSafety);
    }

    [Fact]
    public void ExactOldObservationCannotHideSeparateCurrentInvalidationAtSaturation()
    {
        var original = RetentionAttemptProtocolTests.Start(); var prefix = Prefix(original, 8, true);
        var history = History(original, WithDecision(prefix, Candidate(original)), RetentionAttemptStatus.Committed);
        var plan = RetentionAdminApplicationRules.EvaluatePostDecisionObservationData(history,
            prefix[1].Evidence, RetentionAdminAnchorData.Contradictory);
        Assert.Equal(RetentionAdminRequestData.OldObservation, plan.Request);
        Assert.True(plan.RequiresInvalidation);
        Assert.Equal(RetentionAttemptStatus.Unknown, plan.ProposedStatus);
        Assert.Equal(11, history.Facts.Length);
        Assert.Equal(RetentionAttemptStatus.Committed, history.Status);
    }

    [Fact]
    public void NewMatchingObservationWithValidAnchorsIsExplicitlyNotStored()
    {
        var original = RetentionAttemptProtocolTests.Start();
        var history = History(original, WithDecision(Prefix(original), Candidate(original)), RetentionAttemptStatus.Committed);
        var plan = RetentionAdminApplicationRules.EvaluatePostDecisionObservationData(history, Receipt(original, Id(300)), Matching);
        Assert.Equal(RetentionAdminRequestData.NotStoredAfterDecision, plan.Request);
        Assert.Equal(RetentionAttemptStatus.Committed, plan.ProposedStatus);
        Assert.False(plan.RequiresInvalidation);
        Assert.False(plan.ExactReplay);
        Assert.Equal(3, history.Facts.Length);
    }

    [Theory]
    [InlineData(false)]
    [InlineData(true)]
    public void ChangedObservationCannotHideCurrentAnchorInconsistency(bool contradiction)
    {
        var original = RetentionAttemptProtocolTests.Start(); var candidate = Candidate(original);
        var history = History(original, WithDecision(Prefix(original, 8, true), candidate), RetentionAttemptStatus.Committed);
        var plan = RetentionAdminApplicationRules.EvaluatePostDecisionObservationData(history, Receipt(original, Id(1)),
            contradiction ? RetentionAdminAnchorData.Contradictory : Matching);
        Assert.Equal(RetentionAdminRequestData.ObservationConflict, plan.Request);
        Assert.Equal(contradiction, plan.RequiresInvalidation);
        Assert.Equal(11, history.Facts.Length);
    }

    [Theory]
    [InlineData("malformed")]
    [InlineData("foreign")]
    [InlineData("null")]
    public void InvalidObservationBytesAreRejectedSeparatelyFromCurrentInvalidation(string kind)
    {
        var original = RetentionAttemptProtocolTests.Start(); var candidate = Candidate(original);
        var history = History(original, WithDecision(Prefix(original), candidate), RetentionAttemptStatus.Committed);
        var foreign = RetentionAttemptStart.Create(original.Context, Guid.NewGuid(), original.StartedUtc, original.Envelope,
            RetentionRecordCodec.DecodeCommand(original.Command.ToArray()), original.Work, original.CodecWork);
        byte[]? bytes = kind switch { "malformed" => [1, 2, 3], "foreign" => Receipt(foreign, Id(20)), _ => null };
        var plan = RetentionAdminApplicationRules.EvaluatePostDecisionObservationData(history, bytes, RetentionAdminAnchorData.Missing);
        Assert.Equal(RetentionAdminRequestData.MalformedObservation, plan.Request);
        Assert.True(plan.RequiresInvalidation);
        Assert.Equal(RetentionAttemptStatus.Unknown, plan.ProposedStatus);
    }

    [Theory]
    [InlineData(false)]
    [InlineData(true)]
    public void NewContradictoryPositiveOrRollbackInvalidates(bool rollback)
    {
        var original = RetentionAttemptProtocolTests.Start(); var candidate = Candidate(original);
        var history = History(original, WithDecision(Prefix(original), candidate), RetentionAttemptStatus.Committed);
        var bytes = rollback ? Uncertain(original, Id(50), true) : Receipt(original, Id(50), 1);
        Assert.True(RetentionAdminApplicationRules.EvaluatePostDecisionObservationData(history, bytes, Matching).RequiresInvalidation);
    }

    [Fact]
    public void FirstCompletionRequiresNewMatchingDecisionAndCommittedExit()
    {
        var original = RetentionAttemptProtocolTests.Start(); var prefix = Prefix(original); var candidate = Candidate(original);
        var before = History(original, prefix); var complete = WithDecision(prefix, candidate);
        Assert.Throws<ArgumentException>(() => RetentionAdminApplicationRules.RequireFirstApplicationCompletionData(before,
            History(original, complete), candidate)); // New O cannot first end UNKNOWN.
        Assert.Throws<ArgumentException>(() => RetentionAdminApplicationRules.RequireFirstApplicationCompletionData(before,
            History(original, prefix, RetentionAttemptStatus.Committed), candidate)); // Standalone U->T.
        var committed = History(original, complete, RetentionAttemptStatus.Committed);
        Assert.Throws<ArgumentException>(() => RetentionAdminApplicationRules.RequireFirstApplicationCompletionData(committed, committed, candidate));
        Assert.Throws<ArgumentException>(() => RetentionAdminApplicationRules.RequireFirstApplicationCompletionData(before,
            History(original, WithDecision(prefix, Candidate(original, Id(202))), RetentionAttemptStatus.Committed), candidate));
    }

    [Fact]
    public void FirstCompletionCannotRewriteAnOldFact()
    {
        var original = RetentionAttemptProtocolTests.Start(); var prefix = Prefix(original); var candidate = Candidate(original);
        var changed = Prefix(original); changed[1] = new(1, RetentionAttemptFactKind.Uncertain, Uncertain(original, Id(80)));
        Assert.Throws<ArgumentException>(() => RetentionAdminApplicationRules.RequireFirstApplicationCompletionData(
            History(original, prefix), History(original, WithDecision(changed, candidate), RetentionAttemptStatus.Committed), candidate));
    }

    [Fact]
    public void PostDecisionCompletionPreservesAllFactsAndForbidsRestoration()
    {
        var original = RetentionAttemptProtocolTests.Start(); var candidate = Candidate(original); var prefix = Prefix(original);
        var decided = WithDecision(prefix, candidate); var committed = History(original, decided, RetentionAttemptStatus.Committed);
        var unknown = History(original, decided);
        Assert.Throws<ArgumentException>(() => RetentionAdminApplicationRules.RequirePostDecisionCompletionData(unknown, committed));
        Assert.Throws<ArgumentException>(() => RetentionAdminApplicationRules.RequirePostDecisionCompletionData(unknown, History(original, prefix)));
        Assert.Throws<ArgumentException>(() => RetentionAdminApplicationRules.RequirePostDecisionCompletionData(unknown,
            History(original, WithDecision(Prefix(original, 2), candidate))));
        var changed = WithDecision(prefix, Candidate(original, Id(204)));
        Assert.Throws<ArgumentException>(() => RetentionAdminApplicationRules.RequirePostDecisionCompletionData(unknown, History(original, changed)));
        var safetyAdded = History(original, [.. decided, new(9, RetentionAttemptFactKind.Contradiction, Safety(original, false))]);
        RetentionAdminApplicationRules.RequirePostDecisionCompletionData(committed, safetyAdded);
        Assert.Throws<ArgumentException>(() => RetentionAdminApplicationRules.RequirePostDecisionCompletionData(committed,
            History(original, [.. decided, new(9, RetentionAttemptFactKind.Contradiction, Safety(original, false))], RetentionAttemptStatus.Committed)));
        var overwritten = History(original, [.. decided, new(9, RetentionAttemptFactKind.Exhausted, Safety(original))]);
        Assert.Throws<ArgumentException>(() => RetentionAdminApplicationRules.RequirePostDecisionCompletionData(safetyAdded, overwritten));
    }

    [Theory]
    [InlineData("gap")]
    [InlineData("duplicate-ordinal")]
    [InlineData("duplicate-id")]
    [InlineData("start")]
    [InlineData("kind")]
    [InlineData("safety")]
    [InlineData("oversize")]
    [InlineData("extra")]
    public void MalformedHistoryIsRejected(string change)
    {
        var original = RetentionAttemptProtocolTests.Start(); var facts = Prefix(original).ToList();
        switch (change)
        {
            case "gap": facts[1] = facts[1] with { Ordinal = 2 }; break;
            case "duplicate-ordinal": facts.Add(facts[1]); break;
            case "duplicate-id": facts.Add(facts[1] with { Ordinal = 2 }); break;
            case "start": facts[0].Evidence[6] ^= 1; break;
            case "kind": facts[1] = facts[1] with { Kind = RetentionAttemptFactKind.WholeRollback }; break;
            case "safety": facts.Add(new(9, RetentionAttemptFactKind.Exhausted, new byte[86])); break;
            case "oversize": facts[1] = facts[1] with { Evidence = new byte[65_537] }; break;
            case "extra": facts.Add(new(11, RetentionAttemptFactKind.Uncertain, Uncertain(original, Id(5)))); break;
        }
        Assert.Throws<ArgumentException>(() => History(original, facts.ToArray()));
    }

    [Theory]
    [InlineData(1, true)]
    [InlineData(3, true)]
    [InlineData(2, false)]
    [InlineData(4, false)]
    public void DecisionDataRequiresCommittedOrUnknownHeld(int statusValue, bool held)
    {
        var original = RetentionAttemptProtocolTests.Start();
        Assert.Throws<ArgumentException>(() => History(original, WithDecision(Prefix(original), Candidate(original)), (RetentionAttemptStatus)statusValue, held));
    }

    [Fact]
    public void MissingOrdinaryHistoryAndAbortedDecisionAreRejected()
    {
        var original = RetentionAttemptProtocolTests.Start(); var prefix = Prefix(original, 0); var candidate = Candidate(original);
        Assert.Throws<ArgumentException>(() => History(original, WithDecision(prefix, candidate), RetentionAttemptStatus.Committed));
        var aborted = RetentionOperatorDecisionRecord.CreateData(original, DecisionId, "actor", RetentionAttemptStatus.Aborted,
            Uncertain(original, Id(100), true));
        Assert.Throws<ArgumentException>(() => History(original,
            [.. Prefix(original), new(10, RetentionAttemptFactKind.OperatorDecision, aborted.Encode())]));
    }

    [Fact]
    public void CapturedHistoryDetachesCallerBuffersAndOrdering()
    {
        var original = RetentionAttemptProtocolTests.Start(); var candidate = Candidate(original);
        var input = WithDecision(Prefix(original, 8, true), candidate).Reverse().ToArray();
        var history = History(original, input, RetentionAttemptStatus.Committed);
        var before = history.Facts.SelectMany(f => f.Evidence).ToArray();
        foreach (var fact in input) Array.Fill(fact.Evidence, (byte)0);
        Array.Clear(input);
        Assert.Equal(before, history.Facts.SelectMany(f => f.Evidence));
        Assert.Equal(Enumerable.Range(0, 11), history.Facts.Select(f => f.Ordinal));
        Assert.True(history.EvidenceBytes <= 737_575);
        Assert.Equal(before.Length, history.EvidenceBytes);
    }

    [Fact]
    public void ClosedCategoriesAndPostDecisionEntryAreRequired()
    {
        var original = RetentionAttemptProtocolTests.Start(); var history = History(original, Prefix(original));
        Assert.Throws<ArgumentException>(() => RetentionAdminApplicationRules.EvaluateDecisionData(history, Candidate(original), (RetentionAdminAnchorData)99));
        Assert.Throws<ArgumentException>(() => RetentionAdminApplicationRules.EvaluatePostDecisionObservationData(history, Receipt(original, Id(4)), Matching));
        Assert.Throws<ArgumentException>(() => History(original, Prefix(original, 0)));
    }
}
