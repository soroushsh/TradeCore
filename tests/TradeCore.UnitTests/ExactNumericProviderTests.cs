using System.Globalization;
using System.Numerics;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata;
using Microsoft.EntityFrameworkCore.Storage;
using Npgsql;
using NpgsqlTypes;
using TradeCore.Application.FinancialArithmetic;
using TradeCore.Infrastructure.Persistence.ExactNumerics;
using TradeCore.ProviderTests;

namespace TradeCore.UnitTests;

public class ExactNumericProviderTests
{
    private static ExactProbeContext Context(ExactNumericPolicy? policy = null)
        => new(new DbContextOptionsBuilder().UseNpgsql((string?)null).Options, policy ?? ExactProviderFixture.Policy());

    [Fact]
    public void ModelUsesNativeIntegralNumericWithNoTypmodsOrDecimalConverters()
    {
        using var db = Context();
        var mapped = db.Model.GetEntityTypes().SelectMany(e => e.GetProperties()
            .Concat(e.GetComplexProperties().SelectMany(c => c.ComplexType.GetProperties())))
            .Where(p => p.FindAnnotation("TradeCore:ExactFormat") is not null).ToArray();
        Assert.Equal(7, mapped.Length);
        foreach (var property in mapped)
        {
            Assert.Equal("numeric", property.GetColumnType());
            Assert.Null(property.GetPrecision()); Assert.Null(property.GetScale());
            var mapping = property.GetRelationalTypeMapping();
            Assert.Equal(typeof(BigInteger), mapping.Converter!.ProviderClrType);
            var method = mapping.GetDataReaderMethod();
            Assert.Equal("GetFieldValue", method.Name);
            Assert.Equal(typeof(BigInteger), Assert.Single(method.GetGenericArguments()));
        }
        Assert.Equal(28, db.Model.FindEntityType(typeof(ExactProbeRow))!.FindProperty("Price")!
            .FindAnnotation("TradeCore:SemanticScale")!.Value);
        Assert.Equal(112, db.Model.FindEntityType(typeof(ExactProbeRow))!.FindProperty("Money")!
            .FindAnnotation("TradeCore:SemanticScale")!.Value);
        Assert.All(db.Model.GetEntityTypes(), e => Assert.Equal("public", e.GetSchema()));
    }

    [Theory]
    [InlineData(0)]
    [InlineData(1)]
    [InlineData(-1)]
    [InlineData(96)]
    [InlineData(4096)]
    [InlineData(65536)]
    public void ConvertersAndEfParametersPreserveEveryComponentExactly(int bits)
    {
        var n = bits > 1 ? (BigInteger.One << bits) - 1 : new BigInteger(bits);
        using var db = Context(); using var command = new NpgsqlCommand();
        using var operation = ExactProviderFixture.Operation(db.NumericPolicy);
        var entity = db.Model.FindEntityType(typeof(ExactProbeRow))!;
        foreach (var sign in new[] { 1, -1 })
        foreach (var field in new[] { "Price", "Quantity", "Money", "Coefficient", "OptionalPrice" })
        {
            var value = sign * n;
            object domain = field switch { "Price" or "OptionalPrice" => new PriceUnits(value),
                "Quantity" => new QuantityUnits(value), "Money" => new MoneyUnits(value), _ => value };
            var mapping = entity.FindProperty(field)!.GetRelationalTypeMapping();
            var parameter = Assert.IsType<NpgsqlParameter>(mapping.CreateParameter(command, "value", domain));
            Assert.Equal(NpgsqlDbType.Numeric, parameter.NpgsqlDbType);
            Assert.Equal(value, Assert.IsType<BigInteger>(parameter.Value));
            Assert.Equal(domain, mapping.Converter!.ConvertFromProvider(value));
            Assert.Equal(0, parameter.Precision); Assert.Equal(0, parameter.Scale);
        }
    }

