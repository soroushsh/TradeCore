using System.Numerics;
using Microsoft.EntityFrameworkCore;
using TradeCore.Application.FinancialArithmetic;
using TradeCore.Application.FinancialArithmetic.Capacity;
using TradeCore.Infrastructure.Persistence.ExactNumerics;

namespace TradeCore.ProviderTests;

// TEST ONLY. No migration, table creation, runtime DI registration or production limits.
public static class ExactProviderFixture
{
    public static ExactNumericPolicy Policy(int bits = 65536)
    {
        var limits = new CapacityLimits(bits, bits, bits, bits, 10000000, 20000000,
            100000000000000, 10000000, 10000000, long.MaxValue, 1000000,
            BigInteger.One << 240, BigInteger.One << 200, 2000000, 2, 2, 128, 2000000);
        return new(new CapacityProfile("provider-fixture", 2, 256, "stage3a1-test-only",
            "Explicit synthetic profile; no production admission or persistence.", limits));
    }
    public static ExactProviderOperation Operation(ExactNumericPolicy policy)
        => policy.BeginOperation(new CapacityOperationBudget(policy.Profile));
}

public sealed class ExactProbeRow
{
    public int Id { get; set; }
    public PriceUnits Price { get; set; }
    public QuantityUnits Quantity { get; set; }
    public MoneyUnits Money { get; set; }
    public BigInteger Coefficient { get; set; }
    public PriceUnits? OptionalPrice { get; set; }
    public ExactRationalComponents Ratio { get; set; } = null!;
}

public sealed class ExactProbeContext(DbContextOptions options, ExactNumericPolicy policy)
    : ExactFinancialDbContext(options, policy)
{
    protected override void OnModelCreating(ModelBuilder model)
    {
        var row = model.Entity<ExactProbeRow>();
        row.ToTable("stage3a_exact_probe", "public"); // metadata only; this table is never created
        row.HasKey(x => x.Id);
        row.Property(x => x.Price).HasExactPrice(NumericPolicy);
        row.Property(x => x.Quantity).HasExactQuantity(NumericPolicy);
        row.Property(x => x.Money).HasExactMoney(NumericPolicy);
        row.Property(x => x.Coefficient).HasExactCoefficient(NumericPolicy);
        row.Property(x => x.OptionalPrice).HasExactNullablePrice(NumericPolicy);
        row.ComplexProperty(x => x.Ratio, owned => {
            owned.HasExactRational(NumericPolicy);
        });
    }
}
