using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Diagnostics.HealthChecks;
using Npgsql;
using TradeCore.Infrastructure.Persistence;
using TradeCore.Infrastructure.Persistence.G02;

namespace TradeCore.IntegrationTests;

[Collection("TradeCore isolated M06")]
public sealed class IsolatedApiRuntimeGuardPostgresTests
{
    [Theory]
    [InlineData(false)]
    [InlineData(true)]
    public async Task VerifiedNonownerRunnerOpensThroughEfGuard(bool asynchronous)
    {
        const string login = "tradecore_paper_test_runner";
        var target = IsolatedM06Fixture.Target(login);
        await using var verified = await IsolatedPaperTestConnection.OpenAsync(target);
        await using var unopened = target.CreateUnopenedConnectionData();
        var options = new DbContextOptionsBuilder<TradeCoreDbContext>().UseNpgsql(unopened)
            .AddInterceptors(new ApiRuntimeConnectionGuard("tradecore_paper_test", login)).Options;
        await using var context = new TradeCoreDbContext(options);
        if (asynchronous) await context.Database.OpenConnectionAsync(); else context.Database.OpenConnection();
        Assert.Equal(System.Data.ConnectionState.Open, unopened.State);
    }

    [Theory]
    [InlineData(false)]
    [InlineData(true)]
    public async Task ExistingServiceMembershipCannotBecomeApiRuntime(bool asynchronous)
    {
        const string login = "tradecore_financial_test_service";
        var target = IsolatedM06Fixture.Target(login);
        await using var verified = await IsolatedPaperTestConnection.OpenAsync(target);
        await using var unopened = target.CreateUnopenedConnectionData();
        var options = new DbContextOptionsBuilder<TradeCoreDbContext>().UseNpgsql(unopened)
            .AddInterceptors(new ApiRuntimeConnectionGuard("tradecore_paper_test", login)).Options;
        await using var context = new TradeCoreDbContext(options);
        if (asynchronous) await Assert.ThrowsAsync<InvalidOperationException>(() => context.Database.OpenConnectionAsync());
        else Assert.Throws<InvalidOperationException>(() => context.Database.OpenConnection());
        Assert.Equal(System.Data.ConnectionState.Closed, unopened.State);
    }

    [Fact]
    public async Task ActualVerifiedDatabaseOwnerFailsCatalogProbe()
    {
        await using var owner = await IsolatedM06Fixture.BootstrapAsync();
        var guard = new ApiRuntimeConnectionGuard("tradecore_paper_test", "tradecore_m06_bootstrap");
        await Assert.ThrowsAsync<InvalidOperationException>(() => guard.VerifySessionAsync(owner));
        // This is a direct catalog-denial check, not an EF-open or blocked M06 experiment.
    }

    [Theory]
    [InlineData("tradecore_paper_test_runner", HealthStatus.Healthy)]
    [InlineData("tradecore_financial_test_service", HealthStatus.Unhealthy)]
    public async Task ActualReadinessRequiresSafeRoleRatherThanConnectivity(string login, HealthStatus expected)
    {
        var target = IsolatedM06Fixture.Target(login);
        await using var verified = await IsolatedPaperTestConnection.OpenAsync(target);
        await using var unopened = target.CreateUnopenedConnectionData();
        var registrations = new ServiceCollection();
        registrations.AddDbContext<TradeCoreDbContext>(options => options.UseNpgsql(unopened)
            .AddInterceptors(new ApiRuntimeConnectionGuard("tradecore_paper_test", login)));
        await using var services = registrations.BuildServiceProvider();
        var result = await new DatabaseHealthCheck(services).CheckHealthAsync(new HealthCheckContext());
        Assert.Equal(expected, result.Status);
        Assert.Null(result.Exception);
        if (expected == HealthStatus.Unhealthy) Assert.Equal("Database unavailable.", result.Description);
    }
}
