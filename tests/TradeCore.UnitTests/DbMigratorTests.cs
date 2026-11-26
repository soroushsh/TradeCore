using Microsoft.Extensions.Configuration;
using Npgsql;
using TradeCore.DbMigrator;

namespace TradeCore.UnitTests;

public sealed class DbMigratorTests
{
    private static IConfiguration Config(params KeyValuePair<string, string?>[] values) =>
        new ConfigurationBuilder().AddInMemoryCollection(values).Build();
    private static IConfiguration Connection(string value) => Config(new KeyValuePair<string, string?>(Preflight.SecretKey, value));
    private static Preflight.Identity Valid() => new(Preflight.Database, Preflight.Login, Preflight.Login,
        false, false, false, false, true, true, true);

    [Fact] public void MissingSecretAndDefaultConnectionNeverFallback()
    {
        var config = Config(new KeyValuePair<string, string?>("ConnectionStrings:DefaultConnection", "Host=localhost;Database=tradecore"));
        Assert.Throws<InvalidOperationException>(() => Preflight.ConnectionFrom(config));
    }

    [Fact] public void ProductionConfigurationContainsOnlyDedicatedUserSecretsProvider()
    {
        var configuration = Preflight.CreateConfiguration();
        Assert.Single(configuration.Providers);
        Assert.DoesNotContain(configuration.Providers, p =>
            p.GetType().FullName?.Contains("EnvironmentVariables", StringComparison.Ordinal) == true);
        var attr = typeof(Preflight).Assembly.GetCustomAttributes(typeof(Microsoft.Extensions.Configuration.UserSecrets.UserSecretsIdAttribute), false)
            .Cast<Microsoft.Extensions.Configuration.UserSecrets.UserSecretsIdAttribute>().Single();
        Assert.Equal("tradecore-db-migrator-08e98d12-86f8-402a-bfed-1f48295193fc", attr.UserSecretsId);
    }

    [Theory]
    [InlineData("Host=localhost;Database=tradecore;Username=tradecore_paper_test_migrator;Password=test")]
    [InlineData("Host=localhost;Database=tradecore_paper_test;Username=wrong;Password=test")]
    [InlineData("Host=remote.invalid;Database=tradecore_paper_test;Username=tradecore_paper_test_migrator;Password=test")]
    [InlineData("Host=localhost;Database=tradecore_paper_test;Username=tradecore_paper_test_migrator")]
    [InlineData("Host=localhost;Database=tradecore_paper_test;Username=tradecore_paper_test_migrator;Password=test;Options=-c role=other")]
    public void RejectsWrongTargetsAndUnsafeOptions(string value) =>
        Assert.Throws<InvalidOperationException>(() => Preflight.ConnectionFrom(Connection(value)));

    [Fact] public void SafeConnectionIsReadOnlyAndNeverPooled()
    {
        var value = Preflight.ConnectionFrom(Connection("Host=localhost;Database=tradecore_paper_test;Username=tradecore_paper_test_migrator;Password=test"));
        var b = new NpgsqlConnectionStringBuilder(value);
        Assert.Equal("public,pg_temp", b.SearchPath);
        Assert.Equal("-c default_transaction_read_only=on", b.Options);
        Assert.False(b.Pooling);
        Assert.False(b.Enlist);
    }

    [Fact] public void RejectsUnsafeActualIdentityAndSchema()
    {
        var valid = Valid(); Preflight.VerifyIdentity(valid);
        foreach (var identity in new[] { valid with { Database="tradecore" }, valid with { Login="wrong" },
            valid with { EffectiveRole="wrong" }, valid with { Elevated=true }, valid with { UnsafeMembership=true },
            valid with { DirectOwnership=true }, valid with { DestructiveRights=true }, valid with { SafeSchema=false },
            valid with { ReadOnly=false }, valid with { TrustedDatabaseOwner=false } })
            Assert.Throws<InvalidOperationException>(() => Preflight.VerifyIdentity(identity));
    }

