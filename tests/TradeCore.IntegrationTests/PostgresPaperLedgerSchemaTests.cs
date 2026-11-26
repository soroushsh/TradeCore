using Npgsql;
using Xunit.Abstractions;

namespace TradeCore.IntegrationTests;

/// <summary>Read-only catalog checks; this fixture never creates or migrates a schema.</summary>
public sealed class PostgresPaperLedgerSchemaTests(ITestOutputHelper output)
{
    [Fact]
    public async Task PaperRelationsAndForeignKeysResolveOnlyToPublic()
    {
        await using var connection = await PaperTestConnection.OpenVerifiedAsync(PaperTestConnection.CreateConfiguration());
        const string sql = """
            SELECT
              (SELECT count(*) FROM pg_catalog.pg_class c JOIN pg_catalog.pg_namespace n ON n.oid=c.relnamespace
               WHERE c.relname IN ('PaperAccounts','PaperOrders','PaperPositions','PaperFills','PaperProtections',
                   'PaperReceipts','PaperJournals','PaperJournalLines','PaperJournalSeals','PaperFundingAudits','PaperBalanceEntries')
                 AND n.nspname <> 'public'),
              (SELECT count(*) FROM pg_catalog.pg_constraint con
               JOIN pg_catalog.pg_class child ON child.oid=con.conrelid
               JOIN pg_catalog.pg_namespace child_ns ON child_ns.oid=child.relnamespace
               JOIN pg_catalog.pg_class parent ON parent.oid=con.confrelid
               JOIN pg_catalog.pg_namespace parent_ns ON parent_ns.oid=parent.relnamespace
               WHERE con.contype='f' AND child_ns.nspname='public' AND child.relname LIKE 'Paper%'
                 AND (parent_ns.nspname <> 'public' OR NOT con.convalidated)),
              (SELECT count(*) FROM pg_catalog.pg_class c JOIN pg_catalog.pg_namespace n ON n.oid=c.relnamespace
               WHERE c.relname='__EFMigrationsHistory' AND n.nspname <> 'public'),
              (SELECT count(*) FROM pg_catalog.pg_class c JOIN pg_catalog.pg_namespace n ON n.oid=c.relnamespace
               WHERE n.nspname='public' AND c.relname IN ('PaperAccounts','PaperOrders','PaperPositions','PaperFills','PaperProtections',
                   'PaperReceipts','PaperJournals','PaperJournalLines','PaperJournalSeals','PaperFundingAudits','PaperBalanceEntries')),
              pg_catalog.to_regclass('public."__EFMigrationsHistory"') IS NOT NULL
            """;
        await using var command = new NpgsqlCommand(sql, connection);
        await using var reader = await command.ExecuteReaderAsync();
        Assert.True(await reader.ReadAsync());
        Assert.Equal(0L, reader.GetInt64(0));
        Assert.Equal(0L, reader.GetInt64(1));
        Assert.Equal(0L, reader.GetInt64(2));
        var paperRelations = reader.GetInt64(3);
        output.WriteLine("Public paper relations: {0}; public migration history exists: {1}.", paperRelations, reader.GetBoolean(4));
        Assert.True(paperRelations is 0 or 11, "The paper schema is partially present.");
        if (paperRelations > 0) Assert.True(reader.GetBoolean(4), "Paper schema has no public migration history.");
        // With no paper schema this proves only absence of misplaced objects, not migration correctness.
    }

    [Fact]
    public async Task ConcurrentReadOnlyChecksUseIndependentVerifiedSessions()
    {
        var configuration = PaperTestConnection.CreateConfiguration();
        await using var first = await PaperTestConnection.OpenVerifiedAsync(configuration);
        await using var second = await PaperTestConnection.OpenVerifiedAsync(configuration);
        Assert.NotEqual(first.ProcessID, second.ProcessID);
        async Task<int> ReadBackendAsync(NpgsqlConnection connection)
        {
            await using var command = new NpgsqlCommand("SELECT pg_catalog.pg_backend_pid()", connection);
            return (int)(await command.ExecuteScalarAsync())!;
        }
        var backends = await Task.WhenAll(ReadBackendAsync(first), ReadBackendAsync(second));
        Assert.Equal(first.ProcessID, backends[0]);
        Assert.Equal(second.ProcessID, backends[1]);
        Assert.NotEqual(backends[0], backends[1]);
    }
}
