using System.Linq.Expressions;
using System.Numerics;
using Microsoft.EntityFrameworkCore.Query;
using Microsoft.EntityFrameworkCore.Query.SqlExpressions;
using Npgsql.EntityFrameworkCore.PostgreSQL.Query.Internal;

namespace TradeCore.Infrastructure.Persistence.ExactNumerics;

// This deliberate provider extension is version-specific; real SQL regression tests pin it
// to Npgsql 10.0.4 / EF 10.0.15. No change to the production application's query provider.
#pragma warning disable EF1001
public sealed class ExactSqlVisitorFactory(RelationalSqlTranslatingExpressionVisitorDependencies dependencies)
    : IRelationalSqlTranslatingExpressionVisitorFactory
{
    public RelationalSqlTranslatingExpressionVisitor Create(QueryCompilationContext context,
        QueryableMethodTranslatingExpressionVisitor methods) => new ExactSqlVisitor(dependencies, context, methods);
}

internal sealed class ExactSqlVisitor(RelationalSqlTranslatingExpressionVisitorDependencies dependencies,
    QueryCompilationContext context, QueryableMethodTranslatingExpressionVisitor methods)
    : NpgsqlSqlTranslatingExpressionVisitor(dependencies, context, methods)
{
    protected override Expression VisitBinary(BinaryExpression expression)
    {
        var translated = base.VisitBinary(expression);
        if (translated is SqlBinaryExpression binary)
            translated = binary.Update(IntegralConstant(binary.Left), IntegralConstant(binary.Right));
        if (expression.NodeType == ExpressionType.Divide &&
            (Nullable.GetUnderlyingType(expression.Type) ?? expression.Type) == typeof(BigInteger) &&
            translated is SqlBinaryExpression { OperatorType: ExpressionType.Divide } division)
            return Dependencies.SqlExpressionFactory.Function("pg_catalog", "div", [division.Left, division.Right],
                nullable: true, argumentsPropagateNullability: [true, true], expression.Type, division.TypeMapping);
        return translated;
    }

    protected override Expression VisitMethodCall(MethodCallExpression expression)
    {
        if (expression.Method.DeclaringType == typeof(BigInteger) && expression.Method.Name == nameof(BigInteger.Divide))
        {
            if (Visit(expression.Arguments[0]) is not SqlExpression left || Visit(expression.Arguments[1]) is not SqlExpression right)
                throw new NotSupportedException("Exact division requires server-translatable integral operands.");
            var mapping = left.TypeMapping ?? right.TypeMapping ?? Dependencies.TypeMappingSource.FindMapping(typeof(BigInteger));
            left = IntegralConstant(Dependencies.SqlExpressionFactory.ApplyTypeMapping(left, mapping));
            right = IntegralConstant(Dependencies.SqlExpressionFactory.ApplyTypeMapping(right, mapping));
            return Dependencies.SqlExpressionFactory.Function("pg_catalog", "div", [left, right], true,
                [true, true], expression.Type, mapping);
        }
        return base.VisitMethodCall(expression);
    }

    // EF's implicit integral-to-BigInteger conversion may leave a boxed Int64 literal with
    // a BigInteger converter. Make the constant's value/type agree before SQL generation.
    private static SqlExpression IntegralConstant(SqlExpression expression)
    {
        if (expression is not SqlConstantExpression constant ||
            constant.Value is null ||
            (constant.TypeMapping?.Converter?.ModelClrType ?? constant.TypeMapping?.ClrType) != typeof(BigInteger))
            return expression;
        var integer = constant.Value switch {
            BigInteger value => value,
            byte value => new BigInteger(value), sbyte value => new BigInteger(value),
            short value => new BigInteger(value), ushort value => new BigInteger(value),
            int value => new BigInteger(value), uint value => new BigInteger(value),
            long value => new BigInteger(value), ulong value => new BigInteger(value),
            _ => throw new NotSupportedException("Exact integer constants require an integral CLR value.")
        };
        return new SqlConstantExpression(integer, typeof(BigInteger), constant.TypeMapping);
    }
}
#pragma warning restore EF1001
