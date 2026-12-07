using TradeCore.Application.FinancialArithmetic.Reservations;
using TradeCore.Infrastructure.Persistence.G02;

namespace TradeCore.UnitTests;

public sealed class RetentionAdminCommittedIntentDataTests
{
    private static readonly Guid Decision = Guid.Parse("31415926-5358-4979-8323-846264338327");

    // Representation fixtures only: no prior receipt, authenticated actor or
    // committed application is established by this synthetic positive record.
    private static byte[] ReceiptData(RetentionAttemptStart original, Guid? observation = null)
    {
        var command = RetentionRecordCodec.DecodeCommand(original.Command.ToArray());
        var result = RetentionRecordCodec.EncodeResult(new(original.Context.OriginalOperationId, 1,
            command.ExpectedVersion + 1, original.Context.OriginalOperationId,
            original.Context.Expected.DependencyVersion, original.Context.Expected.DependencyHead,
            ReservationAmounts.Zero, original.Work + new ProtectedDependencyWork(StagePasses: 1, CommitPasses: 1)));
        return RetentionOutcomeRecordCodec.Encode(original, new(observation ?? Decision,
            RetentionAttemptFactKind.VerifiedReceipt, RetentionAttemptObservation.OriginalCommittedReceipt,
            RetentionUncertainty.None, [.. result]));
    }

    private static RetentionAdminCommittedIntentData Intent(RetentionAttemptStart original)
        => RetentionAdminCommittedIntentData.CreateData(original, Decision, RetentionAttemptStatus.Committed);

    [Fact]
    public void RestoredExactOriginalProducesTheExistingCanonicalCandidateWithoutApplyingIt()
    {
        var original = RetentionAttemptProtocolTests.Start();
        var before = original.Encode();
        var restored = RetentionAttemptStart.Decode(before);
        var intent = Intent(original);
        var proofData = ReceiptData(restored);
        var assessment = RetentionAdminCommittedAuditAssessment.AssessData(intent, restored, "asserted_operator", proofData);
        var expected = RetentionOperatorDecisionRecord.CreateData(restored, Decision, "asserted_operator",
            RetentionAttemptStatus.Committed, proofData).Encode();

        Assert.Equal(expected, assessment.EncodeCandidateAuditData());
        Assert.Equal(Decision, assessment.DecisionId);
        Assert.Equal(RetentionAttemptStatus.Committed, intent.Target);
        Assert.Equal("asserted_operator", assessment.ClaimedActorDatabaseLogin);
        Assert.Equal("g02.retention.operator-application.v1", RetentionAdminCommittedAuditAssessment.CandidateApplicationPurpose);
        Assert.Equal("candidate-data-pending-live-authorization-and-application", RetentionAdminCommittedAuditAssessment.Classification);
        Assert.Equal(RetentionAttemptStatus.Unknown, RetentionAttemptTransitions.Observe(
            RetentionAttemptStatus.Unknown, RetentionAttemptObservation.OriginalCommittedReceipt));
        Assert.Equal(before, original.Encode());
        Assert.Equal(before, restored.Encode());
        Assert.False(typeof(RetentionOutcomeEvidence).IsAssignableFrom(assessment.GetType()));
        Assert.False(typeof(RetentionAttemptRepository.OneUsePermit).IsAssignableFrom(intent.GetType()));
    }

