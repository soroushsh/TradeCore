using System.Data;
using System.Text.Json;
using Npgsql;
using TradeCore.Application.FinancialArithmetic.Envelopes;

namespace TradeCore.Infrastructure.Persistence.G02;

/// <summary>Private live capture of application-purpose original evidence, bound
/// to the same protected invocation/transaction. No decoder or DATA factory can
/// create this object. It is not application success, a permit or a lease of
/// current authority: the future mutating boundary must revalidate before writes.</summary>
internal sealed class RetentionAdminApplicationEvidence
{
    private readonly NpgsqlConnection connection;
    private readonly NpgsqlTransaction transaction;
    private readonly TrustedRetentionResolutionIdentity current;
    private readonly RetentionAttemptStart original;
    internal RetentionAdminCommittedAuditAssessment CandidateData { get; }
    internal const int MaximumProjectionCharacters = 4_194_304;

    private RetentionAdminApplicationEvidence(NpgsqlConnection connection, NpgsqlTransaction transaction,
        TrustedRetentionResolutionIdentity current, RetentionAttemptStart original,
        RetentionAdminCommittedAuditAssessment candidate)
    {
        this.connection = connection; this.transaction = transaction; this.current = current;
        this.original = original; CandidateData = candidate;
    }

    internal static async Task<RetentionAdminApplicationEvidence> CaptureAsync(NpgsqlConnection connection,
        NpgsqlTransaction transaction, TrustedRetentionResolutionIdentity current, RetentionAttemptStart original,
        RetentionAdminCommittedIntentData intent, WriterCodecBudget queryBudget, CancellationToken cancellationToken = default)
    {
        RequireInput(current, original, intent, queryBudget);
        RequireBoundary(connection, transaction);
        var command = RetentionRecordCodec.DecodeCommand(original.Command.ToArray()); var owner = current.Owner;
        // Dedicated application-purpose server function. No inspection-purpose
        // fallback, caller actor/purpose/approval, arbitrary SQL or state writer.
        await using var query = new NpgsqlCommand("""
            SELECT tc_finance.retention_admin_application_receipt_v1(
              @u,@a,@v,@rid,@envelope,@command,@start,@attempt,@decision)::text
            """, connection, transaction);
        foreach (var (name, value) in new (string, object)[] { ("u", owner.UserId), ("a", owner.AccountId),
            ("v", owner.VenueAccountId), ("rid", command.Order.Receipt.Identity.ReservationId),
            ("envelope", original.Envelope.ToArray()), ("command", original.Command.ToArray()),
            ("start", original.Encode()), ("attempt", original.AttemptId), ("decision", intent.DecisionId) })
            query.Parameters.AddWithValue(name, value);
        var raw = (string?)await query.ExecuteScalarAsync(cancellationToken) ?? throw Integrity();
        var candidate = AssessProjectionData(raw, current, original, intent, queryBudget);
        RequireBoundary(connection, transaction);
        return new(connection, transaction, current, original, candidate);
    }

