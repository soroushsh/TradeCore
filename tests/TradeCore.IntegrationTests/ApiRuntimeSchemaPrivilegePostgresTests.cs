using System.Data;
using System.Text.Json;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Diagnostics.HealthChecks;
using Npgsql;
using TradeCore.Infrastructure.Persistence;

namespace TradeCore.IntegrationTests;

[CollectionDefinition("SEC07 disposable privilege target", DisableParallelization = true)]
public sealed class Sec07DisposablePrivilegeCollection { }

// Separate opt-in fixture: never connects to or mutates the accepted M06 target.
[Collection("SEC07 disposable privilege target")]
public sealed class ApiRuntimeSchemaPrivilegePostgresTests
{
    private const string Runner = "tradecore_paper_test_runner";
    private const string Service = "tradecore_financial_test_service";
    private const string Bootstrap = "tradecore_m06_bootstrap";
    private const string Database = "tc_sec07_r2";

    [Theory]
    [InlineData("information_schema", false)]
    [InlineData("information_schema", true)]
    [InlineData("pg_catalog", false)]
    [InlineData("pg_catalog", true)]
    [InlineData("pg_toast", false)]
    [InlineData("pg_toast", true)]
    public async Task DirectCreateOnSystemNamespaceRejectsRuntimeAndReadiness(string schema, bool asynchronous)
    {
        await using var admin = await VerifiedAdminAsync();
        var quoted = new NpgsqlCommandBuilder().QuoteIdentifier(schema);
        try
        {
            await ExecuteAsync(admin, $"GRANT CREATE ON SCHEMA {quoted} TO {Runner}");
            Assert.True(await BooleanAsync(admin, $"SELECT pg_catalog.has_schema_privilege('{Runner}','{schema}','CREATE')"));
            // No object ownership, membership, database CREATE or TEMP can mask this regression.
            Assert.True(await BooleanAsync(admin, $"""
                SELECT NOT pg_catalog.has_database_privilege('{Runner}',current_database(),'CREATE,TEMP')
                  AND NOT EXISTS (SELECT 1 FROM pg_catalog.pg_auth_members WHERE member=(SELECT oid FROM pg_catalog.pg_roles WHERE rolname='{Runner}'))
                  AND NOT EXISTS (SELECT 1 FROM pg_catalog.pg_namespace WHERE nspowner=(SELECT oid FROM pg_catalog.pg_roles WHERE rolname='{Runner}'))
                """));
            await AssertRuntimeAndReadinessAsync(Runner, asynchronous, false);
        }
        finally { await ExecuteAsync(admin, $"REVOKE CREATE ON SCHEMA {quoted} FROM {Runner}"); }
        await AssertRuntimeAndReadinessAsync(Runner, asynchronous, true);
    }

    [Theory]
    [InlineData(false)]
    [InlineData(true)]
    public async Task OrdinaryApplicationLoginWithoutDdlOpensAndIsReady(bool asynchronous)
    {
        await using var admin = await VerifiedAdminAsync();
        Assert.False(await BooleanAsync(admin, $"SELECT EXISTS (SELECT 1 FROM pg_catalog.pg_namespace WHERE pg_catalog.has_schema_privilege('{Runner}',oid,'CREATE'))"));
        await AssertRuntimeAndReadinessAsync(Runner, asynchronous, true);
    }

    [Theory]
    [InlineData(false)]
    [InlineData(true)]
    public async Task DirectCreateOnOrdinaryNamespaceRejectsRuntimeAndReadiness(bool asynchronous)
    {
        await using var admin = await VerifiedAdminAsync();
        Assert.False(await BooleanAsync(admin, "SELECT EXISTS (SELECT 1 FROM pg_catalog.pg_namespace WHERE nspname='tc_sec07_direct')"));
        try
        {
            await ExecuteAsync(admin, $"CREATE SCHEMA tc_sec07_direct; GRANT CREATE ON SCHEMA tc_sec07_direct TO {Runner}");
            Assert.True(await BooleanAsync(admin, $"SELECT pg_catalog.has_schema_privilege('{Runner}','tc_sec07_direct','CREATE') AND (SELECT nspowner FROM pg_catalog.pg_namespace WHERE nspname='tc_sec07_direct')<>(SELECT oid FROM pg_catalog.pg_roles WHERE rolname='{Runner}')"));
            await AssertRuntimeAndReadinessAsync(Runner, asynchronous, false);
        }
        finally { await ExecuteAsync(admin, "DROP SCHEMA IF EXISTS tc_sec07_direct"); }
        await AssertRuntimeAndReadinessAsync(Runner, asynchronous, true);
    }

