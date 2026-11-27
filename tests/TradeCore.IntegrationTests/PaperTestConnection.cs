using Microsoft.Extensions.Configuration;
using Npgsql;

namespace TradeCore.IntegrationTests;

/// <summary>Fail-closed test-only PostgreSQL connection. Never start a test transaction before verification.</summary>
internal static class PaperTestConnection
{
    internal const string ConfigurationKey = "ConnectionStrings:PaperTradingTest";
    internal const string ExpectedDatabase = "tradecore_paper_test";
    internal const string ExpectedRunner = "tradecore_paper_test_runner";

    internal sealed record Identity(string Database, string CurrentUser, string SessionUser,
        bool ElevatedRole, bool DatabaseCreate, bool TemporaryTables, bool SchemaCreate,
        bool OwnsObjects, bool PrivilegedMembership, bool SafeSearchPath, bool EvidenceDeletionPrivilege, bool MigrationTablePrivilege);

    internal static IConfigurationRoot CreateConfiguration()
    {
        try { return new ConfigurationBuilder().AddUserSecrets<Program>(optional: true).Build(); }
        catch (Exception) { throw new InvalidOperationException("Paper test configuration could not be loaded."); }
    }

    internal static string ReadConnection(IConfiguration configuration)
    {
        var value = configuration[ConfigurationKey];
        if (string.IsNullOrWhiteSpace(value)) throw new InvalidOperationException("Dedicated paper test configuration is missing.");
        try
        {
            var builder = new NpgsqlConnectionStringBuilder(value);
            if (!string.Equals(builder.Host, "localhost", StringComparison.OrdinalIgnoreCase) || builder.Port != 5432 ||
                !string.Equals(builder.Database, ExpectedDatabase, StringComparison.Ordinal) ||
                !string.Equals(builder.Username, ExpectedRunner, StringComparison.Ordinal) || !string.IsNullOrEmpty(builder.Options))
                throw new InvalidOperationException("Unexpected paper test connection target or role.");
            // Session startup sets the path; reject arbitrary startup options and do not pool
            // sessions, so each test connection is independently authenticated and checked.
            builder.SearchPath = "public,pg_temp";
            builder.Pooling = false;
            builder.Multiplexing = false;
            builder.Enlist = false;
            builder.IncludeErrorDetail = false;
            return builder.ConnectionString;
        }
        catch (Exception ex) when (ex is ArgumentException or FormatException or NotSupportedException)
        { throw new InvalidOperationException("Dedicated paper test configuration is invalid."); }
    }

    internal static void ValidateIdentity(Identity identity)
    {
        if (identity.Database != ExpectedDatabase || identity.CurrentUser != ExpectedRunner || identity.SessionUser != ExpectedRunner ||
            identity.ElevatedRole || identity.DatabaseCreate || identity.TemporaryTables || identity.SchemaCreate || identity.OwnsObjects || identity.PrivilegedMembership || !identity.SafeSearchPath || identity.EvidenceDeletionPrivilege || identity.MigrationTablePrivilege)
            throw new InvalidOperationException("Paper test database identity or privileges are unsafe.");
    }

