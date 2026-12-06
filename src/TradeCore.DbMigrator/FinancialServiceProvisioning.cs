using System.Diagnostics;
using System.Security.Cryptography;
using System.Text.Json;
using Microsoft.Extensions.Configuration;
using Npgsql;

namespace TradeCore.DbMigrator;

/// <summary>Owner-authorized local synthetic identity provisioning. No finance endpoint
/// or table privilege is granted. Passwords enter User Secrets only through stdin.</summary>
public static class FinancialServiceProvisioning
{
    public const string SecretsId = "tradecore-financial-synthetic-service-v1";
    public const string Key = "ConnectionStrings:FinancialSyntheticService";
    public const string Login = "tradecore_financial_test_service";
    public const string RuntimeRole = "tradecore_financial_test_runtime";

    public static IConfiguration Configuration() => new ConfigurationBuilder().AddUserSecrets(SecretsId).Build();

    public static string Connection(IConfiguration configuration)
    {
        var value = configuration[Key];
        if (string.IsNullOrWhiteSpace(value)) throw new InvalidOperationException("Dedicated financial synthetic configuration is missing.");
        var b = new NpgsqlConnectionStringBuilder(value);
        if (b.Host != "localhost" || b.Port != 5432 || b.Database != "tradecore_paper_test" || b.Username != Login ||
            string.IsNullOrWhiteSpace(b.Password) || !string.IsNullOrEmpty(b.Options)) throw new InvalidOperationException("Unexpected synthetic service target.");
        b.SearchPath = "pg_catalog,pg_temp"; b.Pooling = false; b.Multiplexing = false; b.Enlist = false; b.IncludeErrorDetail = false;
        return b.ConnectionString;
    }

    public static async Task VerifyAsync(CancellationToken cancellationToken = default)
    {
        await using var db = new NpgsqlConnection(Connection(Configuration())); await db.OpenAsync(cancellationToken);
        await using var cmd = new NpgsqlCommand("""
            SELECT current_database()='tradecore_paper_test' AND session_user='tradecore_financial_test_service' AND current_user=session_user
              AND NOT (r.rolsuper OR r.rolcreatedb OR r.rolcreaterole OR r.rolreplication OR r.rolbypassrls)
              AND pg_catalog.pg_has_role(r.oid,'tradecore_financial_test_runtime','MEMBER')
              AND NOT pg_catalog.has_database_privilege(r.oid,current_database(),'CREATE,TEMP')
              AND NOT EXISTS (SELECT 1 FROM pg_catalog.pg_namespace n WHERE n.nspname IN ('public','tc_finance') AND pg_catalog.has_schema_privilege(r.oid,n.oid,'CREATE'))
              AND NOT EXISTS (SELECT 1 FROM pg_catalog.pg_roles p WHERE p.oid<>r.oid AND p.rolname<>'tradecore_financial_test_runtime'
                AND pg_catalog.pg_has_role(r.oid,p.oid,'MEMBER'))
              AND NOT EXISTS (SELECT 1 FROM pg_catalog.pg_class c JOIN pg_catalog.pg_namespace n ON n.oid=c.relnamespace
                WHERE n.nspname IN ('public','tc_finance') AND c.relkind IN ('r','p','v','m','S')
                  AND (c.relowner=r.oid OR (c.relkind<>'S' AND (pg_catalog.has_table_privilege(r.oid,c.oid,'SELECT,INSERT,UPDATE,DELETE,TRUNCATE,TRIGGER,REFERENCES')
                    OR pg_catalog.has_any_column_privilege(r.oid,c.oid,'SELECT,INSERT,UPDATE,REFERENCES')))))
              AND NOT EXISTS (SELECT 1 FROM pg_catalog.pg_proc p JOIN pg_catalog.pg_namespace n ON n.oid=p.pronamespace
                WHERE n.nspname='tc_finance' AND (p.proowner=r.oid OR pg_catalog.has_function_privilege(r.oid,p.oid,'EXECUTE')))
              AND NOT EXISTS (SELECT 1 FROM pg_catalog.pg_database WHERE datdba=r.oid)
              AND current_setting('search_path')='pg_catalog,pg_temp'
              AND current_setting('transaction_isolation')='serializable'
            FROM pg_catalog.pg_roles r WHERE r.rolname=session_user
            """, db);
        if (await cmd.ExecuteScalarAsync(cancellationToken) is not true) throw new InvalidOperationException("Synthetic service effective privilege verification failed.");
    }

