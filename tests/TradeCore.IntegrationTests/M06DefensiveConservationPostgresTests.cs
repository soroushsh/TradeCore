using System.Data;
using System.Text.Json;
using Npgsql;
using TradeCore.Application.FinancialArithmetic.Envelopes;
using TradeCore.Infrastructure.Persistence.G02;
using static TradeCore.IntegrationTests.IsolatedM06Fixture;

namespace TradeCore.IntegrationTests;

// Valid original proof and ordinary authenticated outcomes only. No seal fault,
// trigger changes, direct status writes, substitute failure proof or new permit.
[Collection("TradeCore isolated M06")]
public sealed class M06DefensiveConservationPostgresTests
{
    private sealed record Image(string History, string Control, string ScopedRows);
    private static TrustedRetentionResolutionIdentity Service(OriginalFixture f) =>
        new(f.Original.Context.Owner, f.Seed.Principal, f.Seed.Deployment, f.Seed.Writer);

    private static async Task<Image> Read(OriginalFixture f)
    {
        await using var db = await BootstrapAsync();
        await using var tx = await db.BeginTransactionAsync(IsolationLevel.Serializable);
        await using var history = f.Seed.Command(db, tx,
            "SELECT tc_finance.retention_admin_history_body_v1(@u,@a,@v,@op)::text");
        history.Parameters.AddWithValue("op", f.Original.Context.OriginalOperationId);
        var h = (string)(await history.ExecuteScalarAsync())!;
        await using var control = f.Seed.Command(db, tx,
            "SELECT (to_jsonb(c)-'Status')::text FROM tc_finance.\"OperationControls\" c WHERE \"UserId\"=@u AND \"AccountId\"=@a AND \"VenueAccountId\"=@v AND \"OperationId\"=@op");
        control.Parameters.AddWithValue("op", f.Original.Context.OriginalOperationId);
        var c = (string)(await control.ExecuteScalarAsync())!;
        // Catalog-derived quoted identifiers; values remain parameters. Include
        // every account-scoped financial/authority table, not a few chosen sums.
        await using var tables = new NpgsqlCommand("""
            SELECT c.relname FROM pg_catalog.pg_class c JOIN pg_catalog.pg_namespace n ON n.oid=c.relnamespace
            WHERE n.nspname='tc_finance' AND c.relkind='r'
              AND c.relname NOT IN ('OperationControls','OperationAttemptFacts')
              AND (SELECT count(*) FROM pg_catalog.pg_attribute a WHERE a.attrelid=c.oid
                    AND a.attname IN ('UserId','AccountId','VenueAccountId') AND NOT a.attisdropped)=3
            ORDER BY c.relname
            """, db, tx);
        var names = new List<string>();
        await using (var reader = await tables.ExecuteReaderAsync())
            while (await reader.ReadAsync()) names.Add(reader.GetString(0));
        Assert.Contains("FinancialOperationReceipts", names);
        Assert.Contains("OperationSeals", names);
        Assert.Contains("RetainOperationEvidence", names);
        Assert.Contains("AccountAuthorityHeads", names);
        var result = new SortedDictionary<string, string>(StringComparer.Ordinal);
        foreach (var name in names)
        {
            var quoted = '"' + name.Replace("\"", "\"\"", StringComparison.Ordinal) + '"';
            await using var rows = f.Seed.Command(db, tx,
                $"SELECT coalesce(jsonb_agg(to_jsonb(t) ORDER BY to_jsonb(t)::text),'[]'::jsonb)::text FROM tc_finance.{quoted} t WHERE \"UserId\"=@u AND \"AccountId\"=@a AND \"VenueAccountId\"=@v");
            result.Add(name, (string)(await rows.ExecuteScalarAsync())!);
        }
        await tx.RollbackAsync();
        var image = new Image(h, c, JsonSerializer.Serialize(result));
        var bytes = System.Text.Encoding.UTF8.GetBytes(JsonSerializer.Serialize(image));
        var hash = Convert.ToHexString(System.Security.Cryptography.SHA256.HashData(bytes));
        var path = Path.Combine(EvidenceDirectory, $"defensive-{f.Original.Context.OriginalOperationId:N}-{hash}.json");
        if (File.Exists(path)) Assert.Equal(bytes, await File.ReadAllBytesAsync(path));
        else await File.WriteAllBytesAsync(path, bytes);
        return image;
    }

    private static RetentionAdminHistoryData History(OriginalFixture f, Image image)
    {
        using var doc = JsonDocument.Parse(image.History);
        return IsolatedRetentionAdminApplication.ReadHistoryData(doc.RootElement, f.Original);
    }