    [Theory]
    [InlineData("en-US")]
    [InlineData("fa-IR")]
    public void CanonicalTextAndSmallestUnitsNeverRescale(string culture)
    {
        var before = CultureInfo.CurrentCulture;
        try
        {
            CultureInfo.CurrentCulture = CultureInfo.GetCultureInfo(culture);
            var policy = ExactProviderFixture.Policy();
            using var operation = ExactProviderFixture.Operation(policy);
            var huge = -((BigInteger.One << 65536) - 1);
            Assert.Equal(huge, policy.ParseComponent(policy.FormatComponent(huge)));
            Assert.Equal(BigInteger.One, MoneyUnits.ParseNominal("0." + new string('0', 111) + "1", new(113,112)).Value);
            Assert.Equal("1", policy.FormatComponent(new MoneyUnits(1).Value));
            Assert.Equal(BigInteger.One, PriceUnits.ParseNominal("0." + new string('0',27) + "1", new(29,28)).Value);
            Assert.Equal(BigInteger.One, QuantityUnits.ParseNominal("0." + new string('0',27) + "1", new(29,28)).Value);
        }
        finally { CultureInfo.CurrentCulture = before; }
    }

    [Theory]
    [InlineData(0)] [InlineData(1)] [InlineData(-1)]
    public void SignedBitBoundaryRejectsOnlyOutOfRangeValues(int offset)
    {
        var p = ExactProviderFixture.Policy(16384); var value = (BigInteger.One << p.MaximumBits) - 1 + offset;
        using var operation = ExactProviderFixture.Operation(p);
        foreach (var sign in new[] { -1, 1 })
        {
            if (offset > 0) Assert.Throws<ExactArithmeticLimitException>(() => p.Validate(sign * value));
            else Assert.Equal(sign * value, p.Validate(sign * value));
        }
    }

    [Fact]
    public void InvalidPolicyAndOversizedValuesRejectBeforeProviderBinding()
    {
        Assert.Throws<ArgumentNullException>(() => new ExactNumericPolicy(null!));
        Assert.Throws<ExactArithmeticLimitException>(() => ExactProviderFixture.Policy(65537));
        using var db = Context(ExactProviderFixture.Policy(16384)); using var cmd = new NpgsqlCommand();
        using var operation = ExactProviderFixture.Operation(db.NumericPolicy);
        var mapping = db.Model.FindEntityType(typeof(ExactProbeRow))!.FindProperty("Money")!.GetRelationalTypeMapping();
        Assert.Throws<ExactArithmeticLimitException>(() => mapping.CreateParameter(cmd, "v", new MoneyUnits(BigInteger.One<<16384)));
        Assert.Empty(cmd.Parameters);
    }

    [Theory]
    [InlineData("")] [InlineData("01")] [InlineData("-0")] [InlineData("+1")]
    [InlineData("1.1")] [InlineData("1.0")] [InlineData("1e10")] [InlineData(" 1")]
    [InlineData("NaN")] [InlineData("Infinity")] [InlineData("۱")]
    public void NoncanonicalAndNonintegralTextIsRejected(string value)
    {
        var policy = ExactProviderFixture.Policy();
        using var operation = ExactProviderFixture.Operation(policy);
        Assert.Throws<FormatException>(() => policy.ParseComponent(value));
    }

    [Fact]
    public void NullOversizedTextAndInvalidRatiosRejectWithoutRepair()
    {
        var p = ExactProviderFixture.Policy();
        using var operation = ExactProviderFixture.Operation(p);
        Assert.Throws<ArgumentNullException>(() => p.ParseComponent(null!));
        Assert.Throws<ExactArithmeticLimitException>(() => p.ParseComponent(new string('9', p.MaximumDigits+1)));
        foreach (var pair in new[] { (2,4), (0,2), (1,0), (1,-1) })
            Assert.Throws<ArgumentException>(() => p.ReadRational(pair.Item1,pair.Item2));
        Assert.Equal(default, p.ReadRational(0,1));
        var n = (BigInteger.One<<4096)-1; var r = new Rational(-n,n-2);
        Assert.Equal(r, ExactRationalComponents.From(r,p).ToRational(p));
    }

