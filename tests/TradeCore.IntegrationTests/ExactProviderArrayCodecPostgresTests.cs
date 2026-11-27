using System.Globalization;
using System.Numerics;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Infrastructure;
using Microsoft.EntityFrameworkCore.Storage;
using Npgsql;
using NpgsqlTypes;
using TradeCore.Application.FinancialArithmetic;
using TradeCore.Application.FinancialArithmetic.Capacity;
using TradeCore.Infrastructure.Persistence.ExactNumerics;
using TradeCore.ProviderTests;
using Xunit.Abstractions;

namespace TradeCore.IntegrationTests;

#pragma warning disable EF1003 // Only fixed test SQL tokens and metered canonical BigInteger literals; never external input.

/// <summary>Dedicated restricted-runner SELECTs, no installed entities or writes.</summary>
public sealed class ExactProviderArrayCodecPostgresTests(ITestOutputHelper output)
{
    private static ExactNumericPolicy Policy(int bits=16384,int count=4,bool tight=false)
    {
        var limits=ExactProviderFixture.Policy().Profile.Limits with {IntegerBits=bits,NumeratorBits=bits,DenominatorBits=bits,ProductBits=bits,
            EstimatedBytes=tight?8000000:100000000000000};
        return new(new CapacityProfile("stage3a2-pg",3,256,"test-only","Restricted SELECT fixtures, no production defaults.",limits),count);
    }
    private static ExactProbeContext Context(NpgsqlConnection c,ExactNumericPolicy p)=>new(new DbContextOptionsBuilder().UseNpgsql(c).Options,p);
    private static NpgsqlParameter<BigInteger[]> Parameter(BigInteger[] values)=>new("v",values){NpgsqlDbType=NpgsqlDbType.Array|NpgsqlDbType.Numeric};

