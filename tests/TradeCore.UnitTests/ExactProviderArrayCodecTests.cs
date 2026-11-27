using System.Collections;
using System.Data.Common;
using System.Numerics;
using System.Globalization;
using System.Text;
using System.Text.Json;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Infrastructure;
using Microsoft.EntityFrameworkCore.Storage;
using Npgsql;
using TradeCore.Application.FinancialArithmetic;
using TradeCore.Application.FinancialArithmetic.Capacity;
using TradeCore.Infrastructure.Persistence.ExactNumerics;
using TradeCore.ProviderTests;

namespace TradeCore.UnitTests;

public sealed class ExactProviderArrayCodecTests
{
    private static ExactNumericPolicy Policy(int bits=512,int count=4,bool tight=false)
    {
        var limits=ExactProviderFixture.Policy().Profile.Limits with {IntegerBits=bits,NumeratorBits=bits,DenominatorBits=bits,ProductBits=bits,
            InputBytes=2000,OutputBytes=10000,EstimatedBytes=tight?8000000:100000000000000};
        return new(new CapacityProfile("stage3a2-tests",3,256,"test-only","Explicit synthetic limits; not production settings.",limits),count);
    }
    [Theory] [InlineData(0)] [InlineData(1)] [InlineData(4)]
    public void SnapshotPreservesEmptySingleMaximumAndRepeatedValues(int count)
    {
        var p=Policy();using var op=ExactProviderFixture.Operation(p);
        var original=Enumerable.Repeat(new BigInteger(-7),count).ToArray();
        var result=(BigInteger[])ExactNumericArrays.Snapshot(original,p);
        Assert.Equal(original,result);Assert.NotSame(original,result);
        if(count>0){original[0]=11;Assert.Equal(-7,result[0]);}
        Assert.True(op.Budget.Usage.Operations>1);Assert.True(op.Budget.Usage.InputBytes>=20+4*count);
    }
    [Theory] [InlineData("count")] [InlineData("bits")] [InlineData("nested")] [InlineData("multi")] [InlineData("enumerable")]
    public void UnsafeCollectionInputsRejectBeforeEnumerationOrUnboundedAllocation(string mode)
    {
        var p=Policy();using var op=ExactProviderFixture.Operation(p);
        object input=mode switch {"count"=>new BigInteger[5],"bits"=>new[]{BigInteger.One,BigInteger.One<<512},
            "nested"=>new[]{new[]{BigInteger.One}},"multi"=>new BigInteger[2,2],_=>new EnumerationBomb()};
        if(mode=="count")Assert.Throws<CapacityExceededException>(()=>ExactNumericArrays.Snapshot(input,p));
        else if(mode=="bits")Assert.Throws<ExactArithmeticLimitException>(()=>ExactNumericArrays.Snapshot(input,p));
        else Assert.Throws<NotSupportedException>(()=>ExactNumericArrays.Snapshot(input,p));
    }
    private sealed class EnumerationBomb:IEnumerable<BigInteger>
    { public IEnumerator<BigInteger> GetEnumerator()=>throw new Exception("Must not enumerate");IEnumerator IEnumerable.GetEnumerator()=>GetEnumerator(); }

