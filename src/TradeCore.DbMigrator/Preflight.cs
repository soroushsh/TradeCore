using Microsoft.Extensions.Configuration;
using Npgsql;

namespace TradeCore.DbMigrator;

public static class Preflight
{
    public const string SecretKey = "ConnectionStrings:PaperTradingMigrator";
    public const string Database = "tradecore_paper_test";
    public const string Login = "tradecore_paper_test_migrator";
    public static readonly string[] Prerequisites = [
        "20261126002458_InitialFoundation", "20261126003804_IdentityAndPreferences",
        "20261126010906_RiskProfilesAndPolicies", "20261126011030_RiskDecisions",
        "20261126011711_RiskProfileConcurrency", "20261126012057_SignalPolicyConcurrency",
        "20261126012548_RiskProfileAccountScope", "20261126013707_MessagingOutbox"];

    public sealed record Identity(string Database, string Login, string EffectiveRole, bool Elevated,
        bool UnsafeMembership, bool DirectOwnership, bool DestructiveRights, bool SafeSchema, bool ReadOnly,
        bool TrustedDatabaseOwner);

    // Production configuration is constructed only from this project's User Secrets.
    public static IConfigurationRoot CreateConfiguration() => new ConfigurationBuilder()
        .AddUserSecrets(typeof(Preflight).Assembly, optional: true).Build();

    public static string ConnectionFrom(IConfiguration config)
    {
        var value = config[SecretKey];
        if (string.IsNullOrWhiteSpace(value)) throw new InvalidOperationException("Dedicated migrator secret is missing.");
        try
        {
            var b = new NpgsqlConnectionStringBuilder(value);
            if (!string.Equals(b.Host, "localhost", StringComparison.OrdinalIgnoreCase) || b.Port != 5432 ||
                b.Database != Database || b.Username != Login || string.IsNullOrWhiteSpace(b.Password) || !string.IsNullOrEmpty(b.Options))
                throw new InvalidOperationException("Unexpected migrator target or configuration.");
            b.SearchPath = "public,pg_temp";
            b.Options = "-c default_transaction_read_only=on";
            b.Pooling = false; b.Enlist = false; b.Multiplexing = false; b.IncludeErrorDetail = false;
            return b.ConnectionString;
        }
        catch (Exception ex) when (ex is ArgumentException or FormatException or NotSupportedException)
        { throw new InvalidOperationException("Dedicated migrator configuration is invalid."); }
    }

    public static void VerifyIdentity(Identity identity)
    {
        if (identity.Database != Database || identity.Login != Login || identity.EffectiveRole != Login ||
            identity.Elevated || identity.UnsafeMembership || identity.DirectOwnership || identity.DestructiveRights ||
            !identity.SafeSchema || !identity.ReadOnly || !identity.TrustedDatabaseOwner)
            throw new InvalidOperationException("Database identity, role, privileges or schema are unsafe.");
    }

    public static bool PrerequisitesReady(long objectCount, bool owner, bool canSetOwner, bool schemaSafe,
        bool ownerSchemaRights, bool runtimeSeparated) =>
        objectCount == 0 && owner && canSetOwner && schemaSafe && ownerSchemaRights && runtimeSeparated;

