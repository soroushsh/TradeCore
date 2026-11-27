using System.Numerics;
using Microsoft.EntityFrameworkCore;
using Npgsql;
using NpgsqlTypes;
using TradeCore.Application.FinancialArithmetic;
using TradeCore.Application.FinancialArithmetic.Capacity;
using TradeCore.Infrastructure.Persistence.ExactNumerics;
using TradeCore.ProviderTests;
using Xunit.Abstractions;

namespace TradeCore.IntegrationTests;

/// <summary>Actual PostgreSQL SELECTs only, using the existing verified restricted runner.
/// No physical entities/tables/writes. These tests do not claim durable persistence.</summary>
public sealed class ExactProviderRemediationPostgresTests(ITestOutputHelper output)
{
    private const string RowSql="""
        SELECT 1::integer AS "Id", 1::numeric AS "Price", 1::numeric AS "Quantity",
          1::numeric AS "Money", {0}::numeric AS "Coefficient", NULL::numeric AS "OptionalPrice",
          {1}::numeric AS "Ratio_Numerator", {2}::numeric AS "Ratio_Denominator"
        """;
    private static IQueryable<ExactProbeRow> Rows(ExactProbeContext db, BigInteger coefficient, BigInteger n, BigInteger d)
        => db.Set<ExactProbeRow>().FromSqlRaw(RowSql, Parameter("c",coefficient),Parameter("n",n),Parameter("d",d));
    private static NpgsqlParameter<BigInteger> Parameter(string name,BigInteger value)
        => new(name,value){NpgsqlDbType=NpgsqlDbType.Numeric};
    private static ExactProbeContext Context(NpgsqlConnection connection, ExactNumericPolicy p)
        => new(new DbContextOptionsBuilder().UseNpgsql(connection).Options,p);
    private static string Sql(IQueryable query) => string.Join(Environment.NewLine,
        query.ToQueryString().Split('\n').Where(line=>!line.TrimStart().StartsWith("--",StringComparison.Ordinal)));

    [Theory]
    [MemberData(nameof(ExactProviderRegressionVectors.Divisions),MemberType=typeof(ExactProviderRegressionVectors))]
    public async Task TranslatedIntegerDivisionMatchesClrInProjectionPredicateAndCase(BigInteger numerator,BigInteger divisor)
    {
        var policy=ExactProviderFixture.Policy();
        using var operation=ExactProviderFixture.Operation(policy);
        await using var connection=await PaperTestConnection.OpenVerifiedAsync(PaperTestConnection.CreateConfiguration(),readOnly:true);
        await using var tx=await connection.BeginTransactionAsync(System.Data.IsolationLevel.RepeatableRead);
        await using var db=Context(connection,policy); await db.Database.UseTransactionAsync(tx);
        var expected=numerator/divisor;
        var source=Rows(db,numerator,1,3).AsNoTracking();
        var query=source.Select(x=>x.Coefficient/divisor);
        var sql=Sql(query); output.WriteLine(sql);
        Assert.Contains("div(",sql); Assert.Contains("pg_catalog",sql); Assert.DoesNotContain(" / ",sql);
        Assert.Equal(expected,await query.SingleAsync());
        Assert.Equal(expected>7,await source.Select(x=>x.Coefficient/divisor>7).SingleAsync());
        var conditional=source.Select(x=>x.Coefficient/divisor<0 ? -(x.Coefficient/divisor) : x.Coefficient/divisor);
        Assert.Contains("CASE",Sql(conditional));
        Assert.Equal(BigInteger.Abs(expected),await conditional.SingleAsync());
        Assert.True(operation.Budget.Usage.Operations>1);
        Assert.True(operation.Budget.Usage.EstimatedBytes>0);
    }

    [Theory] [InlineData(0)] [InlineData(1)] [InlineData(-1)]
    public async Task ZeroDivisorFailsExplicitlyLikeClr(int numerator)
    {
        var policy=ExactProviderFixture.Policy(); using var operation=ExactProviderFixture.Operation(policy);
        await using var connection=await PaperTestConnection.OpenVerifiedAsync(PaperTestConnection.CreateConfiguration(),readOnly:true);
        await using var tx=await connection.BeginTransactionAsync();
        await using var db=Context(connection,policy); await db.Database.UseTransactionAsync(tx);
        var zero=BigInteger.Zero; var n=new BigInteger(numerator);
        Assert.Throws<DivideByZeroException>(()=>n/zero);
        var query=Rows(db,n,1,3).Select(x=>x.Coefficient/zero);
        Assert.Contains("div(",Sql(query));
        await Assert.ThrowsAsync<DivideByZeroException>(()=>query.SingleAsync());
    }

