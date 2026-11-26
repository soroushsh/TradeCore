using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Design;
namespace TradeCore.Infrastructure.Persistence;
public sealed class TradeCoreDesignTimeFactory : IDesignTimeDbContextFactory<TradeCoreDbContext>
{
    public TradeCoreDbContext CreateDbContext(string[] args) => new(new DbContextOptionsBuilder<TradeCoreDbContext>().UseNpgsql(Environment.GetEnvironmentVariable("TRADECORE_MIGRATION_CONNECTION") ?? "Host=localhost;Port=5432;Database=tradecore").Options);
}