    [Fact]
    public void NullableMappingComparersAndTrackingAreExact()
    {
        using var db = Context(); var p = db.NumericPolicy;
        using var operation = ExactProviderFixture.Operation(p);
        var n = BigInteger.One<<512;
        var row = new ExactProbeRow { Id=1,Price=new(n),Quantity=new(1),Money=new(n),Coefficient=n,
            Ratio=ExactRationalComponents.From(new Rational(1,3),p) };
        db.Attach(row); db.ChangeTracker.DetectChanges(); Assert.Equal(EntityState.Unchanged,db.Entry(row).State);
        row.Price=new(n+1); row.Money=new(n+1); row.Coefficient=n+1;
        db.ChangeTracker.DetectChanges();
        foreach(var name in new[]{"Price","Money","Coefficient"}) Assert.True(db.Entry(row).Property(name).IsModified);
        var property=db.Model.FindEntityType(typeof(ExactProbeRow))!.FindProperty("OptionalPrice")!;
        Assert.True(property.IsNullable); Assert.Null(property.GetValueConverter()!.ConvertToProvider(null));
        var comparer=property.GetValueComparer()!;
        Assert.True(comparer.Equals(new PriceUnits(n),new PriceUnits(n)));
        Assert.False(comparer.Equals(new PriceUnits(n),new PriceUnits(n+1)));
    }

    [Fact]
    public void ModelCacheCannotApplyAnotherProfilesConversionLimits()
    {
        using var large=Context(); using var small=Context(ExactProviderFixture.Policy(16384));
        using var sameProfile=Context(); Assert.Same(large.Model,sameProfile.Model);
        Assert.NotSame(large.Model,small.Model);
        var n=BigInteger.One<<20000;
        var largeConverter=large.Model.FindEntityType(typeof(ExactProbeRow))!.FindProperty("Coefficient")!.GetValueConverter()!;
        var smallConverter=small.Model.FindEntityType(typeof(ExactProbeRow))!.FindProperty("Coefficient")!.GetValueConverter()!;
        using (ExactProviderFixture.Operation(large.NumericPolicy))
            Assert.Equal(n,largeConverter.ConvertToProvider(n));
        using (ExactProviderFixture.Operation(small.NumericPolicy))
            Assert.Throws<ExactArithmeticLimitException>(()=>smallConverter.ConvertToProvider(n));
    }

    [Fact]
    public void MaximumSignedRationalComponentsRetainMagnitudeAndCanonicalPair()
    {
        var p=ExactProviderFixture.Policy(); var n=(BigInteger.One<<p.MaximumBits)-1;
        using var operation = ExactProviderFixture.Operation(p);
        Assert.Equal(new Rational(n,n-2),p.ReadRational(n,n-2));
        Assert.Equal(new Rational(-n,n-2),p.ReadRational(-n,n-2));
        Assert.Throws<ExactArithmeticLimitException>(()=>p.ReadRational(-n-1,n-2));
        Assert.Throws<ExactArithmeticLimitException>(()=>p.ReadRational(n,n+1));
    }

    [Fact]
    public async Task IsolatedContextRefusesAllSaveChangesOverloads()
    {
        using var db=Context();
        Assert.Throws<NotSupportedException>(()=>db.SaveChanges());
        Assert.Throws<NotSupportedException>(()=>db.SaveChanges(false));
        await Assert.ThrowsAsync<NotSupportedException>(()=>db.SaveChangesAsync());
        await Assert.ThrowsAsync<NotSupportedException>(()=>db.SaveChangesAsync(false));
    }

    [Fact]
    public void UnsupportedNestedRatioCannotBypassWholePairReadValidation()
    {
        using var context=new NestedContext(new DbContextOptionsBuilder().UseNpgsql((string?)null).Options,
            ExactProviderFixture.Policy());
        Assert.Throws<NotSupportedException>(()=>context.Model);
    }

    private sealed class NestedRow { public int Id { get; set; } public Container Value { get; set; }=null!; }
    private sealed class Container { public ExactRationalComponents Ratio { get; set; }=null!; }
    private sealed class NestedContext(DbContextOptions options,ExactNumericPolicy policy):ExactFinancialDbContext(options,policy)
    {
        protected override void OnModelCreating(ModelBuilder model)
            => model.Entity<NestedRow>().ComplexProperty(x=>x.Value,
                value=>value.ComplexProperty(x=>x.Ratio,ratio=>ratio.HasExactRational(NumericPolicy)));
    }
}