    [Theory]
    [InlineData(false)]
    [InlineData(true)]
    public async Task MixedNamespacesRemainDeniedUntilEveryCreateGrantIsRevoked(bool asynchronous)
    {
        await using var admin = await VerifiedAdminAsync();
        Assert.False(await BooleanAsync(admin, "SELECT EXISTS (SELECT 1 FROM pg_catalog.pg_namespace WHERE nspname IN ('tc_sec07_usage','tc_sec07_mixed'))"));
        try
        {
            await ExecuteAsync(admin, $"CREATE SCHEMA tc_sec07_usage; CREATE SCHEMA tc_sec07_mixed; GRANT USAGE ON SCHEMA tc_sec07_usage TO {Runner}");
            Assert.False(await BooleanAsync(admin, $"SELECT pg_catalog.has_schema_privilege('{Runner}','tc_sec07_usage','CREATE')"));
            await AssertRuntimeAndReadinessAsync(Runner, asynchronous, true);
            await ExecuteAsync(admin, $"GRANT CREATE ON SCHEMA tc_sec07_mixed,information_schema TO {Runner}");
            Assert.True(await BooleanAsync(admin, $"SELECT pg_catalog.has_schema_privilege('{Runner}','tc_sec07_mixed','CREATE') AND pg_catalog.has_schema_privilege('{Runner}','information_schema','CREATE')"));
            await AssertRuntimeAndReadinessAsync(Runner, asynchronous, false);
            await ExecuteAsync(admin, $"REVOKE CREATE ON SCHEMA tc_sec07_mixed FROM {Runner}");
            Assert.True(await BooleanAsync(admin, $"SELECT NOT pg_catalog.has_schema_privilege('{Runner}','tc_sec07_mixed','CREATE') AND pg_catalog.has_schema_privilege('{Runner}','information_schema','CREATE')"));
            await AssertRuntimeAndReadinessAsync(Runner, asynchronous, false);
            await ExecuteAsync(admin, $"REVOKE CREATE ON SCHEMA information_schema FROM {Runner}");
            await AssertRuntimeAndReadinessAsync(Runner, asynchronous, true);
        }
        finally
        {
            await ExecuteAsync(admin, $"REVOKE CREATE ON SCHEMA information_schema FROM {Runner}; DROP SCHEMA IF EXISTS tc_sec07_usage; DROP SCHEMA IF EXISTS tc_sec07_mixed");
        }
        await AssertRuntimeAndReadinessAsync(Runner, asynchronous, true);
    }

    [Theory]
    [InlineData(false)]
    [InlineData(true)]
    public async Task NonsuperuserDatabaseOwnerIsRejectedAndConnectionClosed(bool asynchronous)
    {
        await using var admin = await VerifiedAdminAsync();
        try
        {
            await ExecuteAsync(admin, $"ALTER DATABASE {Database} OWNER TO {Runner}");
            Assert.True(await BooleanAsync(admin, $"SELECT NOT (rolsuper OR rolcreatedb OR rolcreaterole OR rolreplication OR rolbypassrls) FROM pg_catalog.pg_roles WHERE rolname='{Runner}'"));
            await AssertRuntimeAndReadinessAsync(Runner, asynchronous, false);
        }
        finally
        {
            // ALTER OWNER transfers the owner's ACL entry. Restore the two
            // dedicated login grants as well as ownership before other cases.
            await ExecuteAsync(admin, $"ALTER DATABASE {Database} OWNER TO {Bootstrap}; REVOKE ALL ON DATABASE {Database} FROM {Runner},{Service}; GRANT CONNECT ON DATABASE {Database} TO {Runner},{Service}");
        }
        await AssertRuntimeAndReadinessAsync(Runner, asynchronous, true);
    }

    [Theory]
    [InlineData(false)]
    [InlineData(true)]
    public async Task ServiceMembershipCannotBeUsedAsApiRuntime(bool asynchronous)
    {
        await using var admin = await VerifiedAdminAsync();
        Assert.True(await BooleanAsync(admin, $"SELECT pg_catalog.pg_has_role('{Service}','tc_sec07_privileges','MEMBER')"));
        await AssertRuntimeAndReadinessAsync(Service, asynchronous, false);
    }