    internal static async Task<NpgsqlConnection> OpenVerifiedAsync(IConfiguration configuration, CancellationToken cancellationToken = default,
        bool readOnly = true)
    {
        if (!readOnly) throw new InvalidOperationException("Only read-only paper test connections are authorized.");
        var settings = new NpgsqlConnectionStringBuilder(ReadConnection(configuration));
        // Fixed client startup option, never caller-selected SQL/options or a credential change.
        // Even the identity SELECT runs in a server-enforced read-only implicit transaction.
        if (readOnly) settings.Options = "-c default_transaction_read_only=on";
        var connection = new NpgsqlConnection(settings.ConnectionString);
        try
        {
            await connection.OpenAsync(cancellationToken);
            if (readOnly)
            {
                await using var check = new NpgsqlCommand("SELECT current_setting('transaction_read_only')", connection);
                if ((string?)await check.ExecuteScalarAsync(cancellationToken) != "on")
                    throw new InvalidOperationException("Read-only connection required.");
            }
            const string sql = """
                SELECT current_database(), current_user, session_user,
                  r.rolsuper OR r.rolcreatedb OR r.rolcreaterole OR r.rolreplication OR r.rolbypassrls,
                  has_database_privilege(current_user, current_database(), 'CREATE'),
                  has_database_privilege(current_user, current_database(), 'TEMPORARY'),
                  EXISTS (SELECT 1 FROM pg_namespace n WHERE n.nspname <> 'information_schema' AND n.nspname NOT LIKE 'pg_%'
                          AND has_schema_privilege(current_user::regrole::oid, n.oid, 'CREATE')),
                  (EXISTS (SELECT 1 FROM pg_class c JOIN pg_namespace n ON n.oid=c.relnamespace
                          WHERE n.nspname <> 'information_schema' AND n.nspname NOT LIKE 'pg_%'
                          AND pg_has_role(current_user::regrole::oid, c.relowner, 'MEMBER'))
                   OR EXISTS (SELECT 1 FROM pg_proc p JOIN pg_namespace n ON n.oid=p.pronamespace
                          WHERE n.nspname <> 'information_schema' AND n.nspname NOT LIKE 'pg_%'
                          AND pg_has_role(current_user::regrole::oid, p.proowner, 'MEMBER'))
                   OR EXISTS (SELECT 1 FROM pg_namespace n WHERE n.nspname <> 'information_schema' AND n.nspname NOT LIKE 'pg_%'
                          AND pg_has_role(current_user::regrole::oid, n.nspowner, 'MEMBER'))),
                  EXISTS (SELECT 1 FROM pg_roles p WHERE p.oid <> current_user::regrole::oid
                          AND (p.rolsuper OR p.rolcreatedb OR p.rolcreaterole OR p.rolreplication OR p.rolbypassrls
                               OR p.oid=(SELECT datdba FROM pg_database WHERE datname=current_database())
                               OR p.rolname IN ('tradecore_paper_test_owner', 'tradecore_paper_test_migrator', 'tradecore_paper_ledger_owner'))
                          AND pg_has_role(current_user::regrole::oid, p.oid, 'MEMBER')),
                  current_schema()='public' AND replace(current_setting('search_path'),' ','')='public,pg_temp',
                  EXISTS (SELECT 1 FROM pg_class c JOIN pg_namespace n ON n.oid=c.relnamespace
                          WHERE n.nspname <> 'information_schema' AND n.nspname NOT LIKE 'pg_%' AND c.relkind IN ('r','p')
                          AND has_table_privilege(current_user::regrole::oid, c.oid, 'DELETE,TRUNCATE')),
                  EXISTS (SELECT 1 FROM pg_class c JOIN pg_namespace n ON n.oid=c.relnamespace
                          WHERE n.nspname <> 'information_schema' AND n.nspname NOT LIKE 'pg_%' AND c.relkind IN ('r','p')
                          AND (has_table_privilege(current_user::regrole::oid, c.oid, 'TRIGGER,REFERENCES')
                               OR has_any_column_privilege(current_user::regrole::oid, c.oid, 'REFERENCES')))
                FROM pg_roles r WHERE r.rolname=current_user
                """;
            await using var command = new NpgsqlCommand(sql, connection);
            await using var reader = await command.ExecuteReaderAsync(cancellationToken);
            if (!await reader.ReadAsync(cancellationToken)) throw new InvalidOperationException();
            ValidateIdentity(new(reader.GetString(0), reader.GetString(1), reader.GetString(2), reader.GetBoolean(3),
                reader.GetBoolean(4), reader.GetBoolean(5), reader.GetBoolean(6), reader.GetBoolean(7), reader.GetBoolean(8), reader.GetBoolean(9), reader.GetBoolean(10), reader.GetBoolean(11)));
            return connection;
        }
        catch (OperationCanceledException) { await connection.DisposeAsync(); throw; }
        catch { await connection.DisposeAsync(); throw new InvalidOperationException("Paper test connection identity or privileges could not be verified."); }
    }
}