    // Pure untrusted projection assessment. Its return type is accepted A1 DATA,
    // never this privately constructed live capture. Synthetic JSON is not auth.
    internal static RetentionAdminCommittedAuditAssessment AssessProjectionData(string raw,
        TrustedRetentionResolutionIdentity current, RetentionAttemptStart original,
        RetentionAdminCommittedIntentData intent, WriterCodecBudget queryBudget)
    {
        RequireInput(current, original, intent, queryBudget);
        ArgumentNullException.ThrowIfNull(raw);
        if (raw.Length is < 2 or > MaximumProjectionCharacters) throw Integrity();
        using var document = JsonDocument.Parse(raw); var root = document.RootElement;
        var authority = root.GetProperty("authority");
        if (authority.GetProperty("principal").GetGuid() != current.Principal ||
            authority.GetProperty("deployment").GetGuid() != current.Deployment ||
            authority.GetProperty("writer").GetGuid() != current.Writer ||
            authority.GetProperty("actorDatabaseLogin").GetString() != "tradecore_financial_test_operator" ||
            authority.GetProperty("authorityPurpose").GetString() != RetentionAdminCommittedAuditAssessment.CandidateApplicationPurpose ||
            !root.GetProperty("replay").GetBoolean() || root.GetProperty("sameTransaction").GetBoolean() ||
            root.GetProperty("decision").GetGuid() != intent.DecisionId ||
            root.GetProperty("controlStatus").GetInt32() is not (2 or 4) || !root.GetProperty("held").GetBoolean() ||
            root.GetProperty("attempt").GetGuid() != original.AttemptId ||
            !Convert.FromBase64String(root.GetProperty("start").GetString()!).AsSpan().SequenceEqual(original.Encode())) throw Integrity();
        RetentionAttemptRepository.OneUsePermit.ValidateProjection(original,
            root.GetProperty("originalDeadline").GetDateTimeOffset(), root.GetProperty("originalStarted").GetDateTimeOffset(),
            root.GetProperty("originalCodec").GetInt64(), root.GetProperty("attempt").GetGuid());
        var owner = current.Owner;
        var command = RetentionRecordCodec.DecodeCommand(original.Command.ToArray());
        var envelope = WriterEnvelopeCodec.Decode(original.Envelope.AsSpan(), new(owner.UserId, owner.AccountId, owner.VenueAccountId), queryBudget);
        var receipt = RetentionOriginalReceiptVerifier.Verify(root, owner, envelope, command, original.Envelope.ToArray(), original.Command.ToArray());
        if (!RetentionSnapshotMaterializer.Covers(RetentionRecordCodec.DecodeResult(receipt.Result.ToArray()).Work, original.Work)) throw Integrity();
        // Stable nested observation identity ensures repeated reads of the same
        // explicit decision/result do not invent different canonical D bytes.
        var observation = RetentionOutcomeRecordCodec.Encode(original, new(intent.DecisionId,
            RetentionAttemptFactKind.VerifiedReceipt, RetentionAttemptObservation.OriginalCommittedReceipt,
            RetentionUncertainty.None, receipt.Result));
        return RetentionAdminCommittedAuditAssessment.AssessData(intent, original,
            authority.GetProperty("actorDatabaseLogin").GetString()!, observation);
    }

    internal void RequireSameBoundary(NpgsqlConnection candidateConnection, NpgsqlTransaction candidateTransaction,
        TrustedRetentionResolutionIdentity candidateCurrent, RetentionAttemptStart candidateOriginal,
        RetentionAdminCommittedIntentData candidateIntent)
    {
        RequireBoundary(candidateConnection, candidateTransaction);
        ArgumentNullException.ThrowIfNull(candidateCurrent); ArgumentNullException.ThrowIfNull(candidateOriginal);
        ArgumentNullException.ThrowIfNull(candidateIntent);
        if (!ReferenceEquals(connection, candidateConnection) || !ReferenceEquals(transaction, candidateTransaction) ||
            current != candidateCurrent || !original.Encode().AsSpan().SequenceEqual(candidateOriginal.Encode()) ||
            CandidateData.DecisionId != candidateIntent.DecisionId) throw Integrity();
        candidateIntent.RequireSameOriginalData(candidateOriginal);
    }

    private static void RequireInput(TrustedRetentionResolutionIdentity current, RetentionAttemptStart original,
        RetentionAdminCommittedIntentData intent, WriterCodecBudget queryBudget)
    {
        ArgumentNullException.ThrowIfNull(current); ArgumentNullException.ThrowIfNull(original);
        ArgumentNullException.ThrowIfNull(intent); ArgumentNullException.ThrowIfNull(queryBudget);
        intent.RequireSameOriginalData(original);
        if (current.Owner != original.Context.Owner || new[] { current.Principal, current.Deployment, current.Writer }.Any(g => g == Guid.Empty)) throw Integrity();
    }

    private static void RequireBoundary(NpgsqlConnection connection, NpgsqlTransaction transaction)
    {
        ArgumentNullException.ThrowIfNull(connection); ArgumentNullException.ThrowIfNull(transaction);
        var settings = new NpgsqlConnectionStringBuilder(connection.ConnectionString);
        if (connection.State != ConnectionState.Open || !ReferenceEquals(transaction.Connection, connection) ||
            transaction.IsolationLevel != IsolationLevel.Serializable || System.Transactions.Transaction.Current is not null ||
            connection.Host != "localhost" || connection.Port != 5432 || connection.Database != "tradecore_paper_test" ||
            settings.Username != "tradecore_financial_test_operator" || settings.Multiplexing ||
            !string.IsNullOrEmpty(settings.Options)) throw Integrity();
    }

    private static InvalidOperationException Integrity() => new("Current scoped administrative original evidence is not established.");
}
