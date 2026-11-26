using Microsoft.EntityFrameworkCore;
using TradeCore.Application.Precision;

namespace TradeCore.Infrastructure.Persistence;

public sealed class FinancialPrecisionException(string property) : InvalidOperationException(
    "Financial value is not exactly representable in its mapped numeric column.")
{
    public string Property { get; } = property;
}

/// <summary>Checks tracked EF writes before SaveChanges reaches the provider. Never rounds values.</summary>
public static class FinancialPrecisionGuard
{
    public static void Validate(DbContext context)
    {
        foreach (var entry in context.ChangeTracker.Entries().Where(e => e.State is EntityState.Added or EntityState.Modified))
        foreach (var property in entry.Properties)
        {
            if (entry.State != EntityState.Added && !property.IsModified) continue;
            if (property.CurrentValue is not decimal value) continue;
            var metadata = property.Metadata;
            // Mapping precision is the current schema contract, not a universal financial limit.
            var policy = new NumericStoragePolicy(metadata.GetPrecision(), metadata.GetScale());
            var expectedType = policy.Precision is null ? "numeric" : $"numeric({policy.Precision},{policy.Scale})";
            if (context.Database.IsNpgsql() && metadata.GetColumnType() != expectedType)
                throw new FinancialPrecisionException(entry.Metadata.ClrType.Name + "." + metadata.Name);
            if (!policy.CanStoreExactly(value))
                throw new FinancialPrecisionException(entry.Metadata.ClrType.Name + "." + metadata.Name);
        }
    }
}
