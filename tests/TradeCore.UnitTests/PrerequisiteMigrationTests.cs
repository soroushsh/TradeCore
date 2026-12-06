using TradeCore.DbMigrator;
using Microsoft.Extensions.Configuration;
using Npgsql;

namespace TradeCore.UnitTests;

public sealed class PrerequisiteMigrationTests
{
    [Fact]
    public void AlteredSqlCannotBecomeAnExecutableMigration() =>
        Assert.Throws<InvalidOperationException>(() => PrerequisiteMigration.ValidateArtifact("SELECT 1;"u8.ToArray()));

    [Fact]
    public void EmptySqlCannotBecomeAnExecutableMigration() =>
        Assert.Throws<InvalidOperationException>(() => PrerequisiteMigration.ValidateArtifact([]));

    [Theory]
    [InlineData("remote", "tradecore", "postgres")]
    [InlineData("localhost", "production", "postgres")]
    [InlineData("localhost", "tradecore", "runtime")]
    public void AdministrativeBootstrapRejectsUnrecognizedSources(string host, string database, string login)
    {
        var config = new ConfigurationBuilder().AddInMemoryCollection(new Dictionary<string, string?>
        {
            ["ConnectionStrings:DefaultConnection"] = $"Host={host};Database={database};Username={login};Password=synthetic-test"
        }).Build();
        Assert.Throws<InvalidOperationException>(() => DevelopmentAdministration.AdministrativeTestConnection(config));
    }

    [Fact]
    public void AdministrativeBootstrapPinsTestTargetAndUnpooledSession()
    {
        var config = new ConfigurationBuilder().AddInMemoryCollection(new Dictionary<string, string?>
        {
            ["ConnectionStrings:DefaultConnection"] = "Host=localhost;Database=tradecore;Username=postgres;Password=synthetic-test"
        }).Build();
        var settings = new NpgsqlConnectionStringBuilder(DevelopmentAdministration.AdministrativeTestConnection(config));
        Assert.Equal(Preflight.Database, settings.Database);
        Assert.False(settings.Pooling);
        Assert.False(settings.Enlist);
        Assert.False(settings.IncludeErrorDetail);
    }
}
