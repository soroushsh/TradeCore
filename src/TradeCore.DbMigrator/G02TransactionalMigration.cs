using System.Security.Cryptography;
using System.Text;
using System.Text.Json;
using Microsoft.Extensions.Configuration;
using Npgsql;

namespace TradeCore.DbMigrator;

/// <summary>Exact forward remediation, with a mandatory real failed-transaction rehearsal.</summary>
public static class G02TransactionalMigration
{
    public const string RetentionCompanionsSha256 = "685809C8FB8A1DC163F61F233F6CF2063A55B7587055C71E8FCAE012D8678E6D";
    public const string RetentionWriterSha256 = "01B897C913DE2BD366D848072DAAB6BBE6693C4118EA9CE29CB43B7BA4CDD178";
    public const string ReviewedSha256 = "81F574EA8D3608002F96F537F2BDDAF7C707616A0CE322BF98F3009AD9DC84D9";

    public static async Task<int> RunAsync(IConfiguration configuration, string artifact, string evidenceDirectory,
        TextWriter output, bool verifyOnly = false, CancellationToken cancellationToken = default, bool retentionCompanions = false, bool retentionWriter = false)
    {
        if(retentionCompanions && retentionWriter)throw new ArgumentException("One exact migration must be selected.");
        var reviewedHash = retentionWriter ? RetentionWriterSha256 : retentionCompanions ? RetentionCompanionsSha256 : ReviewedSha256;
        var prerequisiteCount = retentionWriter ? 4 : retentionCompanions ? 3 : 2;
        var targetCount = retentionWriter ? 5 : retentionCompanions ? 4 : 3;
        var expectedGuards = retentionWriter || retentionCompanions ? 15 : 14;
        var bytes = await File.ReadAllBytesAsync(artifact, cancellationToken);
        if (Convert.ToHexString(SHA256.HashData(bytes)) != reviewedHash)
            throw new InvalidOperationException("Transactional migration is not the reviewed artifact.");
        // The entire pinned file is executable SQL. The managed transaction below implements
        // exactly its outer START TRANSACTION/COMMIT, avoiding nested transaction commands.
        var sql = Encoding.UTF8.GetString(bytes);
        // EF emits platform-native transaction framing. Preserve every reviewed
        // body byte and accept only its exact LF or CRLF envelope, never trimming SQL.
        var newline = sql.StartsWith("START TRANSACTION;\r\n",StringComparison.Ordinal) ? "\r\n" : "\n";
        var start = "START TRANSACTION;"+newline;
        var end = "COMMIT;"+newline+newline;
        if (!sql.StartsWith(start, StringComparison.Ordinal) || !sql.EndsWith(end, StringComparison.Ordinal))
            throw new InvalidOperationException("Expected explicit transaction boundaries are absent.");
        var body = sql[start.Length..^end.Length];
        if (Directory.Exists(evidenceDirectory) || File.Exists(evidenceDirectory))
            throw new InvalidOperationException("Evidence directory must be new.");
        Directory.CreateDirectory(evidenceDirectory);
        if (await Preflight.RunAsync(configuration, output, cancellationToken, expectedFinancialMigrations: prerequisiteCount) != 0)
            throw new InvalidOperationException("Migration stopped: prerequisite preflight did not pass.");
        var before = await Snapshot(configuration, cancellationToken);
        await File.WriteAllTextAsync(Path.Combine(evidenceDirectory, "schema-before.json"), before, cancellationToken);
        await Execute(configuration, body, injectFailure: true, cancellationToken);
        var recovered = await Snapshot(configuration, cancellationToken);
        await File.WriteAllTextAsync(Path.Combine(evidenceDirectory, "schema-after-rollback.json"), recovered, cancellationToken);
        if (before != recovered) throw new InvalidOperationException("Failed migration rollback changed recorded database state.");
        if (await Preflight.RunAsync(configuration, output, cancellationToken, expectedFinancialMigrations: prerequisiteCount) != 0)
            throw new InvalidOperationException("Migration stopped: post-rollback prerequisite preflight did not pass.");
        await output.WriteLineAsync("Forced SQLSTATE 22012 after the complete DDL/history body; explicit rollback verified through a fresh connection. Schema, roles, privileges and every table's row fingerprint unchanged.");
        await File.WriteAllTextAsync(Path.Combine(evidenceDirectory, "rollback-verified.json"),
            JsonSerializer.Serialize(new { ArtifactSha256 = reviewedHash, ForcedSqlState = "22012", FreshConnectionStateEqual = true, VerifyOnly = verifyOnly }), cancellationToken);
        if (verifyOnly) return 0;
        await Execute(configuration, body, injectFailure: false, cancellationToken);
        var after = await Snapshot(configuration, cancellationToken);
        await File.WriteAllTextAsync(Path.Combine(evidenceDirectory, "schema-after-commit.json"), after, cancellationToken);
        if (await Preflight.RunAsync(configuration, output, cancellationToken, expectedFinancialMigrations: targetCount) != 0)
            throw new InvalidOperationException("Migration committed; post-migration readiness failed. Inspect recorded state; do not retry.");
        await using var db = new NpgsqlConnection(Preflight.ConnectionFrom(configuration));
        await db.OpenAsync(cancellationToken);
        await using var installed = new NpgsqlCommand("""
            SELECT count(*)=@guards AND bool_and(t.tgenabled='O' AND t.tgdeferrable AND t.tginitdeferred)
            FROM pg_catalog.pg_trigger t JOIN pg_catalog.pg_proc p ON p.oid=t.tgfoid
            JOIN pg_catalog.pg_namespace n ON n.oid=p.pronamespace
            WHERE n.nspname='tc_finance' AND p.proname='validate_member_transaction'
            """, db);
        installed.Parameters.AddWithValue("guards", expectedGuards);
        if (await installed.ExecuteScalarAsync(cancellationToken) is not true)
            throw new InvalidOperationException("Committed migration trigger state is unexpected; do not retry.");
        await output.WriteLineAsync($"Transactional migration committed and independently observed: {Preflight.Database}; {expectedGuards} enabled initially-deferred guards; SHA256={reviewedHash}.");
        return 0;
    }