    [Fact] public void MissingPermissionsOrUnexpectedObjectsBlockReadiness()
    {
        Assert.True(Preflight.PrerequisitesReady(0, true, true, true, true, true));
        Assert.False(Preflight.PrerequisitesReady(1, true, true, true, true, true));
        Assert.False(Preflight.PrerequisitesReady(0, true, false, true, true, true));
        Assert.False(Preflight.PrerequisitesReady(0, true, true, true, false, true));
        Assert.False(Preflight.PrerequisitesReady(0, true, true, true, true, false));
    }

    [Fact] public async Task ConnectionFailureIsSanitized()
    {
        var output = new StringWriter();
        var config = Connection("Host=localhost;Database=tradecore_paper_test;Username=tradecore_paper_test_migrator;Password=test");
        var status = await Preflight.RunAsync(config, output, open: (_, _) => throw new InvalidOperationException("sensitive diagnostic"));
        Assert.Equal(1, status);
        Assert.DoesNotContain("sensitive diagnostic", output.ToString());
        Assert.Contains("Preflight failed", output.ToString());
        Assert.Contains("stage=ConnectionOpen", output.ToString());
        Assert.Contains("exception=InvalidOperationException", output.ToString());
        Assert.Contains("SQLSTATE=unavailable", output.ToString());
    }

    [Fact] public async Task DedicatedSecretIsResolvedAndReportedWithoutLeakingEitherConnection()
    {
        const string dedicated = "Host=localhost;Database=tradecore_paper_test;Username=tradecore_paper_test_migrator;Password=dedicated-private-value";
        var config = Config(new(Preflight.SecretKey, dedicated),
            new("ConnectionStrings:DefaultConnection", "Host=localhost;Database=tradecore;Password=runtime-private-value"));
        var output = new StringWriter();
        var opened = false;
        var status = await Preflight.RunAsync(config, output, open: (connection, _) =>
        {
            opened = true;
            var settings = new NpgsqlConnectionStringBuilder(connection.ConnectionString);
            Assert.Equal(Preflight.Database, settings.Database);
            Assert.Equal(Preflight.Login, settings.Username);
            Assert.Equal("dedicated-private-value", settings.Password);
            throw new NpgsqlException("Host=private;Password=exception-private-value");
        });
        Assert.True(opened);
        Assert.Equal(1, status);
        Assert.Contains($"Configuration: {Preflight.SecretKey} loaded and validated", output.ToString());
        Assert.Contains("stage=ConnectionOpen", output.ToString());
        Assert.DoesNotContain(dedicated, output.ToString());
        foreach (var secret in new[] { "dedicated-private-value", "runtime-private-value", "exception-private-value" })
            Assert.DoesNotContain(secret, output.ToString());
    }

    [Fact] public async Task MissingDedicatedSecretReportsResolutionStageWithoutOpeningAConnection()
    {
        var attempted = false;
        var output = new StringWriter();
        var status = await Preflight.RunAsync(Config(new KeyValuePair<string, string?>("ConnectionStrings:DefaultConnection", "sensitive")),
            output, open: (_, _) => { attempted = true; return Task.CompletedTask; });
        Assert.False(attempted);
        Assert.Equal(1, status);
        Assert.Contains("stage=ConnectionResolution", output.ToString());
        Assert.DoesNotContain("sensitive", output.ToString());
    }

    [Theory]
    [InlineData("42501", "lacks permission")]
    [InlineData("42601", "SQL syntax")]
    [InlineData("42883", "function or argument signature")]
    [InlineData("28P01", "authentication failed")]
    public void PostgreSqlDiagnosticsIncludeStageTypeAndSqlStateWithoutRawMessages(string state, string safeMessage)
    {
        var exception = new PostgresException("Password=server-private;Host=private", "ERROR", "ERROR", state);
        exception.Data["connection"] = "Password=data-private";
        var diagnostic = PreflightDiagnostics.Format(PreflightStage.RolePermissionsQuery, exception);
        Assert.Contains("stage=RolePermissionsQuery", diagnostic);
        Assert.Contains("exception=PostgresException", diagnostic);
        Assert.Contains($"SQLSTATE={state}", diagnostic);
        Assert.Contains(safeMessage, diagnostic);
        Assert.DoesNotContain("server-private", diagnostic);
        Assert.DoesNotContain("data-private", diagnostic);
        Assert.DoesNotContain("Password=", diagnostic);
    }

