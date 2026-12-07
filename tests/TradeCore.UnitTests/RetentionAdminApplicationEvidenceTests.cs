using System.Reflection;
using System.Security.Cryptography;
using System.Text.Json;
using System.Text.Json.Nodes;
using Npgsql;
using TradeCore.Application.FinancialArithmetic.Envelopes;
using TradeCore.Application.FinancialArithmetic.Reservations;
using TradeCore.Infrastructure.Persistence.G02;
using Xunit.Abstractions;

namespace TradeCore.UnitTests;

// Every JSON/receipt here is synthetic DATA. No connection is opened and no
// privately captured live evidence, authenticated person or application is made.
public sealed class RetentionAdminApplicationEvidenceTests(ITestOutputHelper output)
{
    private static readonly Guid Decision = Guid.Parse("e6bad95a-e7ac-41fb-8d75-f9d2078fbced");
    private static readonly Guid Admin = Guid.Parse("258f5878-6109-4cec-9197-4e2eb39248bf");
    private static RetentionAdminCommittedIntentData Intent(RetentionAttemptStart original)
        => RetentionAdminCommittedIntentData.CreateData(original, Decision, RetentionAttemptStatus.Committed);
    private static TrustedRetentionResolutionIdentity Current(RetentionAttemptStart original)
        => new(original.Context.Owner, Admin, Admin, Admin);
    private static WriterCodecBudget Budget() => new(WriterEnvelopeCodec.OperationWork);

    private static void Rejected(Action action)
    {
        var exception = Record.Exception(action);
        Assert.True(exception is ArgumentException or InvalidOperationException or JsonException or FormatException or KeyNotFoundException,
            $"Expected closed projection rejection, received {exception?.GetType().Name ?? "no exception"}.");
    }

    private static JsonObject Projection(RetentionAttemptStart original)
    {
        var command = RetentionRecordCodec.DecodeCommand(original.Command.ToArray());
        var before = new EntryLifecycleState(command.Order, command.ExpectedVersion, command.ExpectedHead,
            EntryEligibilityEvaluator.Evaluate(command.Order.Receipt, command.EvaluationUtc),
            new([]), new([]), new([]), null, EntryCancellationKind.Unknown, false, false, ReservationAmounts.Zero, ReservationAmounts.Zero);
        var after = before with { Version = before.Version + 1, Head = command.OperationId };
        var work = original.Work + new ProtectedDependencyWork(StagePasses: 1, CommitPasses: 1);
        var authority = original.Context.Expected;
        var next = authority with { AccountVersion = authority.AccountVersion + 1, AccountHead = command.OperationId,
            LifecycleVersion = after.Version, LifecycleHead = after.Head };
        var seal = RetentionRecordCodec.EncodeWriteSet(new(original.Context.Owner, command.OperationId,
            original.Envelope.ToArray(), original.Command.ToArray(), RetentionRecordCodec.EncodeState(before),
            RetentionRecordCodec.EncodeState(after), authority, next, RetentionRecordCodec.CreateSealMembers(command.OperationId), work));
        var result = RetentionRecordCodec.EncodeResult(new(command.OperationId, 1, after.Version, after.Head,
            authority.DependencyVersion, authority.DependencyHead, ReservationAmounts.Zero, work));
        var data = new Dictionary<string, object?>
        {
            ["authority"] = new { principal = Admin, deployment = Admin, writer = Admin,
                actorDatabaseLogin = "tradecore_financial_test_operator", authorityPurpose = "g02.retention.operator-application.v1" },
            ["decision"] = Decision, ["start"] = Convert.ToBase64String(original.Encode()), ["attempt"] = original.AttemptId,
            ["controlStatus"] = 4, ["held"] = true, ["originalDeadline"] = Project(original.OriginalDeadlineUtc),
            ["originalStarted"] = Project(original.StartedUtc), ["originalCodec"] = original.CodecWork,
            ["replay"] = true, ["sameTransaction"] = false, ["operation"] = command.OperationId,
            ["result"] = Convert.ToBase64String(result), ["seal"] = Convert.ToBase64String(seal),
            ["before"] = Convert.ToBase64String(RetentionRecordCodec.EncodeState(before)),
            ["after"] = Convert.ToBase64String(RetentionRecordCodec.EncodeState(after)),
            ["work"] = Convert.ToBase64String(RetentionRecordCodec.EncodeWork(work)), ["sealDigest"] = Convert.ToHexString(SHA256.HashData(seal))
        };
        return JsonNode.Parse(JsonSerializer.Serialize(data))!.AsObject();
        static DateTimeOffset Project(DateTimeOffset value)
        {
            var epoch = new DateTimeOffset(2000, 1, 1, 0, 0, 0, TimeSpan.Zero).Ticks;
            return new(value.Ticks - (value.Ticks - epoch) % 10, TimeSpan.Zero);
        }
    }