    private static async Task Execute(IConfiguration configuration, string body, bool injectFailure, CancellationToken ct)
    {
        await using var db = new NpgsqlConnection(Preflight.ConnectionFrom(configuration));
        await db.OpenAsync(ct);
        await using (var enable = new NpgsqlCommand("SET default_transaction_read_only=off", db)) await enable.ExecuteNonQueryAsync(ct);
        await using var tx = await db.BeginTransactionAsync(ct);
        try
        {
            await using (var command = new NpgsqlCommand(body, db, tx) { CommandTimeout = 90 }) await command.ExecuteNonQueryAsync(ct);
            if (injectFailure)
            {
                try
                {
                    await using var failure = new NpgsqlCommand("SELECT 1/0", db, tx);
                    await failure.ExecuteScalarAsync(ct);
                }
                catch (PostgresException ex) when (ex.SqlState == "22012")
                {
                    await tx.RollbackAsync(ct);
                    return;
                }
                throw new InvalidOperationException("Expected rehearsal failure did not occur.");
            }
            // Never retry if the commit acknowledgement is lost. Reconnect and inspect the
            // exact history/function/trigger state using the recorded hash before any action.
            await tx.CommitAsync(ct);
        }
        catch
        {
            // Disposal rolls back any still-open transaction. No destructive Down migration.
            throw;
        }
    }