    [Fact] public void NestedPostgresFailurePreservesSqlStateAndRedactsEveryRawMessage()
    {
        var postgres = new PostgresException("inner-private", "ERROR", "ERROR", "42703");
        var exception = new NpgsqlException("outer-private", postgres);
        var diagnostic = PreflightDiagnostics.Format(PreflightStage.SchemaInventoryQuery, exception);
        Assert.Contains("SQLSTATE=42703", diagnostic);
        Assert.Contains("exception=NpgsqlException", diagnostic);
        Assert.DoesNotContain("inner-private", diagnostic);
        Assert.DoesNotContain("outer-private", diagnostic);
    }

    [Fact] public void UntrustedOwnerAndUnsafeMembershipStillFailClosed()
    {
        Preflight.VerifyIdentity(Valid());
        Assert.Throws<InvalidOperationException>(() => Preflight.VerifyIdentity(Valid() with { TrustedDatabaseOwner=false }));
        Assert.Throws<InvalidOperationException>(() => Preflight.VerifyIdentity(Valid() with { UnsafeMembership=true }));
        Assert.Throws<InvalidOperationException>(() => Preflight.VerifyIdentity(Valid() with { Elevated=true }));
        Assert.Throws<InvalidOperationException>(() => Preflight.VerifyIdentity(Valid() with { DestructiveRights=true }));
    }

    [Fact] public void LedgerOwnerMustBeNonLoginNonInheritingAndNonElevated()
    {
        var role = new LedgerRoleReview.Role(LedgerRoleReview.Owner, false, false, false);
        Assert.True(LedgerRoleReview.SafeRole(role));
        Assert.False(LedgerRoleReview.SafeRole(role with { Login=true }));
        Assert.False(LedgerRoleReview.SafeRole(role with { Inherit=true }));
        Assert.False(LedgerRoleReview.SafeRole(role with { Elevated=true }));
        Assert.False(LedgerRoleReview.SafeRole(role with { Name="unknown_owner" }));
    }

    [Theory]
    [InlineData("tradecore_paper_test_owner")]
    [InlineData("tradecore_paper_ledger_owner")]
    public void MigratorOwnerMembershipAllowsOnlyExplicitSet(string parent)
    {
        var membership = new LedgerRoleReview.Membership(parent, Preflight.Login, false, false, true);
        Assert.True(LedgerRoleReview.SafeMigrationMembership(membership));
        Assert.False(LedgerRoleReview.SafeMigrationMembership(membership with { Admin=true }));
        Assert.False(LedgerRoleReview.SafeMigrationMembership(membership with { Inherit=true }));
        Assert.False(LedgerRoleReview.SafeMigrationMembership(membership with { Set=false }));
        Assert.False(LedgerRoleReview.SafeMigrationMembership(membership with { Parent="unrelated_owner" }));
        Assert.False(LedgerRoleReview.SafeMigrationMembership(membership with { Member="tradecore_paper_test_runner" }));
    }

    [Fact] public void RunnerOnlyInheritsRuntimeAndCannotAdministerOrAssumeIt()
    {
        var membership = new LedgerRoleReview.Membership("tradecore_paper_test_app", "tradecore_paper_test_runner", false, true, false);
        Assert.True(LedgerRoleReview.SafeRunnerMembership(membership));
        Assert.False(LedgerRoleReview.SafeRunnerMembership(membership with { Parent=LedgerRoleReview.Owner }));
        Assert.False(LedgerRoleReview.SafeRunnerMembership(membership with { Member=Preflight.Login }));
        Assert.False(LedgerRoleReview.SafeRunnerMembership(membership with { Admin=true }));
        Assert.False(LedgerRoleReview.SafeRunnerMembership(membership with { Inherit=false }));
        Assert.False(LedgerRoleReview.SafeRunnerMembership(membership with { Set=true }));
    }
}
