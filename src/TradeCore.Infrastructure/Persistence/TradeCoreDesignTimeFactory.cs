using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Design;
namespace TradeCore.Infrastructure.Persistence;
public sealed class TradeCoreDesignTimeFactory : IDesignTimeDbContextFactory<TradeCoreDbContext>
{
    public TradeCoreDbContext CreateDbContext(string[] args)
    {
        var connection = Environment.GetEnvironmentVariable("TRADECORE_MIGRATION_CONNECTION");
        if (string.IsNullOrWhiteSpace(connection))
            throw new InvalidOperationException("A design-time migration connection must be explicitly configured.");
        return new(new DbContextOptionsBuilder<TradeCoreDbContext>().UseNpgsql(connection).Options);
    }
}