    [Theory]
    [InlineData(false, false)]
    [InlineData(false, true)]
    [InlineData(true, false)]
    [InlineData(true, true)]
    public async Task InheritedAndSetOnlySchemaAuthorityAreRejected(bool inherit, bool asynchronous)
    {
        await using var admin = await VerifiedAdminAsync();
        try
        {
            await ExecuteAsync(admin, $"GRANT CREATE ON SCHEMA information_schema TO tc_sec07_privileges; GRANT tc_sec07_privileges TO {Runner} WITH ADMIN FALSE, INHERIT {(inherit ? "TRUE" : "FALSE")}, SET TRUE");
            Assert.Equal(inherit, await BooleanAsync(admin, $"SELECT pg_catalog.has_schema_privilege('{Runner}','information_schema','CREATE')"));
            Assert.True(await BooleanAsync(admin, $"SELECT pg_catalog.pg_has_role('{Runner}','tc_sec07_privileges','MEMBER')"));
            await AssertRuntimeAndReadinessAsync(Runner, asynchronous, false);
        }
        finally { await ExecuteAsync(admin, $"REVOKE tc_sec07_privileges FROM {Runner}; REVOKE CREATE ON SCHEMA information_schema FROM tc_sec07_privileges"); }
        await AssertRuntimeAndReadinessAsync(Runner, asynchronous, true);
    }

    [Theory]
    [InlineData(false, false)]
    [InlineData(false, true)]
    [InlineData(true, false)]
    [InlineData(true, true)]
    public async Task SchemaOwnershipIsDeniedEvenAfterOwnerRevokesOwnCreate(bool revokeCreate, bool asynchronous)
    {
        await using var admin = await VerifiedAdminAsync();
        try
        {
            await ExecuteAsync(admin, $"CREATE SCHEMA tc_sec07_owned AUTHORIZATION {Runner}");
            if (revokeCreate) await ExecuteAsync(admin, $"REVOKE CREATE ON SCHEMA tc_sec07_owned FROM {Runner}");
            Assert.Equal(!revokeCreate, await BooleanAsync(admin, $"SELECT pg_catalog.has_schema_privilege('{Runner}','tc_sec07_owned','CREATE')"));
            await AssertRuntimeAndReadinessAsync(Runner, asynchronous, false);
        }
        finally { await ExecuteAsync(admin, "DROP SCHEMA tc_sec07_owned"); }
        await AssertRuntimeAndReadinessAsync(Runner, asynchronous, true);
    }

    [Theory]
    [InlineData(false)]
    [InlineData(true)]
    public async Task PublicCreateOnExcludedNamespaceIsEffectiveAuthority(bool asynchronous)
    {
        await using var admin = await VerifiedAdminAsync();
        try
        {
            await ExecuteAsync(admin, "GRANT CREATE ON SCHEMA information_schema TO PUBLIC");
            Assert.True(await BooleanAsync(admin, $"SELECT pg_catalog.has_schema_privilege('{Runner}','information_schema','CREATE')"));
            await AssertRuntimeAndReadinessAsync(Runner, asynchronous, false);
        }
        finally { await ExecuteAsync(admin, "REVOKE CREATE ON SCHEMA information_schema FROM PUBLIC"); }
        await AssertRuntimeAndReadinessAsync(Runner, asynchronous, true);
    }

    private static async Task AssertRuntimeAndReadinessAsync(string login, bool asynchronous, bool allowed)
    {
        await using (var connection = new NpgsqlConnection(Settings(login).ConnectionString))
        {
            var options = new DbContextOptionsBuilder<TradeCoreDbContext>().UseNpgsql(connection)
                .AddInterceptors(new ApiRuntimeConnectionGuard(Database, login)).Options;
            await using var context = new TradeCoreDbContext(options);
            if (allowed)
            {
                if (asynchronous) await context.Database.OpenConnectionAsync(); else context.Database.OpenConnection();
                Assert.Equal(ConnectionState.Open, connection.State);
                await AssertIdentityAsync(connection, login);
            }
            else
            {
                var failure = asynchronous
                    ? await Assert.ThrowsAsync<InvalidOperationException>(() => context.Database.OpenConnectionAsync())
                    : Assert.Throws<InvalidOperationException>(() => context.Database.OpenConnection());
                Assert.Equal("API database runtime identity or privileges are not approved.", failure.Message);
                Assert.Null(failure.InnerException);
                Assert.Equal(ConnectionState.Closed, connection.State);
            }
        }
        var registrations = new ServiceCollection();
        registrations.AddDbContext<TradeCoreDbContext>(options => options.UseNpgsql(Settings(login).ConnectionString)
            .AddInterceptors(new ApiRuntimeConnectionGuard(Database, login)));
        await using var services = registrations.BuildServiceProvider();
        var result = await new DatabaseHealthCheck(services).CheckHealthAsync(new HealthCheckContext());
        Assert.Equal(allowed ? HealthStatus.Healthy : HealthStatus.Unhealthy, result.Status);
        Assert.Null(result.Exception);
        if (!allowed) Assert.Equal("Database unavailable.", result.Description);
    }

