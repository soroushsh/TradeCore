using Microsoft.Extensions.Configuration;
using Npgsql;

namespace TradeCore.DbMigrator;

/// <summary>Explicit administrative command for the owner-authorized, valueless local test
/// database. The legacy administrative credential is used only here, never by runtime or
/// ordinary migrations, and never copied into another configuration or output.</summary>
public static class DevelopmentAdministration
{
    public static async Task<int> EnableBundledCitextAsync(TextWriter output, CancellationToken cancellationToken = default)
    {
        // Activate only server-provided database objects. No package/module/software installation.
        var settings = new NpgsqlConnectionStringBuilder(Preflight.ConnectionFrom(Preflight.CreateConfiguration()));
        await using var db = new NpgsqlConnection(settings.ConnectionString);
        await db.OpenAsync(cancellationToken);
        await using (var verify = new NpgsqlCommand("SELECT current_database()='tradecore_paper_test' AND session_user='tradecore_paper_test_migrator' AND current_user=session_user AND NOT rolsuper FROM pg_catalog.pg_roles WHERE rolname=current_user", db))
            if (await verify.ExecuteScalarAsync(cancellationToken) is not true) throw new InvalidOperationException("Unsafe optional provider target.");
        await using (var writable = new NpgsqlCommand("SET default_transaction_read_only=off", db)) await writable.ExecuteNonQueryAsync(cancellationToken);
        await using var tx = await db.BeginTransactionAsync(cancellationToken);
        await using var cmd = new NpgsqlCommand("""
            SET LOCAL ROLE tradecore_paper_test_owner;
            SET LOCAL search_path=pg_catalog,pg_temp;
            SET LOCAL lock_timeout='2s';
            SET LOCAL statement_timeout='30s';
            DO $$ BEGIN
              IF current_database()<>'tradecore_paper_test' OR session_user<>'tradecore_paper_test_migrator'
                OR current_user<>'tradecore_paper_test_owner'
                OR NOT EXISTS (SELECT 1 FROM pg_catalog.pg_available_extensions WHERE name='citext' AND default_version IS NOT NULL)
                OR EXISTS (SELECT 1 FROM pg_catalog.pg_extension WHERE extname='citext')
                OR pg_catalog.to_regtype('public.citext') IS NOT NULL THEN
                RAISE EXCEPTION 'optional bundled provider target or availability rejected';
              END IF;
            END $$;
            CREATE EXTENSION citext WITH SCHEMA public;
            """, db, tx);
        await cmd.ExecuteNonQueryAsync(cancellationToken);
        await tx.CommitAsync(cancellationToken);
        await output.WriteLineAsync("Activated already available server-provided citext database objects on tradecore_paper_test; no software installed or financial rows changed.");
        return 0;
    }
    public static IConfiguration AdministrativeConfiguration() => new ConfigurationBuilder()
        .AddUserSecrets("9c139a9b-0cb8-46ca-b609-41695d503153").Build();