    public static async Task<int> RunAsync(IConfiguration config, TextWriter output, CancellationToken cancellationToken = default,
        Func<NpgsqlConnection, CancellationToken, Task>? open = null, int expectedFinancialMigrations = 5)
    {
        string connection;
        try { connection = ConnectionFrom(config); }
        catch (Exception ex) { await output.WriteLineAsync(PreflightDiagnostics.Format(PreflightStage.ConnectionResolution, ex)); return 1; }
        await output.WriteLineAsync($"Configuration: {SecretKey} loaded and validated; credentials omitted.");
        var stage = PreflightStage.ConnectionOpen;
        try
        {
            await using var db = new NpgsqlConnection(connection);
            if (open is null) await db.OpenAsync(cancellationToken); else await open(db, cancellationToken);
            const string verify = """
                WITH trusted_database_owner AS (
                  SELECT own.oid FROM pg_catalog.pg_database d JOIN pg_catalog.pg_roles own ON own.oid=d.datdba
                  WHERE d.datname=current_database() AND own.rolname='tradecore_paper_test_owner'
                    AND NOT own.rolcanlogin AND NOT own.rolsuper AND NOT own.rolcreatedb AND NOT own.rolcreaterole
                    AND NOT own.rolreplication AND NOT own.rolbypassrls
                ), expected_owner_path AS (
                  SELECT oid FROM trusted_database_owner WHERE pg_catalog.pg_has_role(current_user,oid,'MEMBER')
                    AND pg_catalog.pg_has_role(current_user,oid,'SET')
                ), unsafe_roles AS (
                  SELECT p.rolname FROM pg_catalog.pg_roles p WHERE p.oid <> current_user::regrole::oid
                    AND (p.rolsuper OR p.rolcreatedb OR p.rolcreaterole OR p.rolreplication OR p.rolbypassrls
                      OR (p.rolname NOT IN ('tradecore_paper_test_owner','tradecore_paper_ledger_owner')
                        AND NOT (p.rolname='pg_database_owner' AND EXISTS (SELECT 1 FROM expected_owner_path)) AND
                         (EXISTS (SELECT 1 FROM pg_catalog.pg_database d WHERE d.datdba=p.oid)
                          OR EXISTS (SELECT 1 FROM pg_catalog.pg_namespace n WHERE n.nspname NOT LIKE 'pg_%' AND n.nspname<>'information_schema' AND n.nspowner=p.oid)
                          OR EXISTS (SELECT 1 FROM pg_catalog.pg_class c JOIN pg_catalog.pg_namespace n ON n.oid=c.relnamespace
                            WHERE n.nspname NOT LIKE 'pg_%' AND n.nspname<>'information_schema' AND c.relowner=p.oid)
                          OR EXISTS (SELECT 1 FROM pg_catalog.pg_proc f JOIN pg_catalog.pg_namespace n ON n.oid=f.pronamespace
                            WHERE n.nspname NOT LIKE 'pg_%' AND n.nspname<>'information_schema' AND f.proowner=p.oid))))
                    AND pg_catalog.pg_has_role(current_user::regrole::oid,p.oid,'MEMBER')
                )
                SELECT current_database(), session_user, current_user,
                  r.rolsuper OR r.rolcreatedb OR r.rolcreaterole OR r.rolreplication OR r.rolbypassrls,
                  EXISTS (SELECT 1 FROM unsafe_roles),
                  EXISTS (SELECT 1 FROM pg_catalog.pg_database d WHERE d.datdba=r.oid)
                    OR EXISTS (SELECT 1 FROM pg_catalog.pg_class c JOIN pg_catalog.pg_namespace n ON n.oid=c.relnamespace
                      WHERE n.nspname NOT LIKE 'pg_%' AND n.nspname <> 'information_schema' AND c.relowner=r.oid)
                    OR EXISTS (SELECT 1 FROM pg_catalog.pg_namespace n WHERE n.nspname NOT LIKE 'pg_%'
                      AND n.nspname <> 'information_schema' AND n.nspowner=r.oid)
                    OR EXISTS (SELECT 1 FROM pg_catalog.pg_proc p JOIN pg_catalog.pg_namespace n ON n.oid=p.pronamespace
                      WHERE n.nspname NOT LIKE 'pg_%' AND n.nspname <> 'information_schema' AND p.proowner=r.oid),
                  EXISTS (SELECT 1 FROM pg_catalog.pg_class c JOIN pg_catalog.pg_namespace n ON n.oid=c.relnamespace
                    WHERE n.nspname NOT LIKE 'pg_%' AND n.nspname <> 'information_schema' AND c.relkind IN ('r','p')
                      AND pg_catalog.has_table_privilege(r.oid,c.oid,'DELETE,TRUNCATE')),
                  pg_catalog.current_schema()='public' AND replace(current_setting('search_path'),' ','')='public,pg_temp',
                  current_setting('transaction_read_only')='on',
                  ARRAY(SELECT rolname FROM unsafe_roles ORDER BY rolname),
                  EXISTS (SELECT 1 FROM trusted_database_owner)
                FROM pg_catalog.pg_roles r WHERE r.rolname=current_user
                """;
            stage = PreflightStage.IdentityQuery;
            await using (var command = new NpgsqlCommand(verify, db))
            await using (var reader = await command.ExecuteReaderAsync(cancellationToken))
            {
                stage = PreflightStage.IdentityResult;
                if (!await reader.ReadAsync(cancellationToken)) throw new InvalidOperationException();
                var identity = new Identity(reader.GetString(0), reader.GetString(1), reader.GetString(2), reader.GetBoolean(3),
                    reader.GetBoolean(4), reader.GetBoolean(5), reader.GetBoolean(6), reader.GetBoolean(7), reader.GetBoolean(8), reader.GetBoolean(10));
                stage = PreflightStage.IdentityValidation;
                await output.WriteLineAsync($"Identity matches: database={identity.Database == Database}; login={identity.Login == Login}; effective role={identity.EffectiveRole == Login}.");
                await output.WriteLineAsync($"Safety checks: elevated={identity.Elevated}; unsafe membership={identity.UnsafeMembership}; direct ownership={identity.DirectOwnership}; destructive rights={identity.DestructiveRights}; public search path={identity.SafeSchema}; read-only={identity.ReadOnly}; trusted database owner={identity.TrustedDatabaseOwner}.");
                if (identity.UnsafeMembership)
                {
                    var names = reader.GetFieldValue<string[]>(9);
                    await output.WriteLineAsync("Flagged memberships: " + string.Join(", ", names.Select(name => name is "pg_database_owner" or "tradecore_paper_test_owner" or "tradecore_paper_ledger_owner" ? name : "unexpected role (name omitted)")));
                }
                VerifyIdentity(identity);
            }
            await output.WriteLineAsync("Verified query: IdentityQuery.");
            await output.WriteLineAsync($"Database: {Database}; login: {Login}; effective role: {Login}; schema: public; read-only: yes.");
            return await InspectAsync(db, output, value => stage = value, cancellationToken, expectedFinancialMigrations);
        }
        catch (Exception ex) { await output.WriteLineAsync(PreflightDiagnostics.Format(stage, ex)); return 1; }
    }

