using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Diagnostics;
using Microsoft.EntityFrameworkCore.Infrastructure;

namespace TradeCore.Infrastructure.Persistence.ExactNumerics;

/// <summary>Isolated opt-in provider foundation. No production entity, DI registration,
/// migration or writer. Stage 3A validates mappings and read-only SELECT materialization only.</summary>
public abstract class ExactFinancialDbContext(DbContextOptions options, ExactNumericPolicy policy) : DbContext(options)
{
    public ExactNumericPolicy NumericPolicy { get; } = policy ?? throw new ArgumentNullException(nameof(policy));

    protected sealed override void OnConfiguring(DbContextOptionsBuilder optionsBuilder)
    {
        // Model converter closures capture the policy; the ordinary type-only cache key
        // would incorrectly reuse a different profile's limits in the same process.
        optionsBuilder.ReplaceService<IModelCacheKeyFactory, ExactFinancialModelCacheKeyFactory>();
        optionsBuilder.AddInterceptors(ExactRationalMaterializer.Instance);
    }

    public sealed override int SaveChanges(bool acceptAllChangesOnSuccess)
        => throw new NotSupportedException("Exact provider writes are not authorized in Stage 3A.");
    public sealed override Task<int> SaveChangesAsync(bool acceptAllChangesOnSuccess, CancellationToken cancellationToken = default)
        => throw new NotSupportedException("Exact provider writes are not authorized in Stage 3A.");
}

/// <summary>Keep model conversion bounds pinned to the complete immutable profile identity.</summary>
public sealed class ExactFinancialModelCacheKeyFactory : IModelCacheKeyFactory
{
    public object Create(DbContext context, bool designTime)
    {
        if (context is not ExactFinancialDbContext exact)
            throw new InvalidOperationException("Exact model caching requires an exact provider context.");
        return (context.GetType(), exact.NumericPolicy.Profile.Hash, ExactNumericPolicy.Format, designTime);
    }
}

internal sealed class ExactRationalMaterializer : IMaterializationInterceptor
{
    internal static readonly ExactRationalMaterializer Instance = new();
    private ExactRationalMaterializer() { }
    public object InitializedInstance(MaterializationInterceptionData materializationData, object entity)
    {
        var context = materializationData.Context as ExactFinancialDbContext
            ?? throw new InvalidOperationException("Exact rational materialization requires its pinned context.");
        // Complex values are not entities, so EF invokes this interceptor for their owner.
        // EF's owner initialization includes its complex values before this callback.
        foreach (var complex in materializationData.EntityType.GetComplexProperties())
        {
            if (complex.ClrType != typeof(ExactRationalComponents)) continue;
            var value = complex.PropertyInfo?.GetValue(entity) as ExactRationalComponents
                ?? throw new InvalidOperationException("A required exact rational value was not materialized.");
            _ = value.ToRational(context.NumericPolicy);
        }
        return entity;
    }
}
