using Microsoft.EntityFrameworkCore;
using TradeCore.Application.Paper;
using TradeCore.Application.Precision;
using TradeCore.Domain;
using TradeCore.Infrastructure.Persistence;
using Xunit.Abstractions;

namespace TradeCore.UnitTests;

public sealed class FinancialPrecisionTests(ITestOutputHelper output)
{
    private static decimal D(string text) => decimal.Parse(text, System.Globalization.CultureInfo.InvariantCulture);
    private static TradeCoreDbContext Context() => new(new DbContextOptionsBuilder<TradeCoreDbContext>().UseNpgsql((string?)null).Options);

    [Theory]
    [InlineData("0.00000035", 28, 10, true)]
    [InlineData("0.00000000000035", 28, 10, false)]
    [InlineData("0.00000000000035", 28, 18, true)]
    [InlineData("0.0000000000000000000000000001", 28, 28, true)]
    [InlineData("-0.0000000000000000000000000012", 28, 28, true)]
    [InlineData("1.0000000000000000000000000000", 9, 4, true)]
    [InlineData("100000", 9, 4, false)]
    [InlineData("0.00001", 9, 4, false)]
    [InlineData("1", 28, 28, false)]
    [InlineData("123000", 3, -3, true)]
    [InlineData("123001", 3, -3, false)]
    [InlineData("0.0099", 2, 4, true)]
    [InlineData("0.01", 2, 4, false)]
    public void StoragePolicyTestsExactNumericValueInsteadOfAFixedScale(string text, int precision, int scale, bool exact) =>
        Assert.Equal(exact, new NumericStoragePolicy(precision, scale).CanStoreExactly(D(text)));

    [Theory]
    [InlineData("0.0000000000000000000000000001", true)]
    [InlineData("0.00000000000000000000000000001", false)]
    [InlineData("1.00000000000000000000000000001", false)]
    [InlineData("1.00000000000000000000000000000", true)]
    [InlineData("79228162514264337593543950335", true)]
    [InlineData("79228162514264337593543950336", false)]
    [InlineData("0.99999999999999999999999999999", false)]
    [InlineData("NaN", false)]
    [InlineData("1,000", false)]
    public void ParsingCannotRoundBeforeStorageChecks(string text, bool accepted) =>
        Assert.Equal(accepted, DecimalPrecision.TryParseExact(text, out _));

    [Fact] public void ExponentsAreExplicitAndMustRemainExactlyRepresentable()
    {
        Assert.False(DecimalPrecision.TryParseExact("1e-28", out _));
        Assert.True(DecimalPrecision.TryParseExact("1e-28", out var exact, allowExponent: true));
        Assert.Equal(.0000000000000000000000000001m, exact);
        Assert.False(DecimalPrecision.TryParseExact("1e-29", out _, allowExponent: true));
        Assert.False(DecimalPrecision.TryParseExact("1e2147483647", out _, allowExponent: true));
        Assert.False(DecimalPrecision.TryParseExact(new string('1', 257), out _));
        Assert.True(new NumericStoragePolicy(null, null).CanStoreExactly(decimal.MaxValue));
        Assert.True(new NumericStoragePolicy(null, null).CanStoreExactly(decimal.MinValue));
    }

    [Theory]
    [InlineData(nameof(PaperFill.Price))]
    [InlineData(nameof(PaperFill.Quantity))]
    [InlineData(nameof(PaperFill.Fee))]
    [InlineData(nameof(PaperFill.RealizedPnl))]
    public async Task EfRejectsTinyWritesBeforeOpeningAnyConnection(string property)
    {
        using var db = Context(); // Deliberately no connection string: a provider call cannot succeed.
        var fill = new PaperFill { Id = Guid.NewGuid(), UserId = Guid.NewGuid(), AccountId = Guid.NewGuid(), Quantity = 1m, Price = 1m };
        db.PaperFills.Add(fill);
        db.Entry(fill).Property(property).CurrentValue = property == nameof(PaperFill.RealizedPnl) ? -.00000000000035m : .00000000000035m;
        var synchronous = Assert.Throws<FinancialPrecisionException>(() => db.SaveChanges());
        Assert.Equal("PaperFill." + property, synchronous.Property);
        var asynchronous = await Assert.ThrowsAsync<FinancialPrecisionException>(() => db.SaveChangesAsync());
        Assert.Equal(synchronous.Property, asynchronous.Property);
        Assert.DoesNotContain("00000000000035", synchronous.Message);
        Assert.Equal(System.Data.ConnectionState.Closed, db.Database.GetDbConnection().State);
    }

