using System.Numerics;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata;
using Microsoft.EntityFrameworkCore.Metadata.Builders;
using Microsoft.EntityFrameworkCore.Storage.ValueConversion;
using TradeCore.Application.FinancialArithmetic;

namespace TradeCore.Infrastructure.Persistence.ExactNumerics;

/// <summary>Opt-in mappings to native Npgsql BigInteger NUMERIC. No string/decimal provider
/// conversion and no nominal-unit rescaling. Existing decimal models are not registered here.</summary>
public static class ExactFinancialMappings
{
    public static PropertyBuilder<PriceUnits> HasExactPrice(this PropertyBuilder<PriceUnits> property, ExactNumericPolicy policy)
        => Mark(property.HasConversion(new ValueConverter<PriceUnits, BigInteger>(
            v => policy.Validate(v.Value), v => new PriceUnits(policy.Validate(v)))), PriceUnits.Scale);

    public static PropertyBuilder<QuantityUnits> HasExactQuantity(this PropertyBuilder<QuantityUnits> property, ExactNumericPolicy policy)
        => Mark(property.HasConversion(new ValueConverter<QuantityUnits, BigInteger>(
            v => policy.Validate(v.Value), v => new QuantityUnits(policy.Validate(v)))), QuantityUnits.Scale);

    public static PropertyBuilder<MoneyUnits> HasExactMoney(this PropertyBuilder<MoneyUnits> property, ExactNumericPolicy policy)
        => Mark(property.HasConversion(new ValueConverter<MoneyUnits, BigInteger>(
            v => policy.Validate(v.Value), v => new MoneyUnits(policy.Validate(v)))), MoneyUnits.Scale);

    public static PropertyBuilder<PriceUnits?> HasExactNullablePrice(this PropertyBuilder<PriceUnits?> property, ExactNumericPolicy policy)
        // EF lifts this non-null converter: database NULL bypasses both conversion expressions.
        => Mark(property.HasConversion(new ValueConverter<PriceUnits, BigInteger>(
            v => policy.Validate(v.Value), v => new PriceUnits(policy.Validate(v)))), PriceUnits.Scale);

    public static PropertyBuilder<BigInteger> HasExactCoefficient(this PropertyBuilder<BigInteger> property, ExactNumericPolicy policy)
        => Mark(property.HasConversion(new ValueConverter<BigInteger, BigInteger>(
            v => policy.Validate(v), v => policy.Validate(v))), 0);

    public static void HasExactRational(this ComplexPropertyBuilder<ExactRationalComponents> owned,
        ExactNumericPolicy policy)
    {
        // Constructor binding validates the whole pair in every result shape. Retain the
        // Stage 3A direct/required CLR mapping scope; nested/shadow shapes are unsupported.
        if (owned.Metadata.DeclaringType is not IMutableEntityType || owned.Metadata.PropertyInfo is null)
            throw new NotSupportedException("Stage 3A supports direct CLR rational complex properties only.");
        owned.IsRequired();
        Mark(owned.Property(v => v.Numerator).HasConversion(new ValueConverter<BigInteger, BigInteger>(
            v => policy.ValidateNumerator(v), v => policy.ValidateNumerator(v))), 0);
        Mark(owned.Property(v => v.Denominator).HasConversion(new ValueConverter<BigInteger, BigInteger>(
            v => policy.ValidateDenominator(v), v => policy.ValidateDenominator(v))), 0);
    }

    private static PropertyBuilder<T> Mark<T>(PropertyBuilder<T> property, int semanticScale)
    {
        property.HasColumnType("numeric");
        property.HasAnnotation("TradeCore:ExactFormat", ExactNumericPolicy.Format);
        property.HasAnnotation("TradeCore:SemanticScale", semanticScale);
        return property;
    }

    private static void Mark(ComplexTypePropertyBuilder<BigInteger> property, int semanticScale)
    {
        property.HasColumnType("numeric");
        property.HasAnnotation("TradeCore:ExactFormat", ExactNumericPolicy.Format);
        property.HasAnnotation("TradeCore:SemanticScale", semanticScale);
    }
}

/// <summary>Immutable complex persistence pair. The sole constructor binds both mapped
/// scalar values and validates their canonical pair, including direct/DTO projections.</summary>
public sealed class ExactRationalComponents
{
    public BigInteger Numerator { get; }
    public BigInteger Denominator { get; }
    private readonly Rational normalized;
    private readonly string profileHash;
    private ExactRationalComponents(BigInteger numerator, BigInteger denominator)
    {
        var operation = ExactProviderOperation.Current;
        normalized = operation.Policy.ReadRational(numerator, denominator);
        profileHash = operation.Policy.Profile.Hash;
        Numerator = numerator; Denominator = denominator;
    }
    public static ExactRationalComponents From(Rational value, ExactNumericPolicy policy)
    {
        _ = ExactProviderOperation.Require(policy);
        return new(value.Numerator, value.Denominator);
    }
    public Rational ToRational(ExactNumericPolicy policy)
    {
        _ = ExactProviderOperation.Require(policy);
        if (policy.Profile.Hash != profileHash) throw new InvalidOperationException("Rational profile mismatch.");
        policy.ValidateNumerator(Numerator); policy.ValidateDenominator(Denominator);
        return normalized;
    }
}