    private static async Task<RetentionAdminApplicationResult> Apply(OriginalFixture f,
        RetentionAdminCommittedIntentData intent, IsolatedPaperTestConnection? connection = null)
    {
        if (connection is not null)
            return await IsolatedRetentionAdminApplication.ApplyAsync(connection, f.Current, f.Original, intent,
                new(WriterEnvelopeCodec.OperationWork));
        await using var admin = await IsolatedPaperTestConnection.OpenAsync(Target("tradecore_financial_test_operator"));
        return await IsolatedRetentionAdminApplication.ApplyAsync(admin, f.Current, f.Original, intent,
            new(WriterEnvelopeCodec.OperationWork));
    }

    private static void Preserved(OriginalFixture f, Image before, Image after)
    {
        Assert.Equal(before.Control, after.Control);
        Assert.Equal(before.ScopedRows, after.ScopedRows);
        var b = History(f, before); var a = History(f, after);
        Assert.True(a.Held);
        Assert.Equal(b.Original.Encode(), a.Original.Encode());
        Assert.Equal(b.OrdinaryCount, a.OrdinaryCount);
        foreach (var fact in b.Facts)
        {
            var retained = a.At(fact.Ordinal);
            Assert.NotNull(retained);
            Assert.Equal(fact.Kind, retained!.Kind);
            Assert.Equal(fact.Evidence.ToArray(), retained.Evidence.ToArray());
        }
    }

    [Theory]
    [InlineData(false)]
    [InlineData(true)]
    public async Task CompetingValidFirstApplicationsPreserveOneImmutableDecisionWithoutRetry(bool sameDecision)
    {
        var f = await OriginalAsync(); var before = await Read(f);
        var first = RetentionAdminCommittedIntentData.CreateData(f.Original, Guid.NewGuid(), RetentionAttemptStatus.Committed);
        var second = sameDecision ? first : RetentionAdminCommittedIntentData.CreateData(f.Original, Guid.NewGuid(), RetentionAttemptStatus.Committed);
        await using var a = await IsolatedPaperTestConnection.OpenAsync(Target("tradecore_financial_test_operator"));
        await using var b = await IsolatedPaperTestConnection.OpenAsync(Target("tradecore_financial_test_operator"));
        await using var blocker = await BootstrapAsync();
        await using var lockTx = await blocker.BeginTransactionAsync(IsolationLevel.Serializable);
        await using (var hold = f.Seed.Command(blocker, lockTx,
            "SELECT 1 FROM tc_finance.\"AccountAuthorityHeads\" WHERE \"UserId\"=@u AND \"AccountId\"=@a AND \"VenueAccountId\"=@v FOR UPDATE"))
            Assert.NotNull(await hold.ExecuteScalarAsync());
        async Task<(RetentionAdminApplicationResult? Result, string? SqlState)> Once(IsolatedPaperTestConnection db, RetentionAdminCommittedIntentData intent)
        {
            try { return (await Apply(f, intent, db), null); }
            catch (PostgresException error) when (error.SqlState == "40001") { return (null, error.SqlState); }
        }
        var left = Once(a, first); var right = Once(b, second);
        var observedBoth = false;
        try
        {
            for (var i = 0; i < 200; i++)
            {
                await using var wait = new NpgsqlCommand("""
                    SELECT count(*) FROM pg_catalog.pg_stat_activity
                    WHERE pid=ANY(@pids) AND datname='tradecore_paper_test' AND wait_event_type='Lock'
                    """, blocker, lockTx);
                wait.Parameters.AddWithValue("pids", new[] { a.Connection.ProcessID, b.Connection.ProcessID });
                if ((long)(await wait.ExecuteScalarAsync())! == 2) { observedBoth = true; break; }
                if (left.IsCompleted || right.IsCompleted) break;
                await Task.Delay(25);
            }
        }
        finally { await lockTx.RollbackAsync(); }
        var outcomes = await Task.WhenAll(left, right);
        Assert.True(observedBoth, "Both approved operator calls must reach genuine database lock waits.");
        Assert.Single(outcomes, x => x.Result?.Kind == RetentionAdminApplicationResultKind.AppliedCommitted);
        Assert.All(outcomes, x => Assert.True(x.SqlState == "40001" ||
            x.Result?.Kind is RetentionAdminApplicationResultKind.AppliedCommitted or RetentionAdminApplicationResultKind.ExactDecisionReplay or RetentionAdminApplicationResultKind.DecisionConflict or RetentionAdminApplicationResultKind.UnknownCommit));
        foreach (var x in outcomes.Where(x => x.Result?.Kind is RetentionAdminApplicationResultKind.ExactDecisionReplay or RetentionAdminApplicationResultKind.DecisionConflict))
            Assert.Equal(sameDecision ? RetentionAdminApplicationResultKind.ExactDecisionReplay : RetentionAdminApplicationResultKind.DecisionConflict, x.Result!.Kind);
        var outcomeFile = Path.Combine(EvidenceDirectory, $"defensive-race-{f.Original.Context.OriginalOperationId:N}.json");
        Assert.False(File.Exists(outcomeFile));
        await File.WriteAllTextAsync(outcomeFile, JsonSerializer.Serialize(new { observedBoth,
            calls = outcomes.Select(x => new { kind = x.Result?.Kind.ToString(), x.Result?.AcknowledgedStatus, x.SqlState }),
            invocationCount = 2, automaticRetryCount = 0 }));
        var after = await Read(f); Preserved(f, before, after);
        var h = History(f, after); Assert.Equal(RetentionAttemptStatus.Committed, h.Status);
        Assert.Equal(History(f, before).Facts.Length + 1, h.Facts.Length);
        Assert.NotNull(h.DecisionData);
        Assert.Contains(h.DecisionData!.DecisionId, new[] { first.DecisionId, second.DecisionId });
        var winner = h.DecisionData.DecisionId == first.DecisionId ? first : second;
        Assert.Equal(RetentionAdminApplicationResultKind.ExactDecisionReplay, (await Apply(f, winner)).Kind);
        Assert.Equal(after, await Read(f));
    }