    public static async Task<int> PrepareFinancialSchemaAsync(TextWriter output, CancellationToken cancellationToken = default)
    {
        await using var db = new NpgsqlConnection(AdministrativeTestConnection(AdministrativeConfiguration()));
        await db.OpenAsync(cancellationToken);
        await using var tx = await db.BeginTransactionAsync(cancellationToken);
        await using var cmd = new NpgsqlCommand("""
            SET LOCAL search_path=pg_catalog,pg_temp;
            DO $$ BEGIN
              IF current_database()<>'tradecore_paper_test' OR session_user<>'postgres' OR current_user<>session_user
                OR (SELECT count(*) FROM public."__EFMigrationsHistory")<>11
                OR EXISTS (SELECT 1 FROM pg_catalog.pg_namespace WHERE nspname='tc_finance') THEN
                RAISE EXCEPTION 'financial schema preparation target or state rejected';
              END IF;
            END $$;
            CREATE SCHEMA tc_finance AUTHORIZATION tradecore_paper_test_owner;
            REVOKE ALL ON SCHEMA tc_finance FROM PUBLIC;
            GRANT USAGE,CREATE ON SCHEMA tc_finance TO tradecore_paper_ledger_owner;
            GRANT USAGE ON SCHEMA tc_finance TO tradecore_paper_test_migrator,tradecore_paper_test_app,tradecore_financial_admin,tradecore_financial_recovery;
            GRANT REFERENCES ("UserId","Id") ON public."ExchangeAccounts" TO tradecore_paper_ledger_owner;
            """, db, tx);
        await cmd.ExecuteNonQueryAsync(cancellationToken);
        await tx.CommitAsync(cancellationToken);
        await output.WriteLineAsync("Prepared empty tc_finance schema with separate ownership and no runtime CREATE or DML.");
        return 0;
    }
    public static string AdministrativeTestConnection(IConfiguration configuration)
    {
        var value = configuration["ConnectionStrings:DefaultConnection"];
        if (string.IsNullOrWhiteSpace(value)) throw new InvalidOperationException("Administrative configuration is unavailable.");
        var b = new NpgsqlConnectionStringBuilder(value);
        if (!string.Equals(b.Host, "localhost", StringComparison.OrdinalIgnoreCase) || b.Port != 5432 ||
            b.Database != "tradecore" || b.Username != "postgres" || string.IsNullOrWhiteSpace(b.Password) ||
            !string.IsNullOrEmpty(b.Options)) throw new InvalidOperationException("Unexpected administrative configuration.");
        b.Database = Preflight.Database;
        b.SearchPath = "pg_catalog,pg_temp";
        b.Pooling = false; b.Enlist = false; b.Multiplexing = false; b.IncludeErrorDetail = false;
        return b.ConnectionString;
    }

