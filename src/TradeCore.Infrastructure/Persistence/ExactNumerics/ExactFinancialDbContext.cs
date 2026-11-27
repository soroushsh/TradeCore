using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Diagnostics;
using Microsoft.EntityFrameworkCore.Infrastructure;
using Microsoft.EntityFrameworkCore.Query;
using Microsoft.EntityFrameworkCore.Storage;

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
        optionsBuilder.ReplaceService<IRelationalSqlTranslatingExpressionVisitorFactory, ExactSqlVisitorFactory>();
        optionsBuilder.ReplaceService<IQuerySqlGeneratorFactory, ExactQuerySqlGeneratorFactory>();
        optionsBuilder.ReplaceService<IRelationalQueryStringFactory, ExactQueryStringFactory>();
        optionsBuilder.ReplaceService<IRelationalTypeMappingSource, ExactTypeMappingSource>();
        optionsBuilder.AddInterceptors(ExactProviderCommandInterceptor.Instance);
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
        return (context.GetType(), exact.NumericPolicy.Profile.Hash, exact.NumericPolicy.MaximumArrayElements, ExactNumericPolicy.Format, designTime);
    }
}