    private static async Task<string> Snapshot(IConfiguration configuration, CancellationToken ct)
    {
        await using var db = new NpgsqlConnection(Preflight.ConnectionFrom(configuration));
        await db.OpenAsync(ct);
        await using var tx = await db.BeginTransactionAsync(System.Data.IsolationLevel.RepeatableRead, ct);
        await using (var role = new NpgsqlCommand("SET LOCAL ROLE tradecore_paper_ledger_owner", db, tx)) await role.ExecuteNonQueryAsync(ct);
        var result = new SortedDictionary<string, string>(StringComparer.Ordinal);
        await using (var catalog = new NpgsqlCommand("""
            SELECT pg_catalog.json_build_object(
              'columns',(SELECT json_agg(x ORDER BY x.table_name,x.ordinal) FROM
                (SELECT c.relname table_name,a.attname column_name,a.attnum ordinal,pg_catalog.format_type(a.atttypid,a.atttypmod) type,a.attnotnull required,
                  c.relowner::regrole::text owner,c.relacl::text acl,a.attacl::text column_acl
                 FROM pg_catalog.pg_class c JOIN pg_catalog.pg_namespace n ON n.oid=c.relnamespace JOIN pg_catalog.pg_attribute a ON a.attrelid=c.oid
                 WHERE n.nspname='tc_finance' AND c.relkind='r' AND a.attnum>0 AND NOT a.attisdropped) x),
              'constraints',(SELECT json_agg(pg_catalog.pg_get_constraintdef(c.oid) ORDER BY c.conname) FROM pg_catalog.pg_constraint c JOIN pg_catalog.pg_namespace n ON n.oid=c.connamespace WHERE n.nspname='tc_finance'),
              'indexes',(SELECT json_agg(pg_catalog.pg_get_indexdef(c.oid) ORDER BY c.relname) FROM pg_catalog.pg_class c JOIN pg_catalog.pg_namespace n ON n.oid=c.relnamespace WHERE n.nspname='tc_finance' AND c.relkind='i'),
              'functions',(SELECT json_agg(json_build_array(pg_catalog.pg_get_functiondef(p.oid),p.proowner::regrole::text,p.proacl::text) ORDER BY p.proname) FROM pg_catalog.pg_proc p JOIN pg_catalog.pg_namespace n ON n.oid=p.pronamespace WHERE n.nspname='tc_finance'),
              'triggers',(SELECT json_agg(json_build_array(pg_catalog.pg_get_triggerdef(t.oid),t.tgenabled,t.tgdeferrable,t.tginitdeferred) ORDER BY c.relname,t.tgname) FROM pg_catalog.pg_trigger t JOIN pg_catalog.pg_class c ON c.oid=t.tgrelid JOIN pg_catalog.pg_namespace n ON n.oid=c.relnamespace WHERE n.nspname='tc_finance'),
              'schemas',(SELECT json_agg(json_build_array(n.nspname,n.nspowner::regrole::text,n.nspacl::text) ORDER BY n.nspname) FROM pg_catalog.pg_namespace n WHERE n.nspname IN ('tc_finance','public')),
              'roles',(SELECT json_agg(json_build_array(r.rolname,r.rolsuper,r.rolinherit,r.rolcreaterole,r.rolcreatedb,r.rolcanlogin,r.rolreplication,r.rolbypassrls) ORDER BY r.rolname) FROM pg_catalog.pg_roles r WHERE r.rolname LIKE 'tradecore%'),
              'memberships',(SELECT json_agg(json_build_array(m.roleid,m.member,m.grantor,m.admin_option,m.inherit_option,m.set_option) ORDER BY m.roleid,m.member,m.grantor) FROM pg_catalog.pg_auth_members m))::text
            """, db, tx)) result.Add("catalog", (string)(await catalog.ExecuteScalarAsync(ct))!);
        var tables = new List<string>();
        await using (var names = new NpgsqlCommand("SELECT c.relname FROM pg_catalog.pg_class c JOIN pg_catalog.pg_namespace n ON n.oid=c.relnamespace WHERE n.nspname='tc_finance' AND c.relkind='r' ORDER BY c.relname", db, tx))
        await using (var reader = await names.ExecuteReaderAsync(ct)) while (await reader.ReadAsync(ct)) tables.Add(reader.GetString(0));
        foreach (var table in tables)
        {
            var identifier = '"' + table.Replace("\"", "\"\"", StringComparison.Ordinal) + '"';
            await using var rows = new NpgsqlCommand($"SELECT count(*)::text||':'||encode(pg_catalog.sha256(convert_to(coalesce(string_agg(to_jsonb(t)::text,E'\\n' ORDER BY to_jsonb(t)::text),''),'UTF8')),'hex') FROM tc_finance.{identifier} t", db, tx);
            result.Add("rows:" + table, (string)(await rows.ExecuteScalarAsync(ct))!);
        }
        await tx.RollbackAsync(ct);
        return JsonSerializer.Serialize(result, new JsonSerializerOptions { WriteIndented = true });
    }
}
