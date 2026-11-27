using Microsoft.Extensions.Configuration;

namespace TradeCore.IntegrationTests;

public sealed class PaperTestConfigurationTests
{
    private static IConfiguration Configuration(params KeyValuePair<string,string?>[] values) =>
        new ConfigurationBuilder().AddInMemoryCollection(values).Build();
    private static PaperTestConnection.Identity ValidIdentity() => new(PaperTestConnection.ExpectedDatabase,
        PaperTestConnection.ExpectedRunner, PaperTestConnection.ExpectedRunner, false, false, false, false, false, false, true, false, false);

    [Fact] public void MissingDedicatedKeyNeverFallsBackToOtherConnection()
    {
        var configuration=Configuration(new KeyValuePair<string,string?>("ConnectionStrings:DefaultConnection","ignored"));
        Assert.Equal("Dedicated paper test configuration is missing.", Assert.Throws<InvalidOperationException>(()=>PaperTestConnection.ReadConnection(configuration)).Message);
    }
    [Fact] public void ProductionFixtureDoesNotAddEnvironmentOrApplicationConfigurationProviders()
    {
        var configuration = PaperTestConnection.CreateConfiguration();
        Assert.Single(configuration.Providers);
        Assert.DoesNotContain(configuration.Providers, provider =>
            provider.GetType().FullName?.Contains("EnvironmentVariables", StringComparison.Ordinal) == true);
    }
    [Theory]
    [InlineData("Host=localhost;Database=wrong_database;Username=tradecore_paper_test_runner")]
    [InlineData("Host=localhost;Database=tradecore_paper_test;Username=wrong_role")]
    [InlineData("Host=remote.invalid;Database=tradecore_paper_test;Username=tradecore_paper_test_runner")]
    [InlineData("Host=localhost;Database=tradecore_paper_test;Username=tradecore_paper_test_runner;Options=-c role=other")]
    [InlineData("not a connection string")]
    public void RejectsInvalidTargetsBeforeConnecting(string input)
    {
        var configuration=Configuration(new KeyValuePair<string,string?>(PaperTestConnection.ConfigurationKey,input));
        Assert.Throws<InvalidOperationException>(()=>PaperTestConnection.ReadConnection(configuration));
    }
    [Fact] public void AcceptsDedicatedConfigurationWithoutOpeningConnection()
    {
        var configuration=Configuration(new KeyValuePair<string,string?>(PaperTestConnection.ConfigurationKey,"Host=localhost;Port=5432;Database=tradecore_paper_test;Username=tradecore_paper_test_runner"));
        var settings = new Npgsql.NpgsqlConnectionStringBuilder(PaperTestConnection.ReadConnection(configuration));
        Assert.Equal("public,pg_temp", settings.SearchPath);
        Assert.False(settings.Pooling);
        Assert.False(settings.Enlist);
    }
    [Fact] public void RejectsWrongActualIdentityAndElevatedPrivileges()
    {
        var valid=ValidIdentity(); PaperTestConnection.ValidateIdentity(valid);
        foreach (var identity in new[] {
            valid with { Database="wrong_database" }, valid with { CurrentUser="wrong_role" }, valid with { SessionUser="wrong_role" },
            valid with { ElevatedRole=true }, valid with { DatabaseCreate=true }, valid with { TemporaryTables=true },
            valid with { SchemaCreate=true }, valid with { OwnsObjects=true }, valid with { PrivilegedMembership=true }, valid with { SafeSearchPath=false },
            valid with { EvidenceDeletionPrivilege=true }, valid with { MigrationTablePrivilege=true } })
            Assert.Throws<InvalidOperationException>(()=>PaperTestConnection.ValidateIdentity(identity));
    }
}

public sealed class PaperTestIdentityTests
{
    [Fact] public async Task WritableConnectionModeRejectsBeforeConnecting()
    {
        var configuration = new ConfigurationBuilder().Build();
        var error = await Assert.ThrowsAsync<InvalidOperationException>(()=>PaperTestConnection.OpenVerifiedAsync(configuration,readOnly:false));
        Assert.Equal("Only read-only paper test connections are authorized.",error.Message);
    }

    [Fact] public async Task DedicatedRunnerPassesReadOnlyIdentityVerification()
    {
        var configuration=PaperTestConnection.CreateConfiguration();
        await using var connection=await PaperTestConnection.OpenVerifiedAsync(configuration);
        Assert.Equal(PaperTestConnection.ExpectedDatabase,connection.Database);
        await using var command=new Npgsql.NpgsqlCommand("SELECT current_setting('transaction_read_only')",connection);
        Assert.Equal("on",(string?)await command.ExecuteScalarAsync());
    }
}
