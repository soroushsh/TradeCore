using System.Data;
using System.Data.Common;
using System.Numerics;
using Microsoft.EntityFrameworkCore.Storage;
using Microsoft.EntityFrameworkCore.Storage.ValueConversion;
using Microsoft.EntityFrameworkCore.ChangeTracking;
using System.Collections;
using Microsoft.EntityFrameworkCore.Storage.Json;
using Npgsql.EntityFrameworkCore.PostgreSQL.Infrastructure.Internal;
using Npgsql.EntityFrameworkCore.PostgreSQL.Storage.Internal;
using Npgsql.EntityFrameworkCore.PostgreSQL.Storage.Internal.Mapping;

namespace TradeCore.Infrastructure.Persistence.ExactNumerics;

#pragma warning disable EF1001 // Deliberately pinned to the tested EF/Npgsql versions.
/// <summary>Installs guarded native mappings in the isolated context, including inherited
/// public literal APIs. EF's nonvirtual JSON string helpers cannot preflight input encoding;
/// JSON metadata is deliberately absent. Use ExactProviderJson's bounded Stage 1 codec.</summary>
public sealed class ExactTypeMappingSource : NpgsqlTypeMappingSource
{
    public ExactTypeMappingSource(TypeMappingSourceDependencies dependencies,
        RelationalTypeMappingSourceDependencies relationalDependencies, ISqlGenerationHelper sql,
        INpgsqlSingletonOptions options) : base(dependencies, relationalDependencies, sql, options)
    {
        var integer = new ExactIntegerTypeMapping();
        ClrTypeMappings[typeof(BigInteger)] = integer;
        foreach (var name in new[] { "numeric", "decimal" })
            StoreTypeMappings[name] = StoreTypeMappings[name].Select(x => x.ClrType == typeof(BigInteger) ? integer : x).ToArray();
    }

    public override RelationalTypeMapping? FindCollectionMapping(string? storeType, Type? modelClrType,
        Type? providerClrType, CoreTypeMapping? elementMapping)
    {
        var element = elementMapping?.Converter?.ProviderClrType ?? elementMapping?.ClrType
            ?? modelClrType?.GetElementType()
            ?? (modelClrType?.IsGenericType == true ? modelClrType.GetGenericArguments().FirstOrDefault() : null);
        if ((Nullable.GetUnderlyingType(element ?? typeof(void)) ?? element) != typeof(BigInteger))
            return base.FindCollectionMapping(storeType, modelClrType, providerClrType, elementMapping);
        if (storeType is not (null or "numeric[]" or "decimal[]"))
            throw new NotSupportedException("Exact collections require unconstrained NUMERIC arrays.");
        if (modelClrType != typeof(BigInteger[]) && modelClrType != typeof(BigInteger?[]) &&
            modelClrType != typeof(List<BigInteger>) && modelClrType != typeof(List<BigInteger?>))
            throw new NotSupportedException("Only bounded one-dimensional integer arrays and Lists are supported.");
        var mapping = (RelationalTypeMapping?)elementMapping ?? FindMapping(typeof(BigInteger))!;
        var scalar = modelClrType.IsArray ? modelClrType.GetElementType()! : modelClrType.GetGenericArguments()[0];
        return (RelationalTypeMapping)Activator.CreateInstance(typeof(ExactArrayTypeMapping<,>).MakeGenericType(modelClrType, scalar), mapping)!;
    }
}

internal sealed class ExactIntegerTypeMapping : NpgsqlBigIntegerTypeMapping
{
    public override JsonValueReaderWriter? JsonValueReaderWriter => null;
    public ExactIntegerTypeMapping() : base(new RelationalTypeMappingParameters(
        new CoreTypeMappingParameters(typeof(BigInteger)), "numeric")) { }
    private ExactIntegerTypeMapping(RelationalTypeMappingParameters parameters) : base(parameters) { }
    protected override RelationalTypeMapping Clone(RelationalTypeMappingParameters parameters) => new ExactIntegerTypeMapping(parameters);
    protected override string GenerateNonNullSqlLiteral(object value)
        => ExactProviderOperation.Current.Policy.FormatComponent((BigInteger)value);
    public override string GenerateProviderValueSqlLiteral(object? value)
    {
        if (value is not null) return base.GenerateProviderValueSqlLiteral(value);
        return ExactProviderLiterals.Null();
    }
    // Npgsql's embedded overloads have their own NULL branch and do not dispatch to
    // GenerateProviderValueSqlLiteral. Route both through the same guarded boundary.
    public override string GenerateEmbeddedSqlLiteral(object? value) => GenerateSqlLiteral(value);
    public override string GenerateEmbeddedProviderValueSqlLiteral(object? value) => GenerateProviderValueSqlLiteral(value);
}

