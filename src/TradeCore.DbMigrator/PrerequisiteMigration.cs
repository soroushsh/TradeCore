using System.Security.Cryptography;
using System.Text;
using Microsoft.Extensions.Configuration;
using Npgsql;

namespace TradeCore.DbMigrator;

/// <summary>Owner-authorized local test bootstrap. Only the exact reviewed EF prerequisite
/// artifact is executable. No runtime, role provisioning, financial writer or Down path.</summary>
public static class PrerequisiteMigration
{
    public const string ReviewedSha256 = "D1D4B83B9923A088B4681627DB32069B875B1353375C3C7DFE2B57BE94FEC3CF";
    public const string PaperReviewedSha256 = "8804147A980B2AE8FB6D32E8B7006086CB08F96FCA6511329ACAD5B4FBC6A3FA";

    public static string ValidateArtifact(byte[] bytes, bool paper = false)
    {
        if (Convert.ToHexString(SHA256.HashData(bytes)) != (paper ? PaperReviewedSha256 : ReviewedSha256))
            throw new InvalidOperationException("Prerequisite artifact differs from reviewed bytes.");
        return new UTF8Encoding(false, true).GetString(bytes);
    }

    public static async Task<int> RunAsync(IConfiguration configuration, string artifactPath,
        string evidenceDirectory, TextWriter output, CancellationToken cancellationToken = default, bool paper = false)
    {
        // Validate and capture once, before credentials or any database work. Never reread after verification.
        var sql = ValidateArtifact(await File.ReadAllBytesAsync(artifactPath, cancellationToken), paper);
        var evidence = Path.GetFullPath(evidenceDirectory);
        if (Directory.Exists(evidence) || File.Exists(evidence))
            throw new InvalidOperationException("Migration evidence destination must be new.");
        Directory.CreateDirectory(evidence);
        var preflight = await Preflight.RunAsync(configuration, output, cancellationToken);
        if (preflight == 1 || (!paper && preflight != 0)) return 2;
        var settings = new NpgsqlConnectionStringBuilder(Preflight.ConnectionFrom(configuration));
        await using var connection = new NpgsqlConnection(settings.ConnectionString);
        await connection.OpenAsync(cancellationToken);
        await using (var identity = new NpgsqlCommand("""
            SELECT current_database() = 'tradecore_paper_test'
              AND session_user = 'tradecore_paper_test_migrator'
              AND current_user = session_user AND current_setting('transaction_read_only') = 'on'
              AND NOT (rolsuper OR rolcreatedb OR rolcreaterole OR rolreplication OR rolbypassrls)
            FROM pg_catalog.pg_roles WHERE rolname=current_user
            """, connection))
            if (await identity.ExecuteScalarAsync(cancellationToken) is not true)
                throw new InvalidOperationException("Migration connection identity is unsafe.");
        if (paper && !(await LedgerRoleReview.InspectAsync(connection, output, _ => { }, cancellationToken)).Safe)
            throw new InvalidOperationException("Ledger privilege architecture is unsafe.");
        var before = await SnapshotAsync(connection, cancellationToken);
        await File.WriteAllTextAsync(Path.Combine(evidence, "schema-before.json"), before, cancellationToken);
        // The script repeats server-side identity/schema/emptiness checks under the effective
        // NOLOGIN owner. Any statement error aborts its transaction; no retry or repair/reset.
        var guarded = sql.Replace("BEGIN;", """
            BEGIN;
            SET LOCAL lock_timeout = '2s';
            SET LOCAL statement_timeout = '60s';
            SELECT pg_catalog.pg_advisory_xact_lock(741620241204);
            """, StringComparison.Ordinal);
        var ownerSql = paper ? "SET default_transaction_read_only = off; SET ROLE tradecore_paper_ledger_owner;"
            : "SET default_transaction_read_only = off; SET ROLE tradecore_paper_test_owner;";
        await using (var enable = new NpgsqlCommand(ownerSql, connection))
            await enable.ExecuteNonQueryAsync(cancellationToken);
        try
        {
            await using var command = new NpgsqlCommand(guarded, connection) { CommandTimeout = 90 };
            await command.ExecuteNonQueryAsync(cancellationToken);
        }
        catch
        {
            // If COMMIT acknowledgement is uncertain, make no retry and retain the evidence.
            // Disposing this unpooled session aborts an uncommitted server transaction.
            await output.WriteLineAsync("Prerequisite outcome requires inspection; no automatic retry or rollback migration.");
            throw;
        }
        await using (var reset = new NpgsqlCommand("RESET ROLE; SET default_transaction_read_only = on;", connection))
            await reset.ExecuteNonQueryAsync(cancellationToken);
        await File.WriteAllTextAsync(Path.Combine(evidence, "schema-after.json"), await SnapshotAsync(connection, cancellationToken), cancellationToken);
        await output.WriteLineAsync($"Reviewed {(paper ? "legacy paper scaffold" : "prerequisite")} script committed on {Preflight.Database}; SHA256={(paper ? PaperReviewedSha256 : ReviewedSha256)}. No execution enabled.");
        var verification = await Preflight.RunAsync(configuration, output, cancellationToken);
        return verification == 1 ? 1 : 0;
    }

    private static async Task<string> SnapshotAsync(NpgsqlConnection connection, CancellationToken cancellationToken)
    {
        await using var command = new NpgsqlCommand("""
            SELECT pg_catalog.json_build_object(
              'database', current_database(), 'session', session_user, 'effective', current_user,
              'serverVersion', current_setting('server_version'),
              'relations', (SELECT coalesce(json_agg(x ORDER BY x.name),'[]'::json)
                FROM (SELECT c.relname AS name, c.relkind AS kind, pg_catalog.pg_get_userbyid(c.relowner) AS owner
                  FROM pg_catalog.pg_class c JOIN pg_catalog.pg_namespace n ON n.oid=c.relnamespace WHERE n.nspname='public') x),
              'columns', (SELECT coalesce(json_agg(x ORDER BY x.table_name,x.ordinal_position),'[]'::json)
                FROM (SELECT c.relname AS table_name,a.attname AS column_name,a.attnum AS ordinal_position,
                    pg_catalog.format_type(a.atttypid,a.atttypmod) AS data_type,a.attnotnull AS not_null
                  FROM pg_catalog.pg_attribute a JOIN pg_catalog.pg_class c ON c.oid=a.attrelid
                  JOIN pg_catalog.pg_namespace n ON n.oid=c.relnamespace
                  WHERE n.nspname='public' AND a.attnum>0 AND NOT a.attisdropped AND c.relkind IN ('r','p')) x),
              'constraints', (SELECT coalesce(json_agg(x ORDER BY x.name),'[]'::json)
                FROM (SELECT con.conname AS name,pg_catalog.pg_get_constraintdef(con.oid) AS definition
                  FROM pg_catalog.pg_constraint con JOIN pg_catalog.pg_namespace n ON n.oid=con.connamespace WHERE n.nspname='public') x),
              'indexes', (SELECT coalesce(json_agg(x ORDER BY x.indexname),'[]'::json)
                FROM (SELECT tablename,indexname,indexdef FROM pg_catalog.pg_indexes WHERE schemaname='public') x)
            )::text
            """, connection);
        return (string)(await command.ExecuteScalarAsync(cancellationToken))!;
    }
}
