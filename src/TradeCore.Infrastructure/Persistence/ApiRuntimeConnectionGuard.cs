using System.Data.Common;
using System.Text;
using Microsoft.EntityFrameworkCore.Diagnostics;
using Npgsql;

namespace TradeCore.Infrastructure.Persistence;

/// <summary>
/// API-only connection gate. Configuration selects the expected database/login;
/// server catalogs establish actual session privileges on every EF open.
/// This is not a financial schema/freshness attestation or a defence against a DBA.
/// </summary>
public sealed class ApiRuntimeConnectionGuard(string? expectedDatabase, string? expectedLogin) : DbConnectionInterceptor
{
    private static readonly UTF8Encoding StrictUtf8 = new(false, true);
    public override InterceptionResult ConnectionOpening(DbConnection connection, ConnectionEventData eventData, InterceptionResult result)
    { ValidateConfiguration(connection); return result; }

    public override ValueTask<InterceptionResult> ConnectionOpeningAsync(DbConnection connection, ConnectionEventData eventData,
        InterceptionResult result, CancellationToken cancellationToken = default)
    { ValidateConfiguration(connection); return ValueTask.FromResult(result); }

    public override void ConnectionOpened(DbConnection connection, ConnectionEndEventData eventData)
    {
        try
        {
            using var command = CreateProbe(connection);
            if (command.ExecuteScalar() is not true) throw Denied();
        }
        catch
        {
            try { connection.Close(); } catch { /* Deny even if cleanup also fails. */ }
            throw Denied();
        }
    }

    public override async Task ConnectionOpenedAsync(DbConnection connection, ConnectionEndEventData eventData,
        CancellationToken cancellationToken = default)
    {
        try { await VerifySessionAsync(connection, cancellationToken); }
        catch (OperationCanceledException)
        {
            try { await connection.CloseAsync(); } catch { /* Preserve cancellation, never admit the session. */ }
            throw;
        }
        catch
        {
            try { await connection.CloseAsync(); } catch { /* Deny even if cleanup also fails. */ }
            throw Denied();
        }
    }

    internal void ValidateConfiguration(DbConnection connection)
    {
        if (connection is not NpgsqlConnection || !ValidName(expectedDatabase) || !ValidName(expectedLogin)) throw Denied();
        NpgsqlConnectionStringBuilder settings;
        try { settings = new(connection.ConnectionString); }
        catch (ArgumentException) { throw Denied(); }
        if (settings.Database != expectedDatabase || settings.Username != expectedLogin ||
            settings.SslMode != SslMode.VerifyFull || settings.GssEncryptionMode != GssEncryptionMode.Disable ||
            settings.Multiplexing || settings.PersistSecurityInfo)
            throw Denied();
    }

    // Internal test visibility is not an authorization carrier: production EF hooks
    // execute this query on the actual newly opened connection, never caller DATA.
    internal async Task VerifySessionAsync(DbConnection connection, CancellationToken cancellationToken = default)
    {
        await using var command = CreateProbe(connection);
        if (await command.ExecuteScalarAsync(cancellationToken) is not true) throw Denied();
    }

    private DbCommand CreateProbe(DbConnection connection)
    {
        ValidateConfiguration(connection);
        var command = connection.CreateCommand();
        command.CommandText = ProbeSql;
        command.CommandTimeout = 5; // Engineering probe timeout, not a financial/recovery policy.
        var database = command.CreateParameter(); database.ParameterName = "database"; database.Value = expectedDatabase!;
        var login = command.CreateParameter(); login.ParameterName = "login"; login.Value = expectedLogin!;
        command.Parameters.Add(database); command.Parameters.Add(login);
        return command;
    }

    private static bool ValidName(string? value)
    {
        if (string.IsNullOrWhiteSpace(value) || value.IndexOf('\0') >= 0) return false;
        try { return StrictUtf8.GetByteCount(value) <= 63; }
        catch (EncoderFallbackException) { return false; }
    }