    private static RetentionAdminCommittedAuditAssessment Assess(RetentionAttemptStart original, JsonObject root)
        => RetentionAdminApplicationEvidence.AssessProjectionData(root.ToJsonString(), Current(original), original, Intent(original), Budget());

    [Fact]
    public void CompleteSyntheticProjectionOnlyCreatesDetachedCanonicalCandidateData()
    {
        var original = RetentionAttemptProtocolTests.Start(); var root = Projection(original); var before = original.Encode();
        var candidate = Assess(original, root); var bytes = candidate.EncodeCandidateAuditData();
        var record = RetentionOperatorDecisionRecord.DecodeData(original, bytes);
        var observation = RetentionOutcomeRecordCodec.Decode(original, record.OriginalObservation.ToArray());
        Assert.Equal(Decision, record.DecisionId); Assert.Equal(Decision, observation.ObservationId);
        Assert.Equal("tradecore_financial_test_operator", record.ActorDatabaseLogin);
        Assert.Equal(Convert.FromBase64String(root["result"]!.GetValue<string>()), observation.Payload.ToArray());
        Assert.Equal(bytes, Assess(original, root).EncodeCandidateAuditData());
        root["authority"]!["actorDatabaseLogin"] = "forged";
        bytes.AsSpan().Fill(0);
        Assert.Equal(record.Encode(), candidate.EncodeCandidateAuditData());
        Assert.Equal(before, original.Encode());
        Assert.IsNotType<RetentionAdminApplicationEvidence>(candidate);
        Assert.False(typeof(RetentionOutcomeEvidence).IsAssignableFrom(candidate.GetType()));
        Assert.False(typeof(RetentionAttemptRepository.OneUsePermit).IsAssignableFrom(candidate.GetType()));
        Assert.NotEqual(original.Context.Principal, Current(original).Principal);
    }

    [Theory]
    [InlineData("principal")]
    [InlineData("deployment")]
    [InlineData("writer")]
    [InlineData("actor")]
    [InlineData("inspection-purpose")]
    [InlineData("decision")]
    [InlineData("start")]
    [InlineData("attempt")]
    [InlineData("charged")]
    [InlineData("aborted")]
    [InlineData("held")]
    [InlineData("deadline")]
    [InlineData("started")]
    [InlineData("codec")]
    [InlineData("missing")]
    [InlineData("provisional")]
    [InlineData("operation")]
    [InlineData("seal-digest")]
    [InlineData("result")]
    [InlineData("before")]
    [InlineData("work")]
    public void ChangedAuthorityIntentOriginalOrPriorReceiptCannotYieldCandidate(string change)
    {
        var original = RetentionAttemptProtocolTests.Start(); var root = Projection(original);
        switch (change)
        {
            case "principal": case "deployment": case "writer": root["authority"]![change] = Guid.NewGuid(); break;
            case "actor": root["authority"]!["actorDatabaseLogin"] = "tradecore_financial_test_service"; break;
            case "inspection-purpose": root["authority"]!["authorityPurpose"] = "g02.retention.operator-inspection.v1"; break;
            case "decision": case "attempt": case "operation": root[change] = Guid.NewGuid(); break;
            case "start": var bytes = original.Encode(); bytes[^1] ^= 1; root["start"] = Convert.ToBase64String(bytes); break;
            case "charged": root["controlStatus"] = 1; break;
            case "aborted": root["controlStatus"] = 3; break;
            case "held": root["held"] = false; break;
            case "deadline": root["originalDeadline"] = original.OriginalDeadlineUtc.AddSeconds(1); break;
            case "started": root["originalStarted"] = original.StartedUtc.AddSeconds(1); break;
            case "codec": root["originalCodec"] = original.CodecWork + 1; break;
            case "missing": root["replay"] = false; break;
            case "provisional": root["sameTransaction"] = true; break;
            case "seal-digest": root["sealDigest"] = new string('0', 64); break;
            case "result": case "before": case "work":
                var altered = Convert.FromBase64String(root[change]!.GetValue<string>()); altered[^1] ^= 1;
                root[change] = Convert.ToBase64String(altered); break;
        }
        Rejected(() => Assess(original, root));
    }

    [Fact]
    public void MissingMalformedOversizeAndWrongTypedProjectionNeverBecomesLiveCapture()
    {
        var original = RetentionAttemptProtocolTests.Start();
        foreach (var raw in new[] { "{}", "[]", "not-json", new string('x', RetentionAdminApplicationEvidence.MaximumProjectionCharacters + 1) })
            Rejected(() => RetentionAdminApplicationEvidence.AssessProjectionData(raw, Current(original), original, Intent(original), Budget()));
        var root = Projection(original); root.Remove("authority"); Rejected(() => Assess(original, root));
        root = Projection(original); root["sameTransaction"] = "false"; Rejected(() => Assess(original, root));
        var constructors = typeof(RetentionAdminApplicationEvidence).GetConstructors(BindingFlags.Instance | BindingFlags.NonPublic);
        Assert.True(Assert.Single(constructors).IsPrivate);
        var pure = typeof(RetentionAdminApplicationEvidence).GetMethod("AssessProjectionData", BindingFlags.Static | BindingFlags.NonPublic)!;
        Assert.Equal(typeof(RetentionAdminCommittedAuditAssessment), pure.ReturnType);
    }

