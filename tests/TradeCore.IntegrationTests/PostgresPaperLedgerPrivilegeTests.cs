using Npgsql;

namespace TradeCore.IntegrationTests;

/// <summary>
/// Real PostgreSQL checks against the dedicated, verified runtime role. They must remain
/// disabled until the independently reviewed prerequisite and ledger migrations are approved
/// and installed. These tests never provision a schema or grant a privilege.
/// </summary>
public sealed class PostgresPaperLedgerPrivilegeTests
{
    private const string Pending = "Requires separately approved schema provisioning and runtime grants on the isolated paper test database.";

    [Fact(Skip = Pending)]
    public async Task RuntimeRoleCannotCreateSchemaObjectsOrBecomeAnOwnerOrMigrator()
    {
        await using var connection = await OpenAsync();
        await using var command = new NpgsqlCommand("""
            SELECT pg_catalog.has_schema_privilege(current_user, 'public', 'CREATE'),
              pg_catalog.pg_has_role(current_user, 'tradecore_paper_ledger_owner', 'MEMBER'),
              pg_catalog.pg_has_role(current_user, 'tradecore_paper_test_migrator', 'MEMBER')
            """, connection);
        await using var reader = await command.ExecuteReaderAsync();
        Assert.True(await reader.ReadAsync());
        Assert.False(reader.GetBoolean(0));
        Assert.False(reader.GetBoolean(1));
        Assert.False(reader.GetBoolean(2));
    }

    [Fact(Skip = Pending)]
    public async Task RuntimeRoleHasNoDirectHistoryWritesOrAdministrativeExecution()
    {
        await using var connection = await OpenAsync();
        const string sql = """
            SELECT pg_catalog.has_table_privilege(current_user, pg_catalog.format('public.%I', name), privilege)
            FROM unnest(ARRAY['PaperJournals','PaperJournalLines','PaperJournalSeals','PaperFundingAudits','PaperBalanceEntries']) AS t(name)
            CROSS JOIN unnest(ARRAY['INSERT','UPDATE','DELETE','TRUNCATE']) AS p(privilege)
            """;
        await using var command = new NpgsqlCommand(sql, connection);
        await using var reader = await command.ExecuteReaderAsync();
        var checks = 0;
        while (await reader.ReadAsync())
        {
            Assert.False(reader.GetBoolean(0));
            checks++;
        }
        Assert.Equal(20, checks);
        await reader.CloseAsync();

        await using var admin = new NpgsqlCommand("""
            SELECT pg_catalog.has_function_privilege(current_user,
              'public.paper_admin_adjust(uuid,uuid,uuid,text,text,numeric,text)', 'EXECUTE')
            """, connection);
        Assert.False((bool)(await admin.ExecuteScalarAsync())!);
    }

    [Fact(Skip = Pending)]
    public async Task RuntimeRoleCannotInsertJournalOrAlterAccountProjection()
    {
        // Verify identity before beginning a transaction. The WHERE FALSE update cannot
        // alter existing data even if the role was accidentally granted UPDATE.
        await using var connection = await OpenAsync();
        await using var transaction = await connection.BeginTransactionAsync();
        await using (var insert = new NpgsqlCommand("""
            INSERT INTO public."PaperJournals" ("Id") VALUES (@id)
            """, connection, transaction))
        {
            insert.Parameters.AddWithValue("id", Guid.NewGuid());
            var error = await Assert.ThrowsAsync<PostgresException>(() => insert.ExecuteNonQueryAsync());
            Assert.Equal(PostgresErrorCodes.InsufficientPrivilege, error.SqlState);
        }
        // PostgreSQL aborts the transaction after a denied statement; use a separate,
        // independently verified connection for the second negative probe.
        await transaction.RollbackAsync();
        await using var second = await OpenAsync();
        await using var secondTransaction = await second.BeginTransactionAsync();
        await using var update = new NpgsqlCommand("""
            UPDATE public."PaperAccounts" SET "Available" = "Available" WHERE FALSE
            """, second, secondTransaction);
        var updateError = await Assert.ThrowsAsync<PostgresException>(() => update.ExecuteNonQueryAsync());
        Assert.Equal(PostgresErrorCodes.InsufficientPrivilege, updateError.SqlState);
        await secondTransaction.RollbackAsync();
    }

    [Fact(Skip = Pending)]
    public async Task RuntimeRoleCannotInvokeAdministrativePostingEvenForInvalidInputs()
    {
        await using var connection = await OpenAsync();
        await using var command = new NpgsqlCommand("""
            SELECT public.paper_admin_adjust(NULL::uuid,NULL::uuid,NULL::uuid,NULL::text,
                NULL::text,NULL::numeric,NULL::text)
            """, connection);
        var error = await Assert.ThrowsAsync<PostgresException>(() => command.ExecuteScalarAsync());
        Assert.Equal(PostgresErrorCodes.InsufficientPrivilege, error.SqlState);
    }

    [Fact(Skip = Pending)]
    public async Task LedgerHistoryGuardsAndDeferredConstraintsAreInstalledAndEnabled()
    {
        await using var connection = await OpenAsync();
        const string sql = """
            SELECT t.tgname, t.tgenabled, t.tgdeferrable, t.tginitdeferred
            FROM pg_catalog.pg_trigger t
            JOIN pg_catalog.pg_class c ON c.oid = t.tgrelid
            JOIN pg_catalog.pg_namespace n ON n.oid = c.relnamespace
            WHERE n.nspname = 'public' AND NOT t.tgisinternal
              AND t.tgname = ANY(@names)
            """;
        string[] names = ["paper_journals_immutable", "paper_journals_no_truncate",
            "paper_lines_immutable", "paper_lines_no_truncate", "paper_audit_immutable",
            "paper_audit_no_truncate", "paper_seals_immutable", "paper_seals_no_truncate",
            "paper_line_same_transaction", "paper_journal_finalize", "paper_journal_line_balance"];
        await using var command = new NpgsqlCommand(sql, connection);
        command.Parameters.AddWithValue("names", names);
        await using var reader = await command.ExecuteReaderAsync();
        var found = new HashSet<string>(StringComparer.Ordinal);
        while (await reader.ReadAsync())
        {
            var name = reader.GetString(0);
            Assert.True(found.Add(name), $"Unexpected duplicate trigger {name}.");
            Assert.Contains(reader.GetChar(1), new[] { 'O', 'A' });
            if (name is "paper_journal_finalize" or "paper_journal_line_balance")
            {
                Assert.True(reader.GetBoolean(2));
                Assert.True(reader.GetBoolean(3));
            }
        }
        Assert.True(found.SetEquals(names));
    }

    private static Task<NpgsqlConnection> OpenAsync() =>
        PaperTestConnection.OpenVerifiedAsync(PaperTestConnection.CreateConfiguration());
}