    [Theory]
    [InlineData(false)]
    [InlineData(true)]
    public async Task ValidProofAndOrdinaryUncertaintyConserveAllScopedRowsAndOriginalBudget(bool saturated)
    {
        var f = await OriginalAsync();
        await using var service = await IsolatedPaperTestConnection.OpenAsync(Target("tradecore_financial_test_service"));
        if (saturated)
            for (var i = 0; i < 8; i++)
                Assert.True((await IsolatedRetentionOutcome.ObserveUncertaintyAsync(service, Service(f), f.Original,
                    Guid.NewGuid(), RetentionUncertainty.Restart)).Acknowledged);
        var intent = RetentionAdminCommittedIntentData.CreateData(f.Original, Guid.NewGuid(), RetentionAttemptStatus.Committed);
        Assert.Equal(RetentionAdminApplicationResultKind.AppliedCommitted, (await Apply(f, intent)).Kind);
        var before = await Read(f); var history = History(f, before);
        Assert.Equal(saturated ? 11 : 3, history.Facts.Length);
        var old = RetentionOutcomeRecordCodec.Decode(f.Original, history.At(1)!.Evidence.ToArray());
        var replay = await IsolatedRetentionOutcome.ObserveUncertaintyAsync(service, Service(f), f.Original,
            old.ObservationId, old.Reason);
        Assert.Equal("OldObservation", replay.Request); Assert.True(replay.Acknowledged);
        Assert.Equal(before, await Read(f));
        var budget = new WriterCodecBudget(WriterEnvelopeCodec.OperationWork * 2);
        var matching = await IsolatedRetentionOutcome.InspectOriginalReceiptAsync(service, Service(f), f.Original,
            Guid.NewGuid(), budget);
        Assert.Equal("NotStoredAfterDecision", matching.Request); Assert.False(matching.ObservationStoredThisCall);
        Assert.Equal(WriterEnvelopeCodec.OperationWork, budget.Consumed); Assert.Equal(before, await Read(f));
        var uncertain = await IsolatedRetentionOutcome.ObserveUncertaintyAsync(service, Service(f), f.Original,
            Guid.NewGuid(), RetentionUncertainty.Restart);
        Assert.True(uncertain.Acknowledged); Assert.Equal("UnknownHeld", uncertain.CurrentDisposition);
        var invalidated = await Read(f); Preserved(f, before, invalidated);
        Assert.Equal(history.Facts.Length + (history.HasSafety ? 0 : 1), History(f, invalidated).Facts.Length);
        var again = await IsolatedRetentionOutcome.InspectOriginalReceiptAsync(service, Service(f), f.Original,
            Guid.NewGuid(), budget);
        Assert.True(again.Acknowledged); Assert.Equal("UnknownHeld", again.CurrentDisposition);
        Assert.Equal(WriterEnvelopeCodec.OperationWork * 2, budget.Consumed);
        Assert.Equal(invalidated, await Read(f));
        var adminReplay = await Apply(f, intent);
        Assert.Equal("AppliedCommitted", adminReplay.HistoricalApplicationResult);
        Assert.Equal("UnknownHeld", adminReplay.CurrentDisposition); Assert.False(adminReplay.TransitionEligible);
        Assert.Equal(invalidated, await Read(f));
    }
}