    [Fact] public void AggregateNativeCostAndWireQuotaCannotBeBypassed()
    {
        var p=Policy(65536,4,true);using var op=ExactProviderFixture.Operation(p);
        var large=(BigInteger.One<<65536)-1;
        Assert.Throws<CapacityExceededException>(()=>ExactNumericArrays.Snapshot(new[]{large},p));
        Assert.True(op.Budget.Usage.EstimatedBytes<=p.Profile.Limits.EstimatedBytes);
        Assert.True(op.Budget.Usage.InputBytes<=p.Profile.Limits.InputBytes);
    }
    [Fact] public void ArraysRequireExplicitCountAndMatchingScope()
    {
        var p=Policy();var disabled=new ExactNumericPolicy(p.Profile);using var op=ExactProviderFixture.Operation(p);
        Assert.Throws<InvalidOperationException>(()=>ExactNumericArrays.Snapshot(new[]{BigInteger.One},disabled));
        Assert.Throws<ArgumentOutOfRangeException>(()=>new ExactNumericPolicy(p.Profile,-1));
        Assert.Throws<ArgumentOutOfRangeException>(()=>new ExactNumericPolicy(p.Profile,int.MaxValue));
    }
    [Fact] public void NullableAndListSnapshotsAreExactAndIndependent()
    {
        var p=Policy();using var op=ExactProviderFixture.Operation(p);
        var values=new List<BigInteger?>{null,-3,0,(BigInteger.One<<300)-1};
        var copy=Assert.IsType<List<BigInteger?>>(ExactNumericArrays.Snapshot(values,p));
        Assert.Equal(values,copy);values.Clear();Assert.Equal(4,copy.Count);
    }
    [Fact] public void IndividuallyValidElementsCannotExceedTheAggregateArena()
    {
        var p=Policy(count:64,tight:true);using var op=ExactProviderFixture.Operation(p);
        Assert.Throws<CapacityExceededException>(()=>ExactNumericArrays.Snapshot(Enumerable.Repeat(BigInteger.One,64).ToArray(),p));
        Assert.True(op.Budget.Usage.EstimatedBytes<=p.Profile.Limits.EstimatedBytes);
    }
    [Theory] [InlineData(-1)] [InlineData(0)] [InlineData(1)]
    public void SignedArrayCoefficientsHaveExactBitBoundaries(int offset)
    {
        var p=Policy();using var op=ExactProviderFixture.Operation(p);var value=(BigInteger.One<<512)-1+offset;
        foreach(var sign in new[]{1,-1})
            if(offset>0)Assert.Throws<ExactArithmeticLimitException>(()=>ExactNumericArrays.Snapshot(new[]{sign*value},p));
            else Assert.Equal(sign*value,Assert.IsType<BigInteger[]>(ExactNumericArrays.Snapshot(new[]{sign*value},p))[0]);
    }
    [Theory] [InlineData(-1)] [InlineData(0)] [InlineData(1)]
    public void ArrayCopyAndNativeEncodingHaveExactModeledByteBoundaries(int offset)
    {
        var p=Policy();long cost;
        using(var measure=ExactProviderFixture.Operation(p))
        {var before=measure.Budget.Usage.EstimatedBytes;_=ExactNumericArrays.Snapshot(new[]{BigInteger.One},p);cost=measure.Budget.Usage.EstimatedBytes-before;}
        var b=new CapacityOperationBudget(p.Profile);using var op=p.BeginOperation(b);
        b.ChargeInfrastructure(p.Profile.Limits.EstimatedBytes-b.Usage.EstimatedBytes-cost+offset,0);
        if(offset>0)Assert.Throws<CapacityExceededException>(()=>ExactNumericArrays.Snapshot(new[]{BigInteger.One},p));
        else Assert.Single((BigInteger[])ExactNumericArrays.Snapshot(new[]{BigInteger.One},p));
        Assert.True(b.Usage.EstimatedBytes<=p.Profile.Limits.EstimatedBytes);
    }
    [Theory] [InlineData(-1)] [InlineData(0)] [InlineData(1)]
    public void Utf8BudgetWinsBeforeEncodingEvenForInvalidMultibyteInput(int offset)
    {
        const string input="\"۱\"";var p=Policy();var b=new CapacityOperationBudget(p.Profile);using var op=p.BeginOperation(b);
        b.ChargeResources(new(0,0,0,0,0,0,p.Profile.Limits.InputBytes-Encoding.UTF8.GetByteCount(input)+offset,0));
        if(offset>0)Assert.Throws<CapacityExceededException>(()=>ExactProviderJson.Deserialize<BigInteger>(input,p));
        else {Assert.Throws<JsonException>(()=>ExactProviderJson.Deserialize<BigInteger>(input,p));Assert.Equal(p.Profile.Limits.InputBytes+offset,b.Usage.InputBytes);}
    }
    [Theory] [InlineData(-1)] [InlineData(0)] [InlineData(1)]
    public void CompleteJsonInputAndOutputUseExactEncodedBoundaries(int offset)
    {
        var p=Policy();var b=new CapacityOperationBudget(p.Profile);using var op=p.BeginOperation(b);
        b.ChargeResources(new(0,0,0,0,0,0,p.Profile.Limits.InputBytes-4+offset,p.Profile.Limits.OutputBytes-4+offset));
        if(offset>0)
        {
            Assert.Throws<CapacityExceededException>(()=>ExactProviderJson.Deserialize<BigInteger>("\"12\"",p));
            Assert.Throws<CapacityExceededException>(()=>ExactProviderJson.Serialize(new MoneyUnits(12),p));
        }
        else
        {
            Assert.Equal(new BigInteger(12),ExactProviderJson.Deserialize<BigInteger>("\"12\"",p));
            Assert.Equal("\"12\"",ExactProviderJson.Serialize(new MoneyUnits(12),p));
            Assert.Equal(p.Profile.Limits.InputBytes+offset,b.Usage.InputBytes);
            Assert.Equal(p.Profile.Limits.OutputBytes+offset,b.Usage.OutputBytes);
        }
    }
    [Theory] [InlineData("\"+0001\"")] [InlineData("\"-0\"")] [InlineData("\"1.0\"")] [InlineData("\"۱\"")]
    [InlineData("\"\\u0031\"")] [InlineData("1")] [InlineData("\"1\" \"2\"")] [InlineData("{\"numerator\":\"2\",\"denominator\":\"4\"}")]
    public void MalformedAndNoncanonicalJsonFails(string input)
    {
        var p=Policy();using var op=ExactProviderFixture.Operation(p);
        Assert.Throws<JsonException>(()=>ExactProviderJson.Deserialize<BigInteger>(input,p));
    }
    [Theory] [InlineData("\"۱\"")] [InlineData("\"🙂\"")]
    public void MultibyteInputIsCountedAsUtf8BeforeCanonicalRejection(string input)
    {
        var p=Policy();using var op=ExactProviderFixture.Operation(p);var before=op.Budget.Usage.InputBytes;
        Assert.Throws<JsonException>(()=>ExactProviderJson.Deserialize<BigInteger>(input,p));
        Assert.Equal(Encoding.UTF8.GetByteCount(input),op.Budget.Usage.InputBytes-before);
    }
    [Theory] [InlineData("en-US")] [InlineData("fa-IR")]
    public void CanonicalSchemaCultureAndWideCoefficientsRemainExact(string culture)
    {
        var previous=CultureInfo.CurrentCulture;
        try
        {
            CultureInfo.CurrentCulture=CultureInfo.GetCultureInfo(culture);var p=Policy();using var op=ExactProviderFixture.Operation(p);
            var big=-((BigInteger.One<<400)-1);var units=new MoneyUnits(big);
            var encoded=ExactProviderJson.Serialize(units,p);
            Assert.Equal("\""+big.ToString(CultureInfo.InvariantCulture)+"\"",encoded);
            Assert.Equal(units,ExactProviderJson.Deserialize<MoneyUnits>(encoded,p));
            Assert.Equal(encoded,ExactProviderJson.Serialize(units,p));
            var ratio=new Rational(-1,3);var rjson=ExactProviderJson.Serialize(ratio,p);
            Assert.Equal("{\"numerator\":\"-1\",\"denominator\":\"3\"}",rjson);
            Assert.Equal(ratio,ExactProviderJson.Deserialize<Rational>(rjson,p));
            Assert.Equal(ratio,ExactProviderJson.Deserialize<ExactRationalComponents>(rjson,p).ToRational(p));
            Assert.Equal("\"1\"",ExactProviderJson.Serialize(new MoneyUnits(1),p));Assert.Equal(112,MoneyUnits.Scale);
            Assert.Null(ExactProviderJson.Deserialize<BigInteger?>("null",p));Assert.Equal("null",ExactProviderJson.Serialize<BigInteger?>(null,p));
        }
        finally{CultureInfo.CurrentCulture=previous;}
    }
    [Theory] [InlineData("{\"denominator\":\"3\",\"numerator\":\"1\"}")]
    [InlineData("{\"numerator\":\"2\",\"denominator\":\"4\"}")]
    [InlineData("{\"numerator\":\"0\",\"denominator\":\"2\"}")]
    [InlineData("{\"numerator\":\"1\",\"denominator\":\"0\"}")]
    [InlineData("{\"numerator\":\"1\",\"denominator\":\"-3\"}")]
    public void InvalidRationalJsonNeverNormalizesStoredInput(string json)
    {
        var p=Policy();using var op=ExactProviderFixture.Operation(p);
        Assert.Throws<JsonException>(()=>ExactProviderJson.Deserialize<Rational>(json,p));
    }
    [Fact] public void OversizedMalformedUnicodeAndMissingScopesFailClosed()
    {
        var p=Policy();Assert.Throws<InvalidOperationException>(()=>ExactProviderJson.Serialize(new MoneyUnits(1),p));
        using var op=ExactProviderFixture.Operation(p);
        Assert.Throws<CapacityExceededException>(()=>ExactProviderJson.Deserialize<BigInteger>(new string('1',2001),p));
        Assert.Throws<ExactArithmeticLimitException>(()=>ExactProviderJson.Deserialize<BigInteger>("\""+new string('9',p.MaximumDigits+1)+"\"",p));
        Assert.Throws<JsonException>(()=>ExactProviderJson.Deserialize<BigInteger>("\"\uD800\"",p));
        Assert.Throws<ExactArithmeticLimitException>(()=>ExactProviderJson.Serialize(new MoneyUnits(BigInteger.One<<512),p));
    }
    [Fact] public void InheritedEfJsonCodecsAreUnavailableAndPublicLiteralsAreBounded()
    {
        var p=Policy(65536,4,true);using var op=ExactProviderFixture.Operation(p);
        using var db=new ExactProbeContext(new DbContextOptionsBuilder().UseNpgsql().Options,p);
        var mapping=db.Model.FindEntityType(typeof(ExactProbeRow))!.FindProperty("Money")!.GetRelationalTypeMapping();
        Assert.Null(mapping.JsonValueReaderWriter);
        var n=(BigInteger.One<<65536)-1;
        Assert.Throws<CapacityExceededException>(()=>mapping.GenerateSqlLiteral(new MoneyUnits(n)));
        Assert.Throws<CapacityExceededException>(()=>mapping.GenerateProviderValueSqlLiteral(n));
        Assert.Equal("-3",mapping.GenerateSqlLiteral(new MoneyUnits(-3)));
    }
    [Theory] [InlineData(1)] [InlineData(-1)]
    public void LargeRationalAndEveryUnitCodecRoundTripCanonicalComponents(int sign)
    {
        var p=Policy();using var op=ExactProviderFixture.Operation(p);var n=sign*((BigInteger.One<<510)-1);
        var rational=new Rational(n,(BigInteger.One<<509)-1);
        Assert.Equal(rational,ExactProviderJson.Deserialize<Rational>(ExactProviderJson.Serialize(rational,p),p));
        Assert.Equal(new PriceUnits(n),ExactProviderJson.Deserialize<PriceUnits>(ExactProviderJson.Serialize(new PriceUnits(n),p),p));
        Assert.Equal(new QuantityUnits(n),ExactProviderJson.Deserialize<QuantityUnits>(ExactProviderJson.Serialize(new QuantityUnits(n),p),p));
        Assert.Equal(new MoneyUnits(n),ExactProviderJson.Deserialize<MoneyUnits>(ExactProviderJson.Serialize(new MoneyUnits(n),p),p));
        Assert.Equal(n,ExactProviderJson.Deserialize<BigInteger>(ExactProviderJson.Serialize(n,p),p));
    }
    [Fact] public void DirectArrayConverterAndParameterCreationShareTheMeter()
    {
        var p=Policy();using var op=ExactProviderFixture.Operation(p);
        using var db=new ExactProbeContext(new DbContextOptionsBuilder().UseNpgsql().Options,p);
        var source=db.GetService<IRelationalTypeMappingSource>();var mapping=source.FindMapping(typeof(BigInteger[]))!;
        Assert.Null(mapping.JsonValueReaderWriter);
#pragma warning disable EF1001 // Deliberately supply native metadata to verify that no inherited JSON helper resurfaces.
        var foreign=new Npgsql.EntityFrameworkCore.PostgreSQL.Storage.Internal.Mapping.NpgsqlBigIntegerTypeMapping();
#pragma warning restore EF1001
        var explicitMapping=((ExactTypeMappingSource)source).FindCollectionMapping("numeric[]",typeof(BigInteger[]),null,foreign)!;
        Assert.Null(explicitMapping.JsonValueReaderWriter);
        Assert.Throws<CapacityExceededException>(()=>mapping.Converter!.ConvertToProvider(new BigInteger[5]));
        Assert.Throws<CapacityExceededException>(()=>mapping.Converter!.ConvertFromProvider(new BigInteger[5]));
        Assert.Throws<CapacityExceededException>(()=>mapping.Comparer.Snapshot(new BigInteger[5]));
        Assert.Throws<CapacityExceededException>(()=>mapping.KeyComparer.GetHashCode(new BigInteger[5]));
        Assert.Throws<CapacityExceededException>(()=>mapping.ProviderValueComparer.Snapshot(new BigInteger[5]));
        using var cmd=new NpgsqlCommand();var input=new[]{new BigInteger(7)};
        var parameter=mapping.CreateParameter(cmd,"p",input);input[0]=8;
        Assert.Equal(new BigInteger(7),Assert.IsType<BigInteger[]>(parameter.Value)[0]);
        Assert.Throws<NotSupportedException>(()=>mapping.GenerateSqlLiteral(input));
    }
    [Fact] public async Task IndependentConversionsCannotResetPinnedAggregateBudgets()
    {
        var p=Policy();using var op=ExactProviderFixture.Operation(p);var before=op.Budget.Usage.OutputBytes;
        await Task.WhenAll(Enumerable.Range(0,20).Select(_=>Task.Run(()=>Assert.Equal("\"1\"",ExactProviderJson.Serialize(new MoneyUnits(1),p)))));
        Assert.Equal(before+60,op.Budget.Usage.OutputBytes);
        var other=new ExactNumericPolicy(p.Profile,3);
        Assert.Throws<InvalidOperationException>(()=>ExactProviderJson.Serialize(new MoneyUnits(1),other));
        var next=new ExactNumericPolicy(new CapacityProfile("stage3a2-next",4,256,"test-only","Different retained profile version.",p.Profile.Limits),4);
        Assert.Throws<InvalidOperationException>(()=>ExactProviderJson.Serialize(new MoneyUnits(1),next));
        Assert.Throws<InvalidOperationException>(()=>ExactNumericArrays.Snapshot(new[]{BigInteger.One},next));
        var prior=op.Budget.Usage;
        _=ExactNumericArrays.Snapshot(new BigInteger[]{1,-2},p);
        var perArray=op.Budget.Usage.InputBytes-prior.InputBytes;
        var perOps=op.Budget.Usage.Operations-prior.Operations;
        var start=op.Budget.Usage;
        await Task.WhenAll(Enumerable.Range(0,10).Select(_=>Task.Run(()=>
            Assert.Equal(new BigInteger[]{1,-2},Assert.IsType<BigInteger[]>(ExactNumericArrays.Snapshot(new BigInteger[]{1,-2},p))))));
        Assert.Equal(start.InputBytes+10*perArray,op.Budget.Usage.InputBytes);
        Assert.Equal(start.Operations+10*perOps,op.Budget.Usage.Operations);
    }