    [Theory]
    [InlineData("principal")]
    [InlineData("deployment")]
    [InlineData("writer")]
    [InlineData("generation")]
    [InlineData("grant")]
    [InlineData("fence")]
    [InlineData("permission")]
    [InlineData("attempt")]
    [InlineData("start")]
    [InlineData("work")]
    [InlineData("codec-work")]
    public void SameOwnedOperationWithChangedOriginalCannotRebindIntentEvenWithMatchingFreshData(string change)
    {
        var original = RetentionAttemptProtocolTests.Start();
        var intent = Intent(original);
        var context = original.Context;
        var attempt = original.AttemptId;
        var started = original.StartedUtc;
        var work = original.Work;
        var codecWork = original.CodecWork;
        switch (change)
        {
            case "principal": context = context with { Principal = Guid.NewGuid() }; break;
            case "deployment": context = context with { Deployment = Guid.NewGuid() }; break;
            case "writer": context = context with { Writer = Guid.NewGuid() }; break;
            case "generation": context = context with { Generation = Guid.NewGuid() }; break;
            case "grant": context = context with { Grant = Guid.NewGuid() }; break;
            case "fence": context = context with { Fence = context.Fence + 1 }; break;
            case "permission": context = context with { Expected = context.Expected with { PermissionRevision = Guid.NewGuid() } }; break;
            case "attempt": attempt = Guid.NewGuid(); break;
            case "start": started = started.AddTicks(1); break;
            case "work": work += new ProtectedDependencyWork(Checks: 1); break;
            case "codec-work": codecWork++; break;
        }
        var changed = RetentionAttemptStart.Create(context, attempt, started, original.Envelope,
            RetentionRecordCodec.DecodeCommand(original.Command.ToArray()), work, codecWork);
        var changedProof = ReceiptData(changed);
        // The changed start/proof is independently valid DATA. Rejection must
        // come from the intent's original binding, not a malformed fixture.
        Assert.NotEmpty(RetentionOperatorDecisionRecord.CreateData(changed, Decision, "actor",
            RetentionAttemptStatus.Committed, changedProof).Encode());
        Assert.Throws<ArgumentException>(() => RetentionAdminCommittedAuditAssessment.AssessData(
            intent, changed, "actor", changedProof));
        Assert.NotEmpty(RetentionAdminCommittedAuditAssessment.AssessData(intent, original, "actor",
            ReceiptData(original)).EncodeCandidateAuditData());
    }

    [Theory]
    [InlineData(3)]
    [InlineData(4)]
    [InlineData(1)]
    [InlineData(99)]
    public void UnsupportedTargetsCannotCreateAnIntent(int target)
    {
        Assert.Throws<ArgumentException>(() => RetentionAdminCommittedIntentData.CreateData(
            RetentionAttemptProtocolTests.Start(), Decision, (RetentionAttemptStatus)target));
    }

    [Fact]
    public void EmptyDecisionAndNullInputsCannotCreateCandidateData()
    {
        var original = RetentionAttemptProtocolTests.Start();
        var intent = Intent(original);
        Assert.Throws<ArgumentException>(() => RetentionAdminCommittedIntentData.CreateData(original, Guid.Empty, RetentionAttemptStatus.Committed));
        Assert.Throws<ArgumentNullException>(() => RetentionAdminCommittedIntentData.CreateData(null!, Decision, RetentionAttemptStatus.Committed));
        Assert.Throws<ArgumentNullException>(() => RetentionAdminCommittedAuditAssessment.AssessData(null!, original, "actor", ReceiptData(original)));
        Assert.Throws<ArgumentNullException>(() => RetentionAdminCommittedAuditAssessment.AssessData(intent, null!, "actor", ReceiptData(original)));
        Assert.Throws<ArgumentNullException>(() => RetentionAdminCommittedAuditAssessment.AssessData(intent, original, null!, ReceiptData(original)));
        Assert.Throws<ArgumentNullException>(() => RetentionAdminCommittedAuditAssessment.AssessData(intent, original, "actor", null!));
    }

    [Fact]
    public void AssessmentDetachesIncomingAndReturnedCandidateBuffers()
    {
        var original = RetentionAttemptProtocolTests.Start();
        var proofData = ReceiptData(original);
        var retained = proofData.ToArray();
        var assessment = RetentionAdminCommittedAuditAssessment.AssessData(Intent(original), original, "actor", proofData);
        var expected = assessment.EncodeCandidateAuditData();
        proofData.AsSpan().Fill(0);
        var returned = assessment.EncodeCandidateAuditData();
        returned.AsSpan().Fill(0);
        Assert.Equal(expected, assessment.EncodeCandidateAuditData());
        Assert.Equal(retained, RetentionOperatorDecisionRecord.DecodeData(original,
            assessment.EncodeCandidateAuditData()).OriginalObservation.ToArray());
    }