    private static JsonDocument Pins()
    {
        var path = Environment.GetEnvironmentVariable("TRADECORE_SEC07_R2_PINS") ?? throw new InvalidOperationException("Explicit SEC07 disposable pins required.");
        var doc = JsonDocument.Parse(File.ReadAllText(path));
        var pins = doc.RootElement;
        var knownTarget = (pins.GetProperty("run").GetString(), pins.GetProperty("dataDirectory").GetString()) switch
        {
            ("SEC07-R2-disposable-01a24d51", "C:/Users/Tarahan/Documents/Codex/private-tc-sec07-r2/data") => true,
            ("SEC07-publish-01a25b6e", "C:/Users/Tarahan/Documents/Codex/private-tc-sec07-publish-01a25b6e/data")
                => pins.GetProperty("systemIdentifier").GetString() != "7717323426228118392",
            _ => false
        };
        if (!knownTarget || pins.GetProperty("database").GetString() != Database ||
            pins.GetProperty("port").GetInt32() != 55436 || pins.GetProperty("systemIdentifier").GetString() == "7716663408440891312" ||
            pins.GetProperty("serverVersion").GetString() != "180007" || pins.GetProperty("userSecretsId").GetString() != "tradecore-m06-isolated-01a24d51")
        { doc.Dispose(); throw new InvalidOperationException("Wrong disposable privilege run."); }
        return doc;
    }

    private static NpgsqlConnectionStringBuilder Settings(string login)
    {
        if (login is not (Runner or Service or Bootstrap)) throw new InvalidOperationException("Unexpected disposable login.");
        using var doc = Pins();
        var certificates = doc.RootElement.GetProperty("certificateDirectory").GetString()!;
        if (certificates != "C:/Users/Tarahan/Documents/Codex/2026-12-07/tradecore-pg-m06-01a24d51/certificates") throw new InvalidOperationException("Wrong run certificates.");
        var config = new ConfigurationBuilder().AddUserSecrets("tradecore-m06-isolated-01a24d51").Build();
        return new NpgsqlConnectionStringBuilder
        {
            Host = "localhost", Port = 55436, Database = Database, Username = login,
            Password = config["TradeCore:Phase5:IsolatedM06:Credentials:" + login] ?? throw new InvalidOperationException("Dedicated credential required."),
            SslMode = SslMode.VerifyFull, GssEncryptionMode = GssEncryptionMode.Disable, RequireAuth = "ScramSHA256",
            RootCertificate = certificates + "/ca.crt", SslCertificate = certificates + "/" + login + ".crt", SslKey = certificates + "/" + login + ".key",
            Pooling = false, Multiplexing = false, PersistSecurityInfo = false, Enlist = false,
            SearchPath = "pg_catalog", Timeout = 5, CommandTimeout = 15
        };
    }

    private static async Task<NpgsqlConnection> VerifiedAdminAsync()
    {
        var db = new NpgsqlConnection(Settings(Bootstrap).ConnectionString);
        try { await db.OpenAsync(); await AssertIdentityAsync(db, Bootstrap); return db; }
        catch { await db.DisposeAsync(); throw; }
    }

    private static async Task AssertIdentityAsync(NpgsqlConnection db, string login)
    {
        using var doc = Pins();
        var pins = doc.RootElement;
        await using var command = new NpgsqlCommand("""
            SELECT (SELECT system_identifier::text FROM pg_catalog.pg_control_system())=@system
              AND current_database()=@database AND session_user=@login AND current_user=session_user
              AND (SELECT oid FROM pg_catalog.pg_database WHERE datname=current_database())=@oid
              AND CASE WHEN session_user='tradecore_m06_bootstrap' THEN current_setting('data_directory')=@directory ELSE true END
              AND pg_catalog.inet_server_port()=55436
              AND current_setting('server_version_num')='180007'
              AND (SELECT ssl FROM pg_catalog.pg_stat_ssl WHERE pid=pg_catalog.pg_backend_pid())
              AND current_setting('fsync')='on' AND current_setting('full_page_writes')='on' AND current_setting('synchronous_commit')='on'
            """, db);
        command.Parameters.AddWithValue("system", pins.GetProperty("systemIdentifier").GetString()!);
        command.Parameters.AddWithValue("database", Database); command.Parameters.AddWithValue("login", login);
        command.Parameters.AddWithValue("oid", NpgsqlTypes.NpgsqlDbType.Oid, pins.GetProperty("databaseOid").GetUInt32());
        command.Parameters.AddWithValue("directory", pins.GetProperty("dataDirectory").GetString()!);
        Assert.True((bool)(await command.ExecuteScalarAsync())!);
    }

    private static async Task ExecuteAsync(NpgsqlConnection db, string sql)
    { await using var command = new NpgsqlCommand(sql, db); await command.ExecuteNonQueryAsync(); }
    private static async Task<bool> BooleanAsync(NpgsqlConnection db, string sql)
    { await using var command = new NpgsqlCommand(sql, db); return (bool)(await command.ExecuteScalarAsync())!; }
}
