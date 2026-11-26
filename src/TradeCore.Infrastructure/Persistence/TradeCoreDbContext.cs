using Microsoft.EntityFrameworkCore;
using TradeCore.Domain;
namespace TradeCore.Infrastructure.Persistence;
public sealed class TradeCoreDbContext(DbContextOptions<TradeCoreDbContext> options) : DbContext(options)
{
    public DbSet<User> Users => Set<User>();
    public DbSet<UserPreference> UserPreferences => Set<UserPreference>();
    public DbSet<RiskProfile> RiskProfiles => Set<RiskProfile>();
    protected override void OnModelCreating(ModelBuilder modelBuilder)
    {
        modelBuilder.Entity<User>().HasKey(x => x.Id);
        modelBuilder.Entity<UserPreference>(e => { e.HasKey(x => x.UserId); e.Property(x => x.Language).HasMaxLength(16).IsRequired(); e.HasOne(x => x.User).WithOne().HasForeignKey<UserPreference>(x => x.UserId).OnDelete(DeleteBehavior.Restrict); });
        modelBuilder.Entity<RiskProfile>(e => { e.HasKey(x => x.Id); e.Property(x => x.Name).HasMaxLength(100).IsRequired(); e.Property(x => x.RiskPercent).HasPrecision(9, 4); e.HasIndex(x => new { x.UserId, x.Name }).IsUnique(); e.HasOne(x => x.User).WithMany().HasForeignKey(x => x.UserId).OnDelete(DeleteBehavior.Restrict); });
    }
}
