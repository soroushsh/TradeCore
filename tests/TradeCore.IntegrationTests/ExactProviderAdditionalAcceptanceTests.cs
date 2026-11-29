using System.Numerics;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Infrastructure;
using Microsoft.EntityFrameworkCore.Storage;
using Npgsql;
using Npgsql.EntityFrameworkCore.PostgreSQL.Storage.Internal.Mapping;
using TradeCore.Application.FinancialArithmetic.Capacity;
using TradeCore.Infrastructure.Persistence.ExactNumerics;
using TradeCore.ProviderTests;
using Xunit.Abstractions;
using static TradeCore.IntegrationTests.ExactProviderAcceptanceSupport;

namespace TradeCore.IntegrationTests;

#pragma warning disable EF1001 // Pinned scalar embedded APIs versus array RelationalTypeMapping hierarchy.
#pragma warning disable EF1003 // Closed SQL tokens and provider-generated NULL only.
public sealed class ExactProviderAdditionalAcceptanceTests(ITestOutputHelper output)
{
    [Theory] [InlineData("-0",false)] [InlineData("-0",true)]
    [InlineData("-0.000",false)] [InlineData("-0.000",true)]
    [InlineData("-0e40",false)] [InlineData("-0e40",true)]
    public async Task ServerNegativeZeroNormalizesValueWithoutInventingSignedClrZero(string text,bool asynchronous)
    {
        var p=Policy();using var op=ExactProviderFixture.Operation(p);await using var c=await Open();
        await using(var cmd=new NpgsqlCommand("SELECT @v::numeric::text",c))
        {
            cmd.Parameters.AddWithValue("v",text);var lexical=(string)(await cmd.ExecuteScalarAsync())!;
            Assert.DoesNotContain('-',lexical);Assert.All(lexical,ch=>Assert.True(ch is '0' or '.'));
            output.WriteLine("PostgreSQL normalized numeric lexical zero: {0}",lexical);
        }
        await using var db=Context(c,p);
        var query=db.Database.SqlQueryRaw<BigInteger>("SELECT {0}::numeric AS \"Value\"",text);
        var before=op.Budget.Usage;var value=asynchronous?await query.SingleAsync():query.Single();
        Assert.Equal(BigInteger.Zero,value);Assert.Equal(0,value.Sign);Assert.True(op.Budget.Usage.InputBytes>before.InputBytes);
        // Canonical component parser still rejects "-0"; server normalization is
        // a numeric value transport property, not relaxation of the string codec.
        Assert.Throws<FormatException>(()=>p.ParseComponent("-0"));
    }

    public static IEnumerable<object[]> ArrayNullPaths()
    {
        foreach(var type in new[]{typeof(BigInteger[]),typeof(BigInteger?[]),typeof(List<BigInteger>),typeof(List<BigInteger?>)})
            foreach(var provider in new[]{false,true})yield return new object[]{type,provider};
    }
    [Theory] [MemberData(nameof(ArrayNullPaths))]
    public async Task GeneratedArrayNullExecutesAndSharesAccountingWithEmbeddedScalarNull(Type type,bool provider)
    {
        var p=Policy();using var op=ExactProviderFixture.Operation(p);await using var c=await Open();
        await using var db=Context(c,p);var source=db.GetService<IRelationalTypeMappingSource>();
        var array=source.FindMapping(type)!;Assert.NotNull(array);
        Assert.DoesNotContain(array.GetType().GetMethods(),m=>m.Name.StartsWith("GenerateEmbedded",StringComparison.Ordinal));
        var scalar=(NpgsqlTypeMapping)source.FindMapping(typeof(BigInteger))!;
        var before=op.Budget.Usage;
        var literal=provider?array.GenerateProviderValueSqlLiteral(null):array.GenerateSqlLiteral(null);
        Assert.Equal("NULL",literal);Assert.Equal(Add(before,NullCost(p)),op.Budget.Usage);
        var embedded=scalar.GenerateEmbeddedProviderValueSqlLiteral(null);
        Assert.Equal("NULL",embedded);Assert.Equal(Add(Add(before,NullCost(p)),NullCost(p)),op.Budget.Usage);
        Assert.Null(await db.Database.SqlQueryRaw<BigInteger?[]>("SELECT "+literal+"::numeric[] AS \"Value\"").SingleAsync());
        Assert.Null(await db.Database.SqlQueryRaw<BigInteger?>("SELECT "+embedded+"::numeric AS \"Value\"").SingleAsync());
        Assert.Equal(before.OutputBytes+8,op.Budget.Usage.OutputBytes);
    }
    private static ResourceRequirements NullCost(ExactNumericPolicy p)=>new(0,0,1,0,
        (65536+32*4)*p.Profile.Limits.AllocationSafetyFactor,(65536+32*4)*p.Profile.Limits.WorkSafetyFactor,0,4);