    public static async Task<int> RunAsync(string evidenceDirectory, TextWriter output, CancellationToken cancellationToken = default)
    {
        var evidence = Path.GetFullPath(evidenceDirectory);
        if (Directory.Exists(evidence) || File.Exists(evidence)) throw new InvalidOperationException("Evidence directory must be new.");
        Directory.CreateDirectory(evidence);
        using (var preflight = new StringWriter())
        {
            var code = await Preflight.RunAsync(Preflight.CreateConfiguration(), preflight, cancellationToken);
            await File.WriteAllTextAsync(Path.Combine(evidence,"preflight.log"), preflight.ToString(), cancellationToken);
            if (code != 0) throw new InvalidOperationException("Synthetic identity schema preflight failed.");
        }
        await using var db = new NpgsqlConnection(DevelopmentAdministration.AdministrativeTestConnection(DevelopmentAdministration.AdministrativeConfiguration()));
        await db.OpenAsync(cancellationToken);
        await using (var target = new NpgsqlCommand("SELECT current_database()='tradecore_paper_test' AND session_user='postgres' AND current_user=session_user",db))
            if (await target.ExecuteScalarAsync(cancellationToken) is not true) throw new InvalidOperationException("Synthetic identity administrative target rejected.");
        await using (var existing = new NpgsqlCommand("SELECT count(*) FROM pg_catalog.pg_roles WHERE rolname IN ('tradecore_financial_test_service','tradecore_financial_test_runtime')",db))
        {
            var count = (long)(await existing.ExecuteScalarAsync(cancellationToken))!;
            await File.WriteAllTextAsync(Path.Combine(evidence,"before.json"),JsonSerializer.Serialize(new { Database="tradecore_paper_test", ExistingDedicatedRoles=count, FinancialMigrations=4 }),cancellationToken);
            if (count != 0)
            {
                if (count != 2) throw new InvalidOperationException("Partial dedicated identity exists; inspect before repair.");
                await VerifyAsync(cancellationToken);
                await output.WriteLineAsync("Existing dedicated synthetic identity verified; no credential rotated or role changed."); return 0;
            }
        }
        var saved = Configuration();
        var connection = string.IsNullOrWhiteSpace(saved[Key])
            ? new NpgsqlConnectionStringBuilder { Host="localhost",Port=5432,Database="tradecore_paper_test",Username=Login,
                Password=Convert.ToHexString(RandomNumberGenerator.GetBytes(32)),SearchPath="pg_catalog,pg_temp",Pooling=false,Multiplexing=false,Enlist=false }.ConnectionString
            : Connection(saved);
        // Save before committing roles. A failed/interrupted provisioning can reuse the
        // saved credential when no role exists. Existing role passwords are never reset.
        await SaveSecretAsync(connection,cancellationToken);
        var password = new NpgsqlConnectionStringBuilder(connection).Password!;
        const string roleSql = """
            SET LOCAL search_path=pg_catalog,pg_temp;
            SET LOCAL lock_timeout='2s'; SET LOCAL statement_timeout='30s';
            SELECT pg_catalog.pg_advisory_xact_lock(741620241205);
            CREATE ROLE tradecore_financial_test_runtime NOLOGIN NOINHERIT NOSUPERUSER NOCREATEDB NOCREATEROLE NOREPLICATION NOBYPASSRLS;
            CREATE ROLE tradecore_financial_test_service LOGIN INHERIT NOSUPERUSER NOCREATEDB NOCREATEROLE NOREPLICATION NOBYPASSRLS;
            GRANT tradecore_financial_test_runtime TO tradecore_financial_test_service WITH ADMIN FALSE, INHERIT TRUE, SET FALSE;
            GRANT CONNECT ON DATABASE tradecore_paper_test TO tradecore_financial_test_service;
            GRANT USAGE ON SCHEMA tc_finance TO tradecore_financial_test_runtime;
            ALTER ROLE tradecore_financial_test_service SET search_path='pg_catalog,pg_temp';
            ALTER ROLE tradecore_financial_test_service SET default_transaction_isolation='serializable';
            ALTER ROLE tradecore_financial_test_service SET lock_timeout='2s';
            ALTER ROLE tradecore_financial_test_service SET statement_timeout='30s';
            """;
        await File.WriteAllTextAsync(Path.Combine(evidence,"reviewed-role-ddl.sql"),roleSql,cancellationToken);
        // Rehearse all non-secret role DDL in one transaction and prove absence freshly.
        await using (var rehearsal = await db.BeginTransactionAsync(cancellationToken))
        {
            await using var cmd = new NpgsqlCommand(roleSql,db,rehearsal); await cmd.ExecuteNonQueryAsync(cancellationToken);
            await rehearsal.RollbackAsync(cancellationToken);
        }
        await using (var absent = new NpgsqlCommand("SELECT count(*) FROM pg_catalog.pg_roles WHERE rolname IN ('tradecore_financial_test_service','tradecore_financial_test_runtime')",db))
            if ((long)(await absent.ExecuteScalarAsync(cancellationToken))! != 0) throw new InvalidOperationException("Role DDL rollback proof failed.");
        await using (var tx = await db.BeginTransactionAsync(cancellationToken))
        {
            await using (var ddl = new NpgsqlCommand(roleSql,db,tx)) await ddl.ExecuteNonQueryAsync(cancellationToken);
            // Suppress statement/parameter/error SQL logging while the admin-only temporary
            // helper executes parameterized password input. No secret SQL or result is saved.
            await using (var logging = new NpgsqlCommand("""
                SET LOCAL log_statement='none'; SET LOCAL log_min_error_statement='panic';
                SET LOCAL log_min_duration_statement=-1; SET LOCAL log_min_duration_sample=-1;
                SET LOCAL log_transaction_sample_rate=0; SET LOCAL log_parameter_max_length=0;
                SET LOCAL log_parameter_max_length_on_error=0; SET LOCAL log_duration=off;
                CREATE FUNCTION pg_temp.set_synthetic_password(p text) RETURNS void LANGUAGE plpgsql AS $$
                BEGIN EXECUTE format('ALTER ROLE tradecore_financial_test_service PASSWORD %L',p); END $$;
                """,db,tx)) await logging.ExecuteNonQueryAsync(cancellationToken);
            await using (var set = new NpgsqlCommand("SELECT pg_temp.set_synthetic_password(@password)",db,tx))
            { set.Parameters.AddWithValue("password",password); await set.ExecuteNonQueryAsync(cancellationToken); }
            await using (var drop = new NpgsqlCommand("DROP FUNCTION pg_temp.set_synthetic_password(text)",db,tx)) await drop.ExecuteNonQueryAsync(cancellationToken);
            await tx.CommitAsync(cancellationToken);
        }
        await VerifyAsync(cancellationToken);
        await File.WriteAllTextAsync(Path.Combine(evidence,"result.json"),JsonSerializer.Serialize(new { RoleTransaction="committed", RuntimeLogin=Login,
            Group=RuntimeRole, EffectivePrivileges="fresh authenticated verification passed; no financial function or table access", Credential="separate .NET User Secrets; value omitted", FinancialMigrations=4 }),cancellationToken);
        await output.WriteLineAsync("Dedicated local synthetic service identity committed and independently authenticated; no financial endpoint/table authority granted. Credentials omitted."); return 0;
    }

    private static async Task SaveSecretAsync(string connection,CancellationToken cancellationToken)
    {
        var info = new ProcessStartInfo("dotnet") { UseShellExecute=false,CreateNoWindow=true,RedirectStandardInput=true,RedirectStandardOutput=true,RedirectStandardError=true };
        foreach (var arg in new[] {"user-secrets","set","--id",SecretsId}) info.ArgumentList.Add(arg);
        using var process=Process.Start(info) ?? throw new InvalidOperationException("User Secrets process unavailable.");
        var stdout=process.StandardOutput.ReadToEndAsync(cancellationToken); var stderr=process.StandardError.ReadToEndAsync(cancellationToken);
        await process.StandardInput.WriteAsync(JsonSerializer.Serialize(new Dictionary<string,string>{{Key,connection}})); process.StandardInput.Close();
        await process.WaitForExitAsync(cancellationToken); await stdout; await stderr;
        if(process.ExitCode!=0) throw new InvalidOperationException("Dedicated User Secrets save failed; output suppressed.");
    }
}