    private static async Task<int> InspectAsync(NpgsqlConnection db, TextWriter output, Action<PreflightStage> stage, CancellationToken cancellationToken, int expectedFinancialMigrations)
    {
        async Task<T> ReadAsync<T>(PreflightStage queryStage, string sql, Func<NpgsqlDataReader, T> read)
        {
            stage(queryStage);
            await using var command = new NpgsqlCommand(sql, db);
            await using var reader = await command.ExecuteReaderAsync(cancellationToken);
            if (!await reader.ReadAsync(cancellationToken)) throw new InvalidOperationException();
            var result = read(reader);
            await output.WriteLineAsync($"Verified query: {queryStage}.");
            return result;
        }

        var (schemas, objects) = await ReadAsync(PreflightStage.SchemaInventoryQuery, """
            SELECT ARRAY(SELECT nspname FROM pg_catalog.pg_namespace ORDER BY nspname),
              (SELECT count(*) FROM pg_catalog.pg_class c JOIN pg_catalog.pg_namespace n ON n.oid=c.relnamespace WHERE n.nspname='public')
                + (SELECT count(*) FROM pg_catalog.pg_proc p JOIN pg_catalog.pg_namespace n ON n.oid=p.pronamespace WHERE n.nspname='public')
                + (SELECT count(*) FROM pg_catalog.pg_type t JOIN pg_catalog.pg_namespace n ON n.oid=t.typnamespace WHERE n.nspname='public')
            """, r => (r.GetFieldValue<string[]>(0), r.GetInt64(1)));

        var (history, canReadHistory) = await ReadAsync(PreflightStage.HistoryVisibilityQuery, """
            SELECT pg_catalog.to_regclass('public."__EFMigrationsHistory"') IS NOT NULL,
              coalesce(pg_catalog.has_table_privilege(current_user,pg_catalog.to_regclass('public."__EFMigrationsHistory"'),'SELECT'),false)
            """, r => (r.GetBoolean(0), r.GetBoolean(1)));

        var (owner, ledgerOwner) = await ReadAsync(PreflightStage.OwnerRolesQuery, """
            SELECT EXISTS (SELECT 1 FROM pg_catalog.pg_roles WHERE rolname='tradecore_paper_test_owner' AND NOT rolcanlogin AND NOT rolsuper AND NOT rolcreatedb AND NOT rolcreaterole AND NOT rolreplication AND NOT rolbypassrls),
              EXISTS (SELECT 1 FROM pg_catalog.pg_roles WHERE rolname='tradecore_paper_ledger_owner' AND NOT rolcanlogin AND NOT rolsuper AND NOT rolcreatedb AND NOT rolcreaterole AND NOT rolreplication AND NOT rolbypassrls)
            """, r => (r.GetBoolean(0), r.GetBoolean(1)));

        var (canSetOwner, canSetLedger, schemaSafe, ownerSchemaRights) = await ReadAsync(PreflightStage.RolePermissionsQuery, """
            SELECT EXISTS (SELECT 1 FROM pg_catalog.pg_roles p WHERE p.rolname='tradecore_paper_test_owner' AND pg_catalog.pg_has_role(current_user,p.oid,'SET')),
              EXISTS (SELECT 1 FROM pg_catalog.pg_roles p WHERE p.rolname='tradecore_paper_ledger_owner' AND pg_catalog.pg_has_role(current_user,p.oid,'SET')),
              EXISTS (SELECT 1 FROM pg_catalog.pg_namespace n WHERE n.nspname='public'
                AND pg_catalog.pg_get_userbyid(n.nspowner) IN ('pg_database_owner','tradecore_paper_test_owner')
                AND NOT EXISTS (SELECT 1 FROM pg_catalog.aclexplode(coalesce(n.nspacl,pg_catalog.acldefault('n',n.nspowner))) a WHERE a.grantee=0 AND a.privilege_type='CREATE')
                AND NOT EXISTS (SELECT 1 FROM pg_catalog.pg_roles p WHERE NOT p.rolsuper AND p.rolname NOT IN
                  ('pg_database_owner','tradecore_paper_test_owner','tradecore_paper_test_migrator','tradecore_paper_ledger_owner')
                  AND pg_catalog.has_schema_privilege(p.oid,n.oid,'CREATE'))),
              EXISTS (SELECT 1 FROM pg_catalog.pg_roles p JOIN pg_catalog.pg_namespace n ON n.nspname='public'
                WHERE p.rolname='tradecore_paper_test_owner' AND pg_catalog.has_schema_privilege(p.oid,n.oid,'USAGE')
                  AND pg_catalog.has_schema_privilege(p.oid,n.oid,'CREATE'))
            """, r => (r.GetBoolean(0), r.GetBoolean(1), r.GetBoolean(2), r.GetBoolean(3)));

        var runtimeSeparated = await ReadAsync(PreflightStage.RuntimeSeparationQuery, """
            SELECT EXISTS (SELECT 1 FROM pg_catalog.pg_roles runner JOIN pg_catalog.pg_roles app ON app.rolname='tradecore_paper_test_app'
                JOIN pg_catalog.pg_roles own ON own.rolname='tradecore_paper_test_owner'
                WHERE runner.rolname='tradecore_paper_test_runner' AND runner.rolcanlogin AND NOT runner.rolsuper
                  AND NOT runner.rolcreatedb AND NOT runner.rolcreaterole AND NOT runner.rolreplication AND NOT runner.rolbypassrls
                  AND NOT app.rolcanlogin AND NOT app.rolsuper AND NOT app.rolcreatedb AND NOT app.rolcreaterole AND NOT app.rolreplication AND NOT app.rolbypassrls
                  AND NOT pg_catalog.pg_has_role(runner.oid,own.oid,'MEMBER') AND NOT pg_catalog.pg_has_role(app.oid,own.oid,'MEMBER')
                  AND NOT pg_catalog.pg_has_role(runner.oid,current_user::regrole::oid,'MEMBER')
                  AND NOT pg_catalog.pg_has_role(app.oid,current_user::regrole::oid,'MEMBER')
                  AND NOT EXISTS (SELECT 1 FROM pg_catalog.pg_roles ledger WHERE ledger.rolname='tradecore_paper_ledger_owner'
                    AND (pg_catalog.pg_has_role(runner.oid,ledger.oid,'MEMBER') OR pg_catalog.pg_has_role(app.oid,ledger.oid,'MEMBER'))))
            """, r => r.GetBoolean(0));

        var missingRoles = await ReadAsync(PreflightStage.MissingRolesQuery, """
            SELECT ARRAY(SELECT required.name FROM unnest(ARRAY['tradecore_paper_test_owner','tradecore_paper_ledger_owner',
                'tradecore_paper_test_app','tradecore_paper_test_runner']) AS required(name)
                WHERE NOT EXISTS (SELECT 1 FROM pg_catalog.pg_roles r WHERE r.rolname=required.name) ORDER BY required.name)
            """, r => r.GetFieldValue<string[]>(0));
        var roleReview = await LedgerRoleReview.InspectAsync(db, output, stage, cancellationToken);
        stage(PreflightStage.Readiness);
        await output.WriteLineAsync("Schemas: " + string.Join(", ", schemas));
        await output.WriteLineAsync("Required prerequisites: " + string.Join(", ", Prerequisites));
        await output.WriteLineAsync("Missing roles: " + (missingRoles.Length == 0 ? "none" : string.Join(", ", missingRoles)));
        await output.WriteLineAsync($"Prerequisite owner: {(owner ? "present" : "missing or unsafe")}; ledger owner: {(ledgerOwner ? "present" : "missing or unsafe")}.");
        await output.WriteLineAsync($"Permissions: SET prerequisite owner={canSetOwner}; owner USAGE/CREATE={ownerSchemaRights}; SET ledger owner={canSetLedger}; public schema trusted={schemaSafe}; runtime roles separated={runtimeSeparated}.");
        if (!roleReview.Safe)
        {
            await output.WriteLineAsync("Readiness: blocked; role architecture or object permissions are unsafe. Separate review required.");
            return 2;
        }
        await output.WriteLineAsync($"Final ledger readiness={roleReview.FinalReady}; missing ledger roles/grants and absent objects do not authorize provisioning or migrations.");
        if (!history)
        {
            await output.WriteLineAsync("Migration history: absent.");
            await output.WriteLineAsync("HistoryQuery skipped: migration history does not exist.");
            var ready = PrerequisitesReady(objects, owner, canSetOwner, schemaSafe, ownerSchemaRights, runtimeSeparated);
            await output.WriteLineAsync(ready ? "Readiness: empty schema; prerequisite stage requires explicit approval." : "Readiness: blocked; empty schema, ownership or permissions require review.");
            return ready ? 0 : 2;
        }
        if (!canReadHistory)
        {
            await output.WriteLineAsync("Migration history: exists but is not readable by the migrator; no role was assumed.");
            await output.WriteLineAsync("HistoryQuery skipped: SELECT permission is absent.");
            await output.WriteLineAsync("Readiness: blocked; review history access and stage permissions.");
            return 2;
        }
        var historyIds = new List<string>();
        stage(PreflightStage.HistoryQuery);
        await using (var cmd = new NpgsqlCommand("SELECT \"MigrationId\" FROM public.\"__EFMigrationsHistory\" ORDER BY \"MigrationId\"", db))
        await using (var reader = await cmd.ExecuteReaderAsync(cancellationToken))
            while (await reader.ReadAsync(cancellationToken))
            {
                stage(PreflightStage.HistoryResult);
                historyIds.Add(reader.GetString(0));
            }
        await output.WriteLineAsync("Migration history: " + (historyIds.Count == 0 ? "empty" : string.Join(", ", historyIds)));
        await output.WriteLineAsync("Verified query: HistoryQuery.");
        string[] installed = [.. Prerequisites, "20261126093721_PaperLedger", "20261126104654_PaperDoubleEntryLedger", "20261126112351_PaperIntegrityConstraints"];
        if (historyIds.SequenceEqual(installed) && roleReview.FinalReady)
        {
            var financial = await G02SchemaReadiness.InspectAsync(db, output, cancellationToken, expectedFinancialMigrations);
            await output.WriteLineAsync(financial ? "Readiness: verified bounded local synthetic schema; no API/runtime execution enabled."
                : "Readiness: legacy scaffold verified; exact financial schema is absent, incomplete or unsafe.");
            return financial ? 0 : 2;
        }
        await output.WriteLineAsync("Readiness: blocked; verify exact prerequisite history and ledger grants with the reviewed SQL preflight.");
        return 2;
    }
}
