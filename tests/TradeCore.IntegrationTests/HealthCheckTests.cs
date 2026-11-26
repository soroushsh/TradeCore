using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Diagnostics.HealthChecks;
namespace TradeCore.IntegrationTests;
public class HealthCheckTests
{
    [Fact]
    public async Task MissingDatabaseConfigurationIsUnhealthy()
    {
        await using var services = new ServiceCollection().BuildServiceProvider();
        var result = await new DatabaseHealthCheck(services).CheckHealthAsync(new HealthCheckContext());
        Assert.Equal(HealthStatus.Unhealthy, result.Status);
    }
}