    [Fact]
    public async Task ForeignExpectedScopeAndNullTransactionFailWithoutOpeningAConnection()
    {
        var original = RetentionAttemptProtocolTests.Start(); var current = Current(original);
        await using var unopened = new NpgsqlConnection("Host=localhost;Database=tradecore_paper_test;Username=unused-offline");
        await Assert.ThrowsAsync<InvalidOperationException>(() => RetentionAdminApplicationEvidence.CaptureAsync(unopened, null!,
            current with { Owner = current.Owner with { UserId = Guid.NewGuid() } }, original, Intent(original), Budget()));
        await Assert.ThrowsAsync<ArgumentNullException>(() => RetentionAdminApplicationEvidence.CaptureAsync(unopened, null!,
            current, original, Intent(original), Budget()));
        Assert.Equal(System.Data.ConnectionState.Closed, unopened.State);
    }

    [Fact]
    public void DedicatedProspectiveAuthorityRetainsOriginalAdminDenialsAndSeparatesPurpose()
    {
        var source = G02RetentionAdminApplicationAuthoritySql.Authority;
        output.WriteLine("BEGIN_A3_AUTHORITY_SQL\n" + source + "\nEND_A3_AUTHORITY_SQL");
        var inherited = G02RetentionOperatorAuthoritySql.Install
            .Replace("retention_operator_authority_v1", "retention_admin_application_authority_v1", StringComparison.Ordinal)
            .Replace("g02.retention.operator-inspection.v1", "g02.retention.operator-application.v1", StringComparison.Ordinal);
        Assert.Equal(inherited, source);
        foreach (var predicate in new[] { "session_user<>'tradecore_financial_test_operator'", "rolname='tradecore_financial_admin'",
            "'tradecore_financial_test_runtime','tradecore_financial_recovery'", "auth.\"ExpiresUtc\"<=clock_timestamp()",
            "NOT b.\"Enabled\"", "global_gate.\"Held\"", "user_gate.\"Held\"", "recovery.\"Held\"", "FOR UPDATE",
            "has_any_column_privilege", "rolbypassrls", "authorityPurpose','g02.retention.operator-application.v1'" }) Assert.Contains(predicate, source);
        Assert.DoesNotContain("GRANT ", source, StringComparison.Ordinal);
        Assert.DoesNotContain("operator-inspection.v1", source, StringComparison.Ordinal);
        Assert.Contains("REVOKE ALL ON FUNCTION tc_finance.retention_admin_application_authority_v1", source);
    }

    [Fact]
    public void DedicatedReceiptBindsIntentAndOriginalAfterAccountLockWithoutStagingOrMutation()
    {
        var source = G02RetentionAdminApplicationAuthoritySql.ReceiptReader;
        output.WriteLine("BEGIN_A3_RECEIPT_SQL\n" + source + "\nEND_A3_RECEIPT_SQL");
        var authority = source.IndexOf("authority:=tc_finance.retention_admin_application_authority_v1", StringComparison.Ordinal);
        var control = source.IndexOf("SELECT * INTO control", StringComparison.Ordinal);
        var expiry = source.IndexOf("administrative permission expired during control lock acquisition", StringComparison.Ordinal);
        var receipt = source.IndexOf("SELECT * INTO receipt", StringComparison.Ordinal);
        Assert.True(authority >= 0 && authority < control && control < expiry && expiry < receipt);
        foreach (var required in new[] { "decision IS NULL", "original_start IS NULL", "control.\"ChargedAttempts\"<>1",
            "control.\"Status\" NOT IN (2,4)", "exact_start<>original_start", "token<>original_attempt", "h.\"Held\"",
            "f.\"AttemptNumber\"=1", "f.\"FactOrdinal\"=0", "'originalCodec',control.\"CodecWork\"", "'decision',decision",
            "seal.\"CreatingTransaction\"=pg_current_xact_id()", "'replay',false", "FROM PUBLIC" }) Assert.Contains(required, source);
        foreach (var forbidden in new[] { "retention_snapshot_body_v1", "stage_retention", "INSERT INTO", "UPDATE tc_finance", "DELETE FROM", "GRANT " })
            Assert.DoesNotContain(forbidden, source, StringComparison.Ordinal);
        Assert.Contains("REVOKE ALL ON FUNCTION tc_finance.retention_admin_application_receipt_v1(uuid,uuid,uuid,uuid,bytea,bytea,bytea,uuid,uuid)", source);
        Assert.DoesNotContain("retention_operator_receipt_v1", source, StringComparison.Ordinal);
        // Definitions are inspected as text here; no PostgreSQL parser/connection
        // or SQL execution has occurred, and no syntax/permission PASS is claimed.
    }
}
