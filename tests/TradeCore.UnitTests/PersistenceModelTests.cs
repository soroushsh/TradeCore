using Microsoft.EntityFrameworkCore;
using TradeCore.Domain;
using TradeCore.Infrastructure.Persistence;
namespace TradeCore.UnitTests;
public class PersistenceModelTests
{
    [Fact]
    public void RiskProfileHasExplicitPrecisionAndUserScopedUniqueName()
    {
        var options = new DbContextOptionsBuilder<TradeCoreDbContext>().UseNpgsql("Host=localhost;Database=tradecore;Username=placeholder").Options;
        using var db = new TradeCoreDbContext(options);
        var entity = db.Model.FindEntityType(typeof(RiskProfile))!;
        var risk = entity.FindProperty(nameof(RiskProfile.RiskPercent))!;
        Assert.Equal(9, risk.GetPrecision());
        Assert.Equal(4, risk.GetScale());
        Assert.Contains(entity.GetIndexes(), i => i.IsUnique && i.Properties.Select(p => p.Name).SequenceEqual(new[] { "UserId", "Name" }));
    }

    [Fact]
    public void SignalSubscriptionRequiresSourceOwnedBySameUser()
    {
        var options = new DbContextOptionsBuilder<TradeCoreDbContext>().UseNpgsql("Host=localhost;Database=tradecore;Username=placeholder").Options;
        using var db = new TradeCoreDbContext(options);
        var entity = db.Model.FindEntityType(typeof(SignalSubscription))!;
        Assert.Contains(entity.GetForeignKeys(), fk => fk.PrincipalEntityType.ClrType == typeof(SignalSource)
            && fk.Properties.Select(p => p.Name).SequenceEqual(new[] { "UserId", "SignalSourceId" })
            && fk.PrincipalKey.Properties.Select(p => p.Name).SequenceEqual(new[] { "UserId", "Id" }));
    }
}