    private static InvalidOperationException Denied() => new("API database runtime identity or privileges are not approved.");

    // No application-data read, role assumption, migration or mutation. All names
    // are catalog-qualified to avoid a hostile connection search_path.
    internal const string ProbeSql = """
        SELECT session_user OPERATOR(pg_catalog.=) @login AND current_user OPERATOR(pg_catalog.=) session_user
          AND pg_catalog.current_database() OPERATOR(pg_catalog.=) @database AND r.rolcanlogin
          AND NOT (r.rolsuper OR r.rolcreatedb OR r.rolcreaterole OR r.rolreplication OR r.rolbypassrls)
          AND COALESCE((SELECT ssl FROM pg_catalog.pg_stat_ssl WHERE pid OPERATOR(pg_catalog.=) pg_catalog.pg_backend_pid()),false)
          AND d.datdba OPERATOR(pg_catalog.<>) r.oid
          AND NOT EXISTS (SELECT 1 FROM pg_catalog.pg_roles other
            WHERE other.oid OPERATOR(pg_catalog.<>) r.oid AND pg_catalog.pg_has_role(r.oid,other.oid,'MEMBER'))
          AND NOT pg_catalog.has_database_privilege(r.oid,d.oid,'CREATE')
          AND NOT pg_catalog.has_database_privilege(r.oid,d.oid,'TEMP')
          -- Namespace names are not a privilege boundary. Include system and
          -- information schemas, effective PUBLIC/inherited grants, and owners
          -- who revoked their own CREATE but retain the right to regrant it.
          AND NOT EXISTS (SELECT 1 FROM pg_catalog.pg_namespace n WHERE n.nspowner OPERATOR(pg_catalog.=) r.oid
            OR pg_catalog.has_schema_privilege(r.oid,n.oid,'CREATE'))
          AND NOT EXISTS (SELECT 1 FROM pg_catalog.pg_class c WHERE c.relowner OPERATOR(pg_catalog.=) r.oid)
          AND NOT EXISTS (SELECT 1 FROM pg_catalog.pg_proc p WHERE p.proowner OPERATOR(pg_catalog.=) r.oid)
          AND NOT EXISTS (SELECT 1 FROM pg_catalog.pg_type t WHERE t.typowner OPERATOR(pg_catalog.=) r.oid)
          AND NOT EXISTS (SELECT 1 FROM pg_catalog.pg_class c
            JOIN pg_catalog.pg_namespace n ON n.oid OPERATOR(pg_catalog.=) c.relnamespace
            WHERE n.nspname OPERATOR(pg_catalog.=) 'tc_finance'
              AND (c.relkind OPERATOR(pg_catalog.=) 'r' OR c.relkind OPERATOR(pg_catalog.=) 'p'
                OR c.relkind OPERATOR(pg_catalog.=) 'v' OR c.relkind OPERATOR(pg_catalog.=) 'm'
                OR c.relkind OPERATOR(pg_catalog.=) 'f')
              AND (pg_catalog.has_table_privilege(r.oid,c.oid,'SELECT,INSERT,UPDATE,DELETE,TRUNCATE,REFERENCES,TRIGGER,MAINTAIN')
                OR pg_catalog.has_any_column_privilege(r.oid,c.oid,'SELECT,INSERT,UPDATE,REFERENCES')))
          AND NOT EXISTS (SELECT 1 FROM pg_catalog.pg_proc p
            JOIN pg_catalog.pg_namespace n ON n.oid OPERATOR(pg_catalog.=) p.pronamespace
            WHERE n.nspname OPERATOR(pg_catalog.=) 'tc_finance'
              AND pg_catalog.has_function_privilege(r.oid,p.oid,'EXECUTE'))
        FROM pg_catalog.pg_database d CROSS JOIN pg_catalog.pg_roles r
        WHERE d.datname OPERATOR(pg_catalog.=) pg_catalog.current_database() AND r.rolname OPERATOR(pg_catalog.=) session_user
        """;
}
