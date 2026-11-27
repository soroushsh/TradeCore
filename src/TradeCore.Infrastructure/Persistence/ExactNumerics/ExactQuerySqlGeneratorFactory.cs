using System.Data.Common;
using System.Linq.Expressions;
using System.Numerics;
using Microsoft.EntityFrameworkCore.Query;
using Microsoft.EntityFrameworkCore.Query.SqlExpressions;
using Microsoft.EntityFrameworkCore.Storage;
using Npgsql.EntityFrameworkCore.PostgreSQL.Infrastructure.Internal;
using Npgsql.EntityFrameworkCore.PostgreSQL.Query.Internal;
using TradeCore.Application.FinancialArithmetic;

namespace TradeCore.Infrastructure.Persistence.ExactNumerics;

#pragma warning disable EF1001 // Pinned provider extension, tested against the installed versions.
public sealed class ExactQuerySqlGeneratorFactory(QuerySqlGeneratorDependencies dependencies,
    IRelationalTypeMappingSource mappings, INpgsqlSingletonOptions options) : IQuerySqlGeneratorFactory
{
    public QuerySqlGenerator Create() => new ExactQuerySqlGenerator(dependencies,mappings,
        options.ReverseNullOrderingEnabled,options.PostgresVersion);
}

internal sealed class ExactQuerySqlGenerator(QuerySqlGeneratorDependencies dependencies,
    IRelationalTypeMappingSource mappings,bool reverseNulls,Version version)
    : NpgsqlQuerySqlGenerator(dependencies,mappings,reverseNulls,version)
{
    protected override Expression VisitSqlConstant(SqlConstantExpression constant)
    {
        BigInteger? component=constant.Value switch {
            BigInteger value=>value, PriceUnits value=>value.Value,
            QuantityUnits value=>value.Value, MoneyUnits value=>value.Value, _=>null
        };
        if(component is not { } integer)return base.VisitSqlConstant(constant);
        Sql.Append(ExactProviderOperation.Current.Policy.FormatComponent(integer));
        // Even SELECT of a small BigInteger literal must return NUMERIC, not int4/int8.
        Sql.Append("::numeric");
        return constant;
    }
}
#pragma warning restore EF1001

/// <summary>Debug SQL contains parameter names only. Do not introduce an unmetered or
/// sensitive parameter-value formatting path through EF's default ToQueryString factory.</summary>
public sealed class ExactQueryStringFactory : IRelationalQueryStringFactory
{
    public string Create(DbCommand command)
    {
        var operation=ExactProviderOperation.Current;
        _ = ExactProviderEncoding.Measure(command.CommandText,operation.Policy,true);
        return command.CommandText;
    }
}
