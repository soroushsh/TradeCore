using Microsoft.EntityFrameworkCore;
using TradeCore.Domain;
using TradeCore.Infrastructure.Persistence;
namespace TradeCore.UnitTests;
public class PersistenceModelTests
{
    [Fact]
    public void RiskProfileHasExplicitPrecisionAndUserScopedUniqueName()
    {
        var options = new DbContextOptionsBuilder<TradeCoreDbContext>().UseNpgsql((string?)null).Options;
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
        var options = new DbContextOptionsBuilder<TradeCoreDbContext>().UseNpgsql((string?)null).Options;
        using var db = new TradeCoreDbContext(options);
        var entity = db.Model.FindEntityType(typeof(SignalSubscription))!;
        Assert.Contains(entity.GetForeignKeys(), fk => fk.PrincipalEntityType.ClrType == typeof(SignalSource)
            && fk.Properties.Select(p => p.Name).SequenceEqual(new[] { "UserId", "SignalSourceId" })
            && fk.PrincipalKey.Properties.Select(p => p.Name).SequenceEqual(new[] { "UserId", "Id" }));
    }

    [Fact]
    public void PaperLedgerUsesAccountScopedKeysAndConcurrencyTokens()
    {
        var options = new DbContextOptionsBuilder<TradeCoreDbContext>().UseNpgsql((string?)null).Options;
        using var db = new TradeCoreDbContext(options);
        void Unique<T>(params string[] names) where T:class => Assert.Contains(db.Model.FindEntityType(typeof(T))!.GetIndexes(), i=>i.IsUnique && i.Properties.Select(p=>p.Name).SequenceEqual(names));
        Unique<PaperOrder>("UserId","AccountId","ClientOrderId");
        Unique<PaperFill>("UserId","AccountId","OrderId","FillKey");
        Unique<PaperBalanceEntry>("UserId","AccountId","OperationKey");
        Unique<PaperReceipt>("UserId","AccountId","IdempotencyKey");
        Assert.True(db.Model.FindEntityType(typeof(PaperAccount))!.FindProperty(nameof(PaperAccount.Version))!.IsConcurrencyToken);
        Assert.True(db.Model.FindEntityType(typeof(PaperPosition))!.FindProperty(nameof(PaperPosition.Version))!.IsConcurrencyToken);
        Assert.Equal(10,db.Model.FindEntityType(typeof(PaperAccount))!.FindProperty(nameof(PaperAccount.Balance))!.GetScale());
        Assert.Contains(db.Model.FindEntityType(typeof(PaperProtection))!.GetForeignKeys(), fk=>fk.PrincipalEntityType.ClrType==typeof(PaperPosition) && fk.Properties.Select(p=>p.Name).SequenceEqual(new[] { "UserId", "AccountId", "PositionId" }));
    }
}