    [Theory] [InlineData(false,false)] [InlineData(false,true)] [InlineData(true,false)] [InlineData(true,true)]
    public async Task NullableNumericLinqHasMatchingSyncAsyncNullAndValueSemantics(bool present,bool asynchronous)
    {
        var p=Policy();using var op=ExactProviderFixture.Operation(p);await using var c=await Open();await using var db=Context(c,p);
        var sql=present?"""
            SELECT 1::integer AS "Id",1::numeric AS "Price",1::numeric AS "Quantity",1::numeric AS "Money",
              1::numeric AS "Coefficient",7::numeric AS "OptionalPrice",1::numeric AS "Ratio_Numerator",3::numeric AS "Ratio_Denominator"
            """:"""
            SELECT 1::integer AS "Id",1::numeric AS "Price",1::numeric AS "Quantity",1::numeric AS "Money",
              1::numeric AS "Coefficient",NULL::numeric AS "OptionalPrice",1::numeric AS "Ratio_Numerator",3::numeric AS "Ratio_Denominator"
            """;
        var query=db.Set<ExactProbeRow>().FromSqlRaw(sql).Select(row=>new{row.OptionalPrice,Missing=row.OptionalPrice==null});
        output.WriteLine(query.ToQueryString());var value=asynchronous?await query.SingleAsync():query.Single();
        Assert.Equal(!present,value.Missing);
        if(present){Assert.True(value.OptionalPrice.HasValue);Assert.Equal(new BigInteger(7),value.OptionalPrice.Value.Value);}
        else Assert.Null(value.OptionalPrice);
    }

    [Theory] [InlineData(-1)] [InlineData(0)] [InlineData(1)]
    public async Task MixedNativeScalarAndArrayUseOneCumulativeInputQuota(int spare)
    {
        var p=Policy();using var op=ExactProviderFixture.Operation(p);await using var c=await Open();
        await using var cmd=new NpgsqlCommand("SELECT 1::numeric,ARRAY[1]::numeric[]",c);
        await using var raw=await cmd.ExecuteReaderAsync();Assert.True(await raw.ReadAsync());
        using var guarded=ExactTextObservationReader.Guard(raw,p);
        // Independent oracle for one scalar full-range reservation and one native
        // array [1]: 24 count/framing bytes plus 10 element bytes (one base-10000 digit).
        const int receiveBits=435413;
        var native=NativeCost(p,receiveBits);
        var input=native.InputBytes+34;
        op.Budget.ChargeResources(Zero with{InputBytes=p.Profile.Limits.InputBytes-input-spare});
        var before=op.Budget.Usage;
        Assert.Equal(BigInteger.One,guarded.GetFieldValue<BigInteger>(0));
        var scalarPaid=Add(Add(before,native),Component(p,1));Assert.Equal(scalarPaid,op.Budget.Usage);
        var count=new ResourceRequirements(0,0,2,0,(4096+128)*p.Profile.Limits.AllocationSafetyFactor,
            (4096+128)*p.Profile.Limits.WorkSafetyFactor,24,0);
        var prefix=Add(Add(Add(scalarPaid,Fixed(p)),Fixed(p)),count);
        if(spare<0)
        {
            Assert.Throws<CapacityExceededException>(()=>guarded.GetFieldValue<BigInteger[]>(1));
            Assert.Equal(prefix,op.Budget.Usage);
        }
        else
        {
            Assert.Equal(new[]{BigInteger.One},guarded.GetFieldValue<BigInteger[]>(1));
            var expected=Add(Add(Add(Add(prefix,Text(p,10)),NativeCost(p,15) with{InputBytes=0}),Component(p,1)),Component(p,1));
            Assert.Equal(expected,op.Budget.Usage);Assert.Equal(p.Profile.Limits.InputBytes-spare,expected.InputBytes);
        }
        output.WriteLine("spare={0}; complete record={1}",spare,op.Budget.Usage);
    }
    private static ResourceRequirements Component(ExactNumericPolicy p,int bits)=>new(0,0,1,0,
        (512+4L*bits)*p.Profile.Limits.AllocationSafetyFactor,(512+4L*bits)*p.Profile.Limits.WorkSafetyFactor,0,0);
    private static ResourceRequirements NativeCost(ExactNumericPolicy p,int bits)
    {
        // log10(2) upper bound as in the public capacity representation contract.
        var digits=BoundedCanonical.DecimalDigitsUpperBound(bits);
        return new(0,0,1,0,(65536+32L*bits+(long)bits*bits/2)*p.Profile.Limits.AllocationSafetyFactor,
            (65536+32L*bits+(long)bits*bits)*p.Profile.Limits.WorkSafetyFactor,16+2*((digits+3L)/4),0);
    }
}
#pragma warning restore EF1003
#pragma warning restore EF1001
