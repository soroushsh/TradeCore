using System.Security.Cryptography;
using Microsoft.Extensions.Configuration;
using Npgsql;

namespace TradeCore.DbMigrator;

/// <summary>One reviewed additive EF financial foundation migration, exact local target and
/// dedicated migrator credential. No arbitrary SQL, runtime startup migration or retry.</summary>
public static class G02MigrationExecution
{
    public const string ReviewedSha256 = "BEAF1253E8C5DE65877B4D816F5FF54CE441C20CD5AA634EBB7EDBA301477BEB";
    public const string ClosureReviewedSha256 = "1653705FB7504705C7939AEFEBBAB1F22C83DA8DF17E5CFBC7450EB391CA3B3B";

    public static async Task<int> RunAsync(IConfiguration configuration, string artifact,
        string evidenceDirectory, TextWriter output, CancellationToken cancellationToken = default, bool closure = false)
    {
        var bytes = await File.ReadAllBytesAsync(artifact, cancellationToken);
        var expectedHash = closure ? ClosureReviewedSha256 : ReviewedSha256;
        if (Convert.ToHexString(SHA256.HashData(bytes)) != expectedHash)
            throw new InvalidOperationException("G02 migration does not match reviewed artifact.");
        if (Directory.Exists(evidenceDirectory) || File.Exists(evidenceDirectory))
            throw new InvalidOperationException("Migration evidence destination must be new.");
        Directory.CreateDirectory(evidenceDirectory);
        var status = await Preflight.RunAsync(configuration, output, cancellationToken);
        if (status == 1) return 2;
        var settings = new NpgsqlConnectionStringBuilder(Preflight.ConnectionFrom(configuration));
        await using var db = new NpgsqlConnection(settings.ConnectionString);
        await db.OpenAsync(cancellationToken);
        if (!(await LedgerRoleReview.InspectAsync(db, output, _ => { }, cancellationToken)).Safe)
            throw new InvalidOperationException("Unsafe privilege architecture.");
        await using (var identity = new NpgsqlCommand("""
            SELECT current_database()='tradecore_paper_test' AND session_user='tradecore_paper_test_migrator'
              AND current_user=session_user AND current_setting('transaction_read_only')='on'
              AND NOT (rolsuper OR rolcreatedb OR rolcreaterole OR rolreplication OR rolbypassrls)
            FROM pg_catalog.pg_roles WHERE rolname=current_user
            """, db))
            if (await identity.ExecuteScalarAsync(cancellationToken) is not true)
                throw new InvalidOperationException("Unexpected migration identity.");
        await File.WriteAllTextAsync(Path.Combine(evidenceDirectory, "schema-before.json"), await Snapshot(db, cancellationToken), cancellationToken);
        await using (var enable = new NpgsqlCommand("SET default_transaction_read_only=off", db))
            await enable.ExecuteNonQueryAsync(cancellationToken);
        await using (var tx = await db.BeginTransactionAsync(cancellationToken))
        {
            await using (var authority = new NpgsqlCommand("""
                SET LOCAL ROLE tradecore_paper_ledger_owner;
                SET LOCAL search_path=pg_catalog,pg_temp;
                SET LOCAL lock_timeout='2s';
                SET LOCAL statement_timeout='60s';
                SELECT pg_catalog.pg_advisory_xact_lock(741620241204);
                """, db, tx)) await authority.ExecuteNonQueryAsync(cancellationToken);
            await using var command = new NpgsqlCommand(System.Text.Encoding.UTF8.GetString(bytes), db, tx) { CommandTimeout = 90 };
            await command.ExecuteNonQueryAsync(cancellationToken);
            // A thrown/lost COMMIT acknowledgement is never retried. Inspect the original
            // migration history and recorded hash through a new verified session first.
            await tx.CommitAsync(cancellationToken);
        }
        await using (var reset = new NpgsqlCommand("SET default_transaction_read_only=on", db))
            await reset.ExecuteNonQueryAsync(cancellationToken);
        await File.WriteAllTextAsync(Path.Combine(evidenceDirectory, "schema-after.json"), await Snapshot(db, cancellationToken), cancellationToken);
        await output.WriteLineAsync($"G02 additive migration committed; target={Preflight.Database}; SHA256={expectedHash}; execution remains unregistered.");
        if (closure && !await G02SchemaReadiness.InspectAsync(db, output, cancellationToken)) return 2;
        return 0;
    }

    private static async Task<string> Snapshot(NpgsqlConnection db, CancellationToken cancellationToken)
    {
        await using var cmd = new NpgsqlCommand("""
            SELECT pg_catalog.json_build_object('database',current_database(),'session',session_user,
              'columns',(SELECT coalesce(json_agg(x ORDER BY x.table_name,x.ordinal),'[]'::json) FROM
                (SELECT c.relname AS table_name,a.attname AS column_name,a.attnum AS ordinal,
                  pg_catalog.format_type(a.atttypid,a.atttypmod) AS type,a.attnotnull AS required
                 FROM pg_catalog.pg_class c JOIN pg_catalog.pg_namespace n ON n.oid=c.relnamespace
                 JOIN pg_catalog.pg_attribute a ON a.attrelid=c.oid
                 WHERE n.nspname='tc_finance' AND c.relkind='r' AND a.attnum>0 AND NOT a.attisdropped) x),
              'constraints',(SELECT coalesce(json_agg(x ORDER BY x.name),'[]'::json) FROM
                (SELECT con.conname AS name,pg_catalog.pg_get_constraintdef(con.oid) AS definition
                 FROM pg_catalog.pg_constraint con JOIN pg_catalog.pg_namespace n ON n.oid=con.connamespace
                 WHERE n.nspname='tc_finance') x))::text
            """, db);
        return (string)(await cmd.ExecuteScalarAsync(cancellationToken))!;
    }
}