    [Theory]
    [MemberData(nameof(ExactProviderRegressionVectors.RationalPairs),MemberType=typeof(ExactProviderRegressionVectors))]
    public async Task EveryWholeRationalResultShapeValidatesThePair(BigInteger n,BigInteger d,bool valid)
    {
        var policy=ExactProviderFixture.Policy(); using var operation=ExactProviderFixture.Operation(policy);
        await using var connection=await PaperTestConnection.OpenVerifiedAsync(PaperTestConnection.CreateConfiguration(),readOnly:true);
        await using var tx=await connection.BeginTransactionAsync();
        await using var db=Context(connection,policy); await db.Database.UseTransactionAsync(tx);
        var rows=Rows(db,1,n,d);
        async Task<ExactRationalComponents> Read(int shape) => shape switch {
            0=>(await rows.AsNoTracking().SingleAsync()).Ratio,
            1=>await rows.AsNoTracking().Select(x=>x.Ratio).SingleAsync(),
            2=>(await rows.AsNoTracking().Select(x=>new { Value=x.Ratio }).SingleAsync()).Value,
            3=>(await rows.AsNoTracking().Select(x=>new RatioResult(x.Ratio)).SingleAsync()).Value,
            4=>await rows.AsTracking().Select(x=>x.Ratio).SingleAsync(),
            _=>(await rows.AsTracking().SingleAsync()).Ratio
        };
        for(var shape=0;shape<6;shape++)
        {
            db.ChangeTracker.Clear();
            if(!valid) { await Assert.ThrowsAsync<ArgumentException>(()=>Read(shape)); continue; }
            var pair=await Read(shape);
            Assert.Equal(n,pair.Numerator); Assert.Equal(d,pair.Denominator);
            Assert.Equal(new Rational(n,d),pair.ToRational(policy));
        }
        output.WriteLine($"All six materialization shapes verified; valid={valid}; magnitudeBits={n.GetBitLength()}.");
    }
    private sealed record RatioResult(ExactRationalComponents Value);

    [Theory] [InlineData(1)] [InlineData(-1)] [InlineData(3)] [InlineData(-3)]
    public async Task StaticDivideAndInlineIntegralLiteralsUseTheSameExactSql(int value)
    {
        var policy=ExactProviderFixture.Policy();using var operation=ExactProviderFixture.Operation(policy);
        await using var connection=await PaperTestConnection.OpenVerifiedAsync(PaperTestConnection.CreateConfiguration(),readOnly:true);
        await using var tx=await connection.BeginTransactionAsync();
        await using var db=Context(connection,policy);await db.Database.UseTransactionAsync(tx);
        var source=Rows(db,value,1,3);var divisor=new BigInteger(2);
        var query=source.Select(x=>BigInteger.Divide(x.Coefficient,divisor));
        Assert.Contains("div(",Sql(query));Assert.Equal(new BigInteger(value)/divisor,await query.SingleAsync());
        Assert.Equal(new BigInteger(value)/2,await source.Select(x=>x.Coefficient/2).SingleAsync());
        Assert.Equal(new BigInteger(value)/-2,await source.Select(x=>x.Coefficient/-2).SingleAsync());
    }

    [Theory] [InlineData("NULL::numeric","1::numeric")]
    [InlineData("1::numeric","NULL::numeric")]
    [InlineData("'1.5'::numeric","3::numeric")]
    [InlineData("1::numeric","'1.5'::numeric")]
    [InlineData("'NaN'::numeric","1::numeric")]
    [InlineData("1::numeric","'Infinity'::numeric")]
    public async Task MalformedDatabaseComponentsRejectInDirectProjection(string numeratorSql,string denominatorSql)
    {
        var policy=ExactProviderFixture.Policy(); using var operation=ExactProviderFixture.Operation(policy);
        await using var connection=await PaperTestConnection.OpenVerifiedAsync(PaperTestConnection.CreateConfiguration(),readOnly:true);
        await using var tx=await connection.BeginTransactionAsync();
        await using var db=Context(connection,policy); await db.Database.UseTransactionAsync(tx);
        // Only static InlineData SQL tokens, never external input.
        var sql=RowSql.Replace("{0}","1").Replace("{1}",numeratorSql).Replace("{2}",denominatorSql);
        await Assert.ThrowsAsync<InvalidCastException>(()=>db.Set<ExactProbeRow>().FromSqlRaw(sql)
            .AsNoTracking().Select(x=>x.Ratio).SingleAsync());
    }