internal sealed class ExactArrayTypeMapping<TCollection, TElement> : NpgsqlArrayTypeMapping<TCollection, TCollection, TElement>
{
    public override JsonValueReaderWriter? JsonValueReaderWriter => null;
    private readonly ValueConverter? guarded;
    private readonly ValueComparer? guardedComparer,guardedProviderComparer;
    public override ValueConverter? Converter => guarded ?? base.Converter;
    public override ValueComparer Comparer => guardedComparer ?? base.Comparer;
    public override ValueComparer KeyComparer => guardedComparer ?? base.KeyComparer;
    public override ValueComparer ProviderValueComparer => guardedProviderComparer ?? base.ProviderValueComparer;
    public ExactArrayTypeMapping(RelationalTypeMapping element) : base(element)
    { guarded = Guard();guardedComparer=Comparison<TCollection>();guardedProviderComparer=Comparison<TElement[]>(); }
    private ExactArrayTypeMapping(RelationalTypeMappingParameters parameters) : base(parameters)
    { guarded = Guard();guardedComparer=Comparison<TCollection>();guardedProviderComparer=Comparison<TElement[]>(); }
    private static ValueComparer<T> Comparison<T>() => new(
        (a,b)=>ExactArrayComparison.Equivalent(a,b),v=>ExactArrayComparison.Hash(v),
        v=>(T)ExactArrayComparison.Copy(v)!);
    private ValueConverter Guard()
    {
        return new ValueConverter<TCollection,TElement[]>(v => ToProvider(v), v => FromProvider(v));
    }
    private TElement[] ToProvider(TCollection value)
    {
        var copy=ExactNumericArrays.Snapshot(value!,ExactProviderOperation.Current.Policy);
        var array=copy is TElement[] a ? a : ((List<TElement>)copy).ToArray();
        if(ElementTypeMapping.Converter is { } element)
            for(var i=0;i<array.Length;i++) if(array[i] is not null) array[i]=(TElement)element.ConvertToProvider(array[i])!;
        return array;
    }
    private TCollection FromProvider(TElement[] value)
    {
        var array=(TElement[])ExactNumericArrays.Snapshot(value,ExactProviderOperation.Current.Policy);
        if(ElementTypeMapping.Converter is { } element)
            for(var i=0;i<array.Length;i++) if(array[i] is not null) array[i]=(TElement)element.ConvertFromProvider(array[i])!;
        return (TCollection)(object)(typeof(TCollection).IsArray ? (object)array : new List<TElement>(array));
    }
    protected override RelationalTypeMapping Clone(RelationalTypeMappingParameters parameters)
        => new ExactArrayTypeMapping<TCollection, TElement>(parameters);
    public override DbParameter CreateParameter(DbCommand command, string name, object? value, bool? nullable = null,
        ParameterDirection direction = ParameterDirection.Input)
    {
        // Bound/charge/snapshot BEFORE Npgsql's converter allocates another collection.
        if (value is not null) value = ExactNumericArrays.Snapshot(value, ExactProviderOperation.Current.Policy);
        else _ = ExactProviderOperation.Current;
        return base.CreateParameter(command, name, value, nullable, direction);
    }
    protected override string GenerateNonNullSqlLiteral(object value)
        => throw new NotSupportedException("Use bounded NUMERIC array parameters, not collection SQL literals.");
    public override string GenerateSqlLiteral(object? value) => GenerateProviderValueSqlLiteral(value);
    public override string GenerateProviderValueSqlLiteral(object? value)
    {
        _ = ExactProviderOperation.Current;
        if (value is not null) throw new NotSupportedException("Use bounded NUMERIC array parameters.");
        return ExactProviderLiterals.Null();
    }
}

internal static class ExactArrayComparison
{
    internal static object? Copy(object? value)
    {
        _=ExactProviderOperation.Current;
        return value is null?null:ExactNumericArrays.Snapshot(value,ExactProviderOperation.Current.Policy);
    }
    internal static bool Equivalent(object? a,object? b)
    {
        var left=Copy(a);var right=Copy(b);
        if(left is null || right is null)return left is null && right is null;
        return ((IEnumerable)left).Cast<object?>().SequenceEqual(((IEnumerable)right).Cast<object?>());
    }
    internal static int Hash(object? value)
    {
        var copy=Copy(value);if(copy is null)return 0;
        // Only EF's in-process collection hash, never an idempotency/certificate digest.
        var hash=17;foreach(var item in (IEnumerable)copy)hash=unchecked(hash*31+(item?.GetHashCode()??0));return hash;
    }
}

internal static class ExactProviderLiterals
{
    internal static string Null()
    {
        var operation=ExactProviderOperation.Current;
        // Canonical ASCII NULL is exactly four UTF-8 bytes. Atomic charge failure
        // publishes no partial counters, and no result is returned before payment.
        operation.Reserve(ExactProviderCosts.Codec(0,0,4,operation.Policy.Profile.Limits));
        return "NULL";
    }
}
#pragma warning restore EF1001