    [Theory] [InlineData(0)] [InlineData(1)] [InlineData(4)]
    public async Task NativeArrayParameterAndMaterializationPreserveExactValues(int count)
    {
        var p=Policy();using var op=ExactProviderFixture.Operation(p);
        await using var c=await PaperTestConnection.OpenVerifiedAsync(PaperTestConnection.CreateConfiguration());
        await using var tx=await c.BeginTransactionAsync();await using var db=Context(c,p);await db.Database.UseTransactionAsync(tx);
        var expected=new[]{BigInteger.Zero,-BigInteger.One,(BigInteger.One<<4000)-1,-((BigInteger.One<<4096)-1)}.Take(count).ToArray();
        var query=db.Database.SqlQueryRaw<BigInteger[]>("SELECT {0}::numeric[] AS \"Value\"",Parameter(expected));
        output.WriteLine(query.ToQueryString());
        Assert.Equal(expected,await query.SingleAsync());Assert.True(op.Budget.Usage.InputBytes>0);
    }
    [Theory] [InlineData(false)] [InlineData(true)]
    public async Task LinqContainsUsesGuardedArrayAndListParameters(bool list)
    {
        var p=Policy();using var op=ExactProviderFixture.Operation(p);
        await using var c=await PaperTestConnection.OpenVerifiedAsync(PaperTestConnection.CreateConfiguration());
        await using var tx=await c.BeginTransactionAsync();await using var db=Context(c,p);await db.Database.UseTransactionAsync(tx);
        var rows=db.Set<ExactProbeRow>().FromSqlRaw("""
            SELECT 1::integer AS "Id", 1::numeric AS "Price", 1::numeric AS "Quantity", 1::numeric AS "Money",
            7::numeric AS "Coefficient", NULL::numeric AS "OptionalPrice", 1::numeric AS "Ratio_Numerator",3::numeric AS "Ratio_Denominator"
            """);
        var a=new BigInteger[]{7,-3};var l=a.ToList();
        var query=list?rows.Select(x=>l.Contains(x.Coefficient)):rows.Select(x=>a.Contains(x.Coefficient));
        output.WriteLine(query.ToQueryString());Assert.True(await query.SingleAsync());
        Assert.True(op.Budget.Usage.InputBytes>0);
    }
    [Theory] [InlineData(1)] [InlineData(-1)]
    public async Task MaximumVerifiedDenseArrayCoefficientRoundTrips(int sign)
    {
        var p=Policy(65536);using var op=ExactProviderFixture.Operation(p);
        await using var c=await PaperTestConnection.OpenVerifiedAsync(PaperTestConnection.CreateConfiguration());
        await using var tx=await c.BeginTransactionAsync();await using var db=Context(c,p);await db.Database.UseTransactionAsync(tx);
        var value=sign*((BigInteger.One<<65536)-1);
        Assert.Equal(new[]{value},await db.Database.SqlQueryRaw<BigInteger[]>("SELECT {0}::numeric[] AS \"Value\"",Parameter(new[]{value})).SingleAsync());
    }
    [Theory] [InlineData("null")] [InlineData("empty")] [InlineData("nullable")]
    public async Task NullEmptyAndNullableElementSemanticsArePreserved(string kind)
    {
        var p=Policy();using var op=ExactProviderFixture.Operation(p);
        await using var c=await PaperTestConnection.OpenVerifiedAsync(PaperTestConnection.CreateConfiguration());
        await using var tx=await c.BeginTransactionAsync();await using var db=Context(c,p);await db.Database.UseTransactionAsync(tx);
        var sql=kind=="null"?"SELECT NULL::numeric[] AS \"Value\"":kind=="empty"?"SELECT ARRAY[]::numeric[] AS \"Value\"":
            "SELECT ARRAY[NULL,0,-3]::numeric[] AS \"Value\"";
        var result=await db.Database.SqlQueryRaw<BigInteger?[]>(sql).SingleAsync();
        if(kind=="null")Assert.Null(result);else if(kind=="empty")Assert.Empty(result);else Assert.Equal(new BigInteger?[]{null,0,-3},result);
    }
    [Theory] [InlineData("list")] [InlineData("nullable-parameter")]
    public async Task CollectionMaterializationAndNullableParametersUseGuardedConverters(string kind)
    {
        var p=Policy();using var op=ExactProviderFixture.Operation(p);
        await using var c=await PaperTestConnection.OpenVerifiedAsync(PaperTestConnection.CreateConfiguration());
        await using var tx=await c.BeginTransactionAsync();await using var db=Context(c,p);await db.Database.UseTransactionAsync(tx);
        if(kind=="list")Assert.Equal(new BigInteger[]{1,-2},await db.Database.SqlQueryRaw<List<BigInteger>>(
            "SELECT ARRAY[1,-2]::numeric[] AS \"Value\"").SingleAsync());
        else
        {
            var values=new BigInteger?[]{null,-7};
            var param=new NpgsqlParameter<BigInteger?[]>("v",values){NpgsqlDbType=NpgsqlDbType.Array|NpgsqlDbType.Numeric};
            Assert.Equal(values,await db.Database.SqlQueryRaw<BigInteger?[]>("SELECT {0}::numeric[] AS \"Value\"",param).SingleAsync());
        }
    }
    [Theory] [InlineData("bits")] [InlineData("count")] [InlineData("fraction")] [InlineData("special")] [InlineData("multi")] [InlineData("lower")]
    public async Task InvalidServerArrayRejectsWithoutReturningPartialValues(string kind)
    {
        var p=Policy(count:2);using var op=ExactProviderFixture.Operation(p);
        await using var c=await PaperTestConnection.OpenVerifiedAsync(PaperTestConnection.CreateConfiguration());
        await using var tx=await c.BeginTransactionAsync();await using var db=Context(c,p);await db.Database.UseTransactionAsync(tx);
        var body=kind switch {"bits"=>"ARRAY[repeat('9',6000)::numeric]","count"=>"ARRAY[1,2,3]::numeric[]",
            "fraction"=>"ARRAY[1.5]::numeric[]","special"=>"ARRAY['NaN'::numeric]","multi"=>"ARRAY[[1,2]]::numeric[]",
            _=>"array_fill(1::numeric,ARRAY[1],ARRAY[0])"};
        var query=db.Database.SqlQueryRaw<BigInteger[]>("SELECT "+body+" AS \"Value\"");
        if(kind=="bits")await Assert.ThrowsAsync<ExactArithmeticLimitException>(()=>query.SingleAsync());
        else if(kind=="count")await Assert.ThrowsAsync<CapacityExceededException>(()=>query.SingleAsync());
        else if(kind=="multi")await Assert.ThrowsAsync<FormatException>(()=>query.SingleAsync());
        else if(kind=="lower")await Assert.ThrowsAsync<NotSupportedException>(()=>query.SingleAsync());
        else await Assert.ThrowsAsync<InvalidCastException>(()=>query.SingleAsync());
    }
    [Fact] public async Task OriginalWideArrayParameterCannotBypassTightQuota()
    {
        var original=Policy(65536,tight:true);var limits=original.Profile.Limits with {InputBytes=2000,OutputBytes=10000};
        var p=new ExactNumericPolicy(new CapacityProfile("stage3a2-original",3,256,"test-only","Original audited quota.",limits),4);
        using var op=ExactProviderFixture.Operation(p);
        await using var c=await PaperTestConnection.OpenVerifiedAsync(PaperTestConnection.CreateConfiguration());
        await using var tx=await c.BeginTransactionAsync();await using var db=Context(c,p);await db.Database.UseTransactionAsync(tx);
        var values=new[]{(BigInteger.One<<65536)-1};
        await Assert.ThrowsAsync<CapacityExceededException>(()=>db.Database.SqlQueryRaw<bool>(
            "SELECT cardinality({0}::numeric[]) > 0 AS \"Value\"",Parameter(values)).SingleAsync());
        Assert.True(op.Budget.Usage.EstimatedBytes<=limits.EstimatedBytes);Assert.True(op.Budget.Usage.InputBytes<=limits.InputBytes);
    }
    [Theory] [InlineData("en-US")] [InlineData("fa-IR")]
    public async Task ParameterizedAndMeteredLiteralScalarQueriesAgree(string culture)
    {
        var previous=CultureInfo.CurrentCulture;
        try
        {
            CultureInfo.CurrentCulture=CultureInfo.GetCultureInfo(culture);var p=Policy();using var op=ExactProviderFixture.Operation(p);
            await using var c=await PaperTestConnection.OpenVerifiedAsync(PaperTestConnection.CreateConfiguration());
            await using var tx=await c.BeginTransactionAsync();await using var db=Context(c,p);await db.Database.UseTransactionAsync(tx);
            var value=-((BigInteger.One<<2000)-1);var mapping=db.GetService<IRelationalTypeMappingSource>().FindMapping(typeof(BigInteger))!;
            Assert.Null(mapping.JsonValueReaderWriter);var literal=mapping.GenerateSqlLiteral(value);
            var actual=await db.Database.SqlQueryRaw<BigInteger>("SELECT "+literal+"::numeric AS \"Value\"").SingleAsync();
            Assert.Equal(value,actual);
            Assert.Equal(value,await db.Database.SqlQueryRaw<BigInteger>("SELECT {0}::numeric AS \"Value\"",
                new NpgsqlParameter<BigInteger>("n",value){NpgsqlDbType=NpgsqlDbType.Numeric}).SingleAsync());
            Assert.Equal(value,ExactProviderJson.Deserialize<BigInteger>(ExactProviderJson.Serialize(value,p),p));
        }
        finally{CultureInfo.CurrentCulture=previous;}
    }
}