    [Theory] [InlineData(0)] [InlineData(1)]
    public async Task TightArenaRejectsBeforeNativeDecodeOrParameterEncoding(int mode)
    {
        var limits=ExactProviderFixture.Policy().Profile.Limits with { EstimatedBytes=8_000_000 };
        var policy=new ExactNumericPolicy(new CapacityProfile("tight-provider",1,256,"audit-only","No production settings.",limits));
        using var operation=ExactProviderFixture.Operation(policy);
        await using var connection=await PaperTestConnection.OpenVerifiedAsync(PaperTestConnection.CreateConfiguration(),readOnly:true);
        await using var tx=await connection.BeginTransactionAsync();
        await using var db=Context(connection,policy); await db.Database.UseTransactionAsync(tx);
        var value=mode==0 ? BigInteger.One : (BigInteger.One<<65536)-1;
        await Assert.ThrowsAsync<CapacityExceededException>(()=>Rows(db,value,1,3).Select(x=>x.Coefficient).SingleAsync());
        Assert.True(operation.Budget.Usage.EstimatedBytes<=limits.EstimatedBytes);
        output.WriteLine($"Rejected mode={mode}; committed modeled bytes={operation.Budget.Usage.EstimatedBytes}; no numeric result returned.");
    }

    [Fact]
    public async Task OversizedServerValueRejectsOnScalarProjectionAndCannotEscapeConverter()
    {
        var policy=ExactProviderFixture.Policy(16384); using var operation=ExactProviderFixture.Operation(policy);
        await using var connection=await PaperTestConnection.OpenVerifiedAsync(PaperTestConnection.CreateConfiguration(),readOnly:true);
        await using var tx=await connection.BeginTransactionAsync();
        await using var db=Context(connection,policy); await db.Database.UseTransactionAsync(tx);
        var sql=RowSql.Replace("{0}","repeat('9',6000)::numeric").Replace("{1}","1").Replace("{2}","3");
        await Assert.ThrowsAsync<ExactArithmeticLimitException>(()=>db.Set<ExactProbeRow>().FromSqlRaw(sql)
            .Select(x=>x.Coefficient).SingleAsync());
        Assert.True(operation.Budget.Usage.EstimatedBytes>100_000_000_000L); // native maximum was prepaid
    }

    [Fact]
    public async Task ValidTypedReadChargesSharedArenaAndTracksTinyAndWideUnits()
    {
        var policy=ExactProviderFixture.Policy(); var budget=new CapacityOperationBudget(policy.Profile);
        budget.ChargeInfrastructure(12345,54321); using var operation=policy.BeginOperation(budget);
        await using var connection=await PaperTestConnection.OpenVerifiedAsync(PaperTestConnection.CreateConfiguration(),readOnly:true);
        await using var tx=await connection.BeginTransactionAsync();
        await using var db=Context(connection,policy); await db.Database.UseTransactionAsync(tx);
        var first=await Rows(db,BigInteger.One<<512,1,3).SingleAsync();
        Assert.Equal(BigInteger.One,first.Money.Value); Assert.Equal(112,MoneyUnits.Scale);
        Assert.Equal(28,PriceUnits.Scale); Assert.Equal(28,QuantityUnits.Scale); Assert.Null(first.OptionalPrice);
        var before=budget.Usage;
        _=await Rows(db,1,1,3).AsNoTracking().Select(x=>new { x.Money,x.Ratio }).SingleAsync();
        Assert.True(budget.Usage.EstimatedBytes>before.EstimatedBytes); Assert.True(budget.Usage.Operations>before.Operations);
        first.Money=new MoneyUnits((BigInteger.One<<512)+1); db.ChangeTracker.DetectChanges();
        Assert.True(db.Entry(first).Property(x=>x.Money).IsModified);
        output.WriteLine($"Shared model={ExactProviderOperation.ResourceModel}; ops={budget.Usage.Operations}; modeledBytes={budget.Usage.EstimatedBytes}; GCD bound={budget.Usage.GcdSteps}; input={budget.Usage.InputBytes}.");
    }
}