    [Theory] [InlineData(0)] [InlineData(1)] [InlineData(4)]
    public void BinaryArrayParserPreservesNativeEmptyNullableAndSignedValues(int count)
    {
        var p=Policy();using var op=ExactProviderFixture.Operation(p);
        var expected=new BigInteger?[]{null,-7,0,(BigInteger.One<<500)-1}.Take(count).ToArray();
        using var stream=new MemoryStream(Wire(expected));
        Assert.Equal(expected,(BigInteger?[])ExactNumericArrays.ReadBinary(stream,true,p));
        if(count>0){using var second=new MemoryStream(Wire(expected));Assert.Throws<InvalidCastException>(()=>ExactNumericArrays.ReadBinary(second,false,p));}
    }
    [Theory] [InlineData("count")] [InlineData("bits")] [InlineData("dimension")] [InlineData("oid")] [InlineData("truncated")]
    public void InvalidBinaryHeadersAndCoefficientsFailWithoutPartialResults(string kind)
    {
        var p=Policy();using var op=ExactProviderFixture.Operation(p);
        var data=Wire(kind=="bits"?new BigInteger?[]{BigInteger.One<<512}:new BigInteger?[]{1});
        if(kind=="count")System.Buffers.Binary.BinaryPrimitives.WriteInt32BigEndian(data.AsSpan(12),int.MaxValue);
        if(kind=="dimension")data[3]=2;if(kind=="oid")data[11]=23;
        if(kind=="truncated")data=data[..^1];using var stream=new MemoryStream(data);
        if(kind=="count")Assert.Throws<CapacityExceededException>(()=>ExactNumericArrays.ReadBinary(stream,false,p));
        else if(kind=="bits")Assert.Throws<ExactArithmeticLimitException>(()=>ExactNumericArrays.ReadBinary(stream,false,p));
        else if(kind=="truncated")Assert.Throws<EndOfStreamException>(()=>ExactNumericArrays.ReadBinary(stream,false,p));
        else Assert.Throws<FormatException>(()=>ExactNumericArrays.ReadBinary(stream,false,p));
    }
    // Independent synthetic PostgreSQL binary writer, used only to construct test operands.
    private static byte[] Wire(BigInteger?[] values)
    {
        using var stream=new MemoryStream();
        void I(int n){Span<byte>b=stackalloc byte[4];System.Buffers.Binary.BinaryPrimitives.WriteInt32BigEndian(b,n);stream.Write(b);}
        void S(int n){Span<byte>b=stackalloc byte[2];System.Buffers.Binary.BinaryPrimitives.WriteUInt16BigEndian(b,(ushort)n);stream.Write(b);}
        I(values.Length==0?0:1);I(values.Any(x=>x is null)?1:0);I(1700);
        if(values.Length!=0){I(values.Length);I(1);}
        foreach(var value in values)
        {
            if(value is null){I(-1);continue;}
            var digits=new List<ushort>();var remaining=BigInteger.Abs(value.Value);
            while(remaining>0){remaining=BigInteger.DivRem(remaining,10000,out var r);digits.Add((ushort)r);}
            I(8+2*digits.Count);S(digits.Count);S(digits.Count==0?0:digits.Count-1);S(value.Value.Sign<0?0x4000:0);S(0);
            for(var i=digits.Count-1;i>=0;i--)S(digits[i]);
        }
        return stream.ToArray();
    }
}