    public static async Task<int> BootstrapLedgerAsync(string evidenceDirectory, TextWriter output,
        CancellationToken cancellationToken = default)
    {
        var evidence = Path.GetFullPath(evidenceDirectory);
        if (Directory.Exists(evidence) || File.Exists(evidence)) throw new InvalidOperationException("Evidence directory must be new.");
        Directory.CreateDirectory(evidence);
        var config = AdministrativeConfiguration();
        await using var db = new NpgsqlConnection(AdministrativeTestConnection(config));
        await db.OpenAsync(cancellationToken);
        await using var tx = await db.BeginTransactionAsync(cancellationToken);
        await using var command = new NpgsqlCommand("""
            SET LOCAL search_path = pg_catalog,pg_temp;
            SET LOCAL lock_timeout = '2s';
            SET LOCAL statement_timeout = '30s';
            SELECT pg_catalog.pg_advisory_xact_lock(741620241204);
            DO $guard$
            DECLARE role_name text;
            BEGIN
              IF current_database()<>'tradecore_paper_test' OR session_user<>'postgres' OR current_user<>session_user
                OR NOT EXISTS (SELECT 1 FROM pg_catalog.pg_roles WHERE rolname=session_user AND rolsuper)
                OR (SELECT pg_catalog.pg_get_userbyid(datdba) FROM pg_catalog.pg_database WHERE datname=current_database())<>'tradecore_paper_test_owner'
                OR (SELECT count(*) FROM public."__EFMigrationsHistory")<>8
                OR EXISTS (SELECT 1 FROM public."__EFMigrationsHistory" WHERE "MigrationId" NOT IN
                  ('20261126002458_InitialFoundation','20261126003804_IdentityAndPreferences','20261126010906_RiskProfilesAndPolicies',
                   '20261126011030_RiskDecisions','20261126011711_RiskProfileConcurrency','20261126012057_SignalPolicyConcurrency',
                   '20261126012548_RiskProfileAccountScope','20261126013707_MessagingOutbox'))
                OR EXISTS (SELECT 1 FROM pg_catalog.pg_class c JOIN pg_catalog.pg_namespace n ON n.oid=c.relnamespace
                  WHERE n.nspname='public' AND c.relname LIKE 'Paper%') THEN
                RAISE EXCEPTION 'development bootstrap target or prerequisite state rejected';
              END IF;
              IF EXISTS (SELECT 1 FROM public."Users") OR EXISTS (SELECT 1 FROM public."AspNetUsers")
                OR EXISTS (SELECT 1 FROM public."TradeExecutions") OR EXISTS (SELECT 1 FROM public."Orders")
                OR EXISTS (SELECT 1 FROM public."Fills") OR EXISTS (SELECT 1 FROM public."Positions") THEN
                RAISE EXCEPTION 'bootstrap requires empty synthetic user and financial state';
              END IF;
              FOREACH role_name IN ARRAY ARRAY['tradecore_paper_ledger_owner','tradecore_financial_admin','tradecore_financial_recovery'] LOOP
                IF EXISTS (SELECT 1 FROM pg_catalog.pg_roles WHERE rolname=role_name) THEN
                  RAISE EXCEPTION 'bootstrap roles already exist; inspect rather than repair or overwrite';
                END IF;
              END LOOP;
              IF pg_catalog.pg_has_role('tradecore_paper_test_runner','tradecore_paper_test_migrator','MEMBER')
                 OR pg_catalog.pg_has_role('tradecore_paper_test_app','tradecore_paper_test_owner','MEMBER') THEN
                RAISE EXCEPTION 'unsafe runtime membership';
              END IF;
            END $guard$;
            CREATE ROLE tradecore_paper_ledger_owner NOLOGIN NOINHERIT NOSUPERUSER NOCREATEDB NOCREATEROLE NOREPLICATION NOBYPASSRLS;
            CREATE ROLE tradecore_financial_admin NOLOGIN NOINHERIT NOSUPERUSER NOCREATEDB NOCREATEROLE NOREPLICATION NOBYPASSRLS;
            CREATE ROLE tradecore_financial_recovery NOLOGIN NOINHERIT NOSUPERUSER NOCREATEDB NOCREATEROLE NOREPLICATION NOBYPASSRLS;
            GRANT tradecore_paper_ledger_owner TO tradecore_paper_test_migrator WITH ADMIN FALSE, INHERIT FALSE, SET TRUE;
            GRANT USAGE,CREATE ON SCHEMA public TO tradecore_paper_ledger_owner;
            GRANT REFERENCES ("Id") ON public."Users" TO tradecore_paper_ledger_owner;
            GRANT REFERENCES ("Id") ON public."AspNetUsers" TO tradecore_paper_ledger_owner;
            GRANT REFERENCES ("UserId","Id") ON public."RiskDecisionRecords" TO tradecore_paper_ledger_owner;
            GRANT SELECT,INSERT ON public."__EFMigrationsHistory" TO tradecore_paper_ledger_owner;
            GRANT SELECT ON public."__EFMigrationsHistory" TO tradecore_paper_test_migrator;
            ALTER DEFAULT PRIVILEGES FOR ROLE tradecore_paper_ledger_owner REVOKE EXECUTE ON FUNCTIONS FROM PUBLIC;
            DO $post$
            BEGIN
              IF pg_catalog.pg_has_role('tradecore_paper_test_runner','tradecore_paper_ledger_owner','MEMBER')
                OR pg_catalog.pg_has_role('tradecore_paper_test_app','tradecore_financial_admin','MEMBER')
                OR pg_catalog.pg_has_role('tradecore_paper_test_app','tradecore_financial_recovery','MEMBER') THEN
                RAISE EXCEPTION 'runtime separation postcondition failed';
              END IF;
            END $post$;
            """, db, tx);
        await command.ExecuteNonQueryAsync(cancellationToken);
        await tx.CommitAsync(cancellationToken);
        await File.WriteAllTextAsync(Path.Combine(evidence, "result.txt"),
            "Verified empty local tradecore_paper_test; bootstrap committed. NOLOGIN ledger owner/admin/recovery; runtime inherits none. No credentials changed.\n", cancellationToken);
        await output.WriteLineAsync("Development test ledger roles committed; no financial operation or runtime credential change.");
        return 0;
    }
}