    [Fact] public void EfChecksNullablePricesAndRiskPercentUsingTheirOwnMappings()
    {
        using var db = Context();
        var order = new Order { Id = Guid.NewGuid(), Price = .00000000000035m, Quantity = 1m };
        db.Orders.Add(order);
        Assert.Equal("Order.Price", Assert.Throws<FinancialPrecisionException>(() => db.SaveChanges()).Property);
        db.ChangeTracker.Clear();
        db.RiskProfiles.Add(new RiskProfile { Id = Guid.NewGuid(), RiskPercent = .00001m });
        Assert.Equal("RiskProfile.RiskPercent", Assert.Throws<FinancialPrecisionException>(() => db.SaveChanges()).Property);
    }

    [Fact] public void ModifiedValuesAreCheckedAndExactTrailingZerosDoNotChangeValue()
    {
        using var db = Context();
        var fill = new PaperFill { Id = Guid.NewGuid(), Quantity = 1m, Price = 1.00000000000m };
        db.PaperFills.Attach(fill);
        fill.Fee = .00000000000035m;
        Assert.Equal("PaperFill.Fee", Assert.Throws<FinancialPrecisionException>(() => db.SaveChanges()).Property);
        fill.Fee = .0000000001m;
        FinancialPrecisionGuard.Validate(db); // No base SaveChanges and no database operation.
        Assert.Equal(1m, fill.Price);
    }

    [Fact] public void ExactFeePnlPlanSupportsAnExplicitWiderPolicyButCannotBypassCurrentStorage()
    {
        var order = Guid.NewGuid(); var position = Guid.NewGuid(); var fill = Guid.NewGuid();
        const decimal fee = .000000000000000000001m;
        const decimal pnl = .000000000000000000002m;
        var plan = new PaperTransactionPlan(new(Guid.NewGuid(), Guid.NewGuid(), "precision", "fixture"), 1,
            new(.00000000001m, 0m), new(.000000000010000000001m, .00000000000035m),
            [new(order, .000001m, 0m, .000001m)], [new(position, 1, 0m, .000001m)],
            [new(fill, order, position, "fill", .000001m, .000001m, .00000035m, fee, pnl)],
            [new(Guid.NewGuid(), "pnl-and-fee", fill, pnl - fee, 0m), new(Guid.NewGuid(), "margin", null, 0m, .00000000000035m)],
            [], [], "{}");
        Assert.Null(PaperTransactionGuard.Validate(plan, new NumericStoragePolicy(38, 28)));
        Assert.NotNull(PaperTransactionGuard.Validate(plan));
        Assert.Equal(pnl - fee, DecimalPrecision.AddExact(pnl, -fee));
        Assert.Throws<OverflowException>(() => DecimalPrecision.AddExact(1000m, .0000000000000000000000000001m));
    }

    [Fact] public void NumericMappingInventoryHasExplicitFacetsForEveryDecimalColumn()
    {
        using var db = Context();
        Assert.False(db.Database.HasPendingModelChanges()); // Offline comparison; no migration or connection.
        var columns = db.Model.GetEntityTypes().SelectMany(e => e.GetProperties()
            .Where(p => (Nullable.GetUnderlyingType(p.ClrType) ?? p.ClrType) == typeof(decimal))
            .Select(p => (Table: e.GetTableName(), Property: p))).OrderBy(x => x.Table).ThenBy(x => x.Property.Name).ToArray();
        Assert.NotEmpty(columns);
        output.WriteLine("NUMERIC INVENTORY: {0} columns", columns.Length);
        foreach (var (table, property) in columns)
        {
            Assert.NotNull(property.GetPrecision()); Assert.NotNull(property.GetScale());
            Assert.Equal($"numeric({property.GetPrecision()},{property.GetScale()})", property.GetColumnType());
            Assert.True(new NumericStoragePolicy(property.GetPrecision(), property.GetScale()).CanStoreExactly(0m));
            output.WriteLine("| {0} | {1} | {2} | {3} |", table, property.Name, property.GetColumnType(), property.IsNullable ? "nullable" : "required");
        }
    }
}