    [Fact]
    public void ChangedDecisionActorOrObservationProducesDifferentCandidateDataWithoutHistoricalSuccess()
    {
        var original = RetentionAttemptProtocolTests.Start();
        var proofData = ReceiptData(original);
        var first = RetentionAdminCommittedAuditAssessment.AssessData(Intent(original), original, "first_claim", proofData);
        var otherIntent = RetentionAdminCommittedIntentData.CreateData(original, Guid.NewGuid(), RetentionAttemptStatus.Committed);
        var differentDecision = RetentionAdminCommittedAuditAssessment.AssessData(otherIntent, original, "first_claim", proofData);
        var differentActor = RetentionAdminCommittedAuditAssessment.AssessData(Intent(original), original, "forged_admin", proofData);
        var differentObservation = RetentionAdminCommittedAuditAssessment.AssessData(Intent(original), original,
            "first_claim", ReceiptData(original, Guid.NewGuid()));
        Assert.NotEqual(first.EncodeCandidateAuditData(), differentDecision.EncodeCandidateAuditData());
        Assert.NotEqual(first.EncodeCandidateAuditData(), differentActor.EncodeCandidateAuditData());
        Assert.NotEqual(first.EncodeCandidateAuditData(), differentObservation.EncodeCandidateAuditData());
        Assert.Equal("forged_admin", differentActor.ClaimedActorDatabaseLogin);
        // A different assertion is merely different DATA. There is deliberately
        // no registry claiming it conflicts with or replaces a durable decision.
        Assert.Equal(RetentionAttemptStatus.Unknown, RetentionAttemptTransitions.Observe(
            RetentionAttemptStatus.Unknown, RetentionAttemptObservation.OriginalCommittedReceipt));
    }

    [Fact]
    public void RollbackUncertaintyMalformedOrForeignObservationCannotBecomeCommittedCandidateData()
    {
        var original = RetentionAttemptProtocolTests.Start();
        var rollback = RetentionOutcomeRecordCodec.Encode(original, new(Decision, RetentionAttemptFactKind.WholeRollback,
            RetentionAttemptObservation.ProvenWholeRollback, RetentionUncertainty.None, []));
        var uncertain = RetentionOutcomeEvidence.Uncertain(original, Decision, RetentionUncertainty.MissingReceipt).Encode();
        var foreign = ReceiptData(original);
        foreign[6] ^= 1;
        var malformed = ReceiptData(original)[..^1];
        foreach (var proof in new[] { rollback, uncertain, foreign, malformed, Array.Empty<byte>() })
            Assert.Throws<ArgumentException>(() => RetentionAdminCommittedAuditAssessment.AssessData(Intent(original), original, "actor", proof));
    }

    [Fact]
    public void ActorDataKeepsStrictByteBoundsAndExactUnnormalizedSpelling()
    {
        var original = RetentionAttemptProtocolTests.Start();
        var intent = Intent(original);
        var proof = ReceiptData(original);
        var actor = new string('é', 31) + "a";
        var exact = RetentionAdminCommittedAuditAssessment.AssessData(intent, original, actor, proof);
        Assert.Equal(actor, exact.ClaimedActorDatabaseLogin);
        var decomposed = RetentionAdminCommittedAuditAssessment.AssessData(intent, original, "e\u0301", proof);
        var composed = RetentionAdminCommittedAuditAssessment.AssessData(intent, original, "é", proof);
        Assert.NotEqual(decomposed.EncodeCandidateAuditData(), composed.EncodeCandidateAuditData());
        foreach (var invalid in new[] { "", actor + "a", "a\0b", new string((char)0xd800, 1), new string('x', 1_048_576) })
            Assert.Throws<ArgumentException>(() => RetentionAdminCommittedAuditAssessment.AssessData(intent, original, invalid, proof));
        Assert.Throws<ArgumentException>(() => RetentionAdminCommittedAuditAssessment.AssessData(intent, original, "actor",
            new byte[RetentionOutcomeRecordCodec.MaximumBytes + 1]));
    }
}
