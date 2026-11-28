using System.Data.Common;
using System.Globalization;
using System.Numerics;
using System.Reflection;
using System.Text;
using System.Text.Json;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Infrastructure;
using Microsoft.EntityFrameworkCore.Storage;
using Npgsql.EntityFrameworkCore.PostgreSQL.Storage.Internal.Mapping;
using TradeCore.Application.FinancialArithmetic;
using TradeCore.Application.FinancialArithmetic.Capacity;
using TradeCore.Infrastructure.Persistence.ExactNumerics;
using TradeCore.ProviderTests;

namespace TradeCore.UnitTests;

#pragma warning disable EF1001 // Inspect the pinned provider's actual inherited mapping APIs.
public sealed class ExactProviderTextNullTests
{
    private static ExactNumericPolicy Policy(int bits=1024,long input=2000,int version=21)
    {
        var limits=ExactProviderFixture.Policy().Profile.Limits with {IntegerBits=bits,NumeratorBits=bits,DenominatorBits=bits,ProductBits=bits,InputBytes=input};
        return new(new CapacityProfile("stage3a21-offline",version,256,"test-only","Explicit test policy; no production allowance.",limits),4);
    }
    [Theory] [InlineData("missing")] [InlineData("disposed")] [InlineData("mismatch")] [InlineData("work")] [InlineData("bytes")]
    public void ReaderRejectsBeforeAnyMetadataOrDecodeWhenScopeOrArenaIsInvalid(string mode)
    {
        var p=Policy();using var trap=new ExactTextObservationReader(Encoding.UTF8.GetBytes(new string('9',1000)));
        using var reader=ExactTextObservationReader.Guard(trap,p);
        ExactProviderOperation? op=null;
        try
        {
            if(mode!="missing")op=ExactProviderFixture.Operation(mode=="mismatch"?Policy(version:22):p);
            if(mode=="disposed")op!.Dispose();
            if(mode=="work")op!.Budget.ChargeResources(new(0,0,0,0,0,p.Profile.Limits.WorkUnits-op.Budget.Usage.WorkUnits,0,0));
            if(mode=="bytes")op!.Budget.ChargeInfrastructure(p.Profile.Limits.EstimatedBytes-op.Budget.Usage.EstimatedBytes,0);
            if(mode is "work" or "bytes")Assert.Throws<CapacityExceededException>(()=>reader.GetString(0));
            else Assert.Throws<InvalidOperationException>(()=>reader.GetString(0));
            Assert.Equal(0,trap.MetadataCalls);Assert.Equal(0,trap.LengthCalls);AssertNoDecode(trap);
        }
        finally{op?.Dispose();}
    }
    [Theory] [InlineData(2000000)] [InlineData(2001)] [InlineData(long.MaxValue)] [InlineData(-1)]
    public void WireLengthRejectsBeforePayloadAccess(long length)
    {
        var p=Policy();using var op=ExactProviderFixture.Operation(p);
        using var trap=new ExactTextObservationReader([],length);using var reader=ExactTextObservationReader.Guard(trap,p);
        var initial=op.Budget.Usage;
        Assert.Throws<CapacityExceededException>(()=>reader.GetString(0));
        Assert.Equal(1,trap.LengthCalls);AssertNoDecode(trap);Assert.Equal(initial.InputBytes,op.Budget.Usage.InputBytes);
        Assert.True(op.Budget.Usage.WorkUnits>initial.WorkUnits); // bounded metadata preflight is paid
    }
    [Theory] [InlineData(0)] [InlineData(1999)] [InlineData(2000)]
    public void EmptyAndExactWireBoundariesPreserveEveryByte(int length)
    {
        var p=Policy();using var op=ExactProviderFixture.Operation(p);var expected=new string('9',length);
        using var trap=new ExactTextObservationReader(Encoding.UTF8.GetBytes(expected));using var reader=ExactTextObservationReader.Guard(trap,p);
        Assert.Equal(expected,reader.GetString(0));Assert.Equal(length,trap.BytesRead);Assert.Equal(length,op.Budget.Usage.InputBytes);
        Assert.Equal(0,trap.CharacterScans);Assert.Equal(0,trap.StringDecodes);Assert.Equal(1,trap.StreamOpens);
    }
    [Theory] [InlineData(-1)] [InlineData(0)] [InlineData(1)]
    public void MultibyteWireQuotaIsCheckedBeforeOpeningStream(int offset)
    {
        const string text="éفارسی🙂";var bytes=Encoding.UTF8.GetBytes(text);var p=Policy();using var op=ExactProviderFixture.Operation(p);
        op.Budget.ChargeResources(new(0,0,0,0,0,0,p.Profile.Limits.InputBytes-bytes.Length+offset,0));
        using var trap=new ExactTextObservationReader(bytes);using var reader=ExactTextObservationReader.Guard(trap,p);
        if(offset>0){Assert.Throws<CapacityExceededException>(()=>reader.GetString(0));AssertNoDecode(trap);}
        else{Assert.Equal(text,reader.GetString(0));Assert.Equal(bytes.Length,trap.BytesRead);Assert.Equal(p.Profile.Limits.InputBytes+offset,op.Budget.Usage.InputBytes);}
    }
    [Theory] [InlineData("80")] [InlineData("C0AF")] [InlineData("EDA080")] [InlineData("F4908080")] [InlineData("F09F99")]
    public void MalformedUtf8RejectsWithoutReplacementAndStillPaysBoundedDecode(string hex)
    {
        var bytes=Convert.FromHexString(hex);var p=Policy();using var op=ExactProviderFixture.Operation(p);
        using var trap=new ExactTextObservationReader(bytes);using var reader=ExactTextObservationReader.Guard(trap,p);
        var error=Assert.Throws<FormatException>(()=>reader.GetString(0));Assert.Equal("Malformed UTF-8.",error.Message);
        Assert.Equal(bytes.Length,op.Budget.Usage.InputBytes);Assert.Equal(bytes.Length,trap.BytesRead);
        Assert.Equal(0,trap.CharacterScans);Assert.Equal(0,trap.StringDecodes);
    }
    [Theory] [InlineData("short")] [InlineData("long")] [InlineData("unsupported")]
    public void InconsistentOrUnsupportedFieldsCannotReturnTruncatedText(string mode)
    {
        var p=Policy();using var op=ExactProviderFixture.Operation(p);
        using var trap=new ExactTextObservationReader(Encoding.UTF8.GetBytes("abc"),mode=="short"?4:mode=="long"?2:3);
        if(mode=="unsupported")trap.TypeName="jsonb";
        using var reader=ExactTextObservationReader.Guard(trap,p);
        if(mode=="short")Assert.Throws<EndOfStreamException>(()=>reader.GetString(0));
        else if(mode=="long")Assert.Throws<FormatException>(()=>reader.GetString(0));
        else{Assert.Throws<NotSupportedException>(()=>reader.GetString(0));AssertNoDecode(trap);}
    }
    [Theory] [InlineData("direct")] [InlineData("generic")] [InlineData("async")]
    public async Task ReaderOverloadsShareTheSameBoundary(string mode)
    {
        var p=Policy();using var op=ExactProviderFixture.Operation(p);
        using var trap=new ExactTextObservationReader(Encoding.UTF8.GetBytes("🙂"));using var reader=ExactTextObservationReader.Guard(trap,p);
        var actual=mode=="direct"?reader.GetString(0):mode=="generic"?reader.GetFieldValue<string>(0):await reader.GetFieldValueAsync<string>(0);
        Assert.Equal("🙂",actual);Assert.Equal(4,op.Budget.Usage.InputBytes);Assert.Equal(4,trap.BytesRead);Assert.Equal(0,trap.CharacterScans);
        Assert.Throws<NotSupportedException>(()=>reader.GetChars(0,0,null,0,0));
        Assert.Throws<NotSupportedException>(()=>reader.GetTextReader(0));Assert.Throws<NotSupportedException>(()=>reader.GetStream(0));
    }
    [Theory] [InlineData("A",false)] [InlineData("ف",false)] [InlineData("A",true)] [InlineData("ف",true)]
    [InlineData("AB",false)] [InlineData("🙂",true)]
    public void CharacterOverloadsCannotBypassTextMeterOrTruncate(string text,bool generic)
    {
        var p=Policy();using var op=ExactProviderFixture.Operation(p);
        using var trap=new ExactTextObservationReader(Encoding.UTF8.GetBytes(text));using var r=ExactTextObservationReader.Guard(trap,p);
        char Read()=>generic?r.GetFieldValue<char>(0):r.GetChar(0);
        if(text.Length!=1)Assert.Throws<InvalidCastException>(()=>Read());else Assert.Equal(text[0],Read());
        Assert.Equal(Encoding.UTF8.GetByteCount(text),op.Budget.Usage.InputBytes);Assert.Equal(0,trap.CharacterScans);Assert.Equal(0,trap.StringDecodes);
    }
    [Theory] [InlineData("en-US")] [InlineData("fa-IR")]
    public async Task RepeatedAndConcurrentDecodesUseOnePinnedCumulativeArena(string culture)
    {
        var previous=CultureInfo.CurrentCulture;
        try
        {
            CultureInfo.CurrentCulture=CultureInfo.GetCultureInfo(culture);var p=Policy();using var op=ExactProviderFixture.Operation(p);
            await Task.WhenAll(Enumerable.Range(0,30).Select(index=>Task.Run(()=>{
                using var trap=new ExactTextObservationReader(Encoding.UTF8.GetBytes("é🙂"));using var reader=ExactTextObservationReader.Guard(trap,p);
                Assert.Equal("é🙂",reader.GetString(0));Assert.Equal(6,trap.BytesRead);
            })));
            Assert.Equal(180,op.Budget.Usage.InputBytes);
            using var repeated=new ExactTextObservationReader(Encoding.UTF8.GetBytes("1"));using var r=ExactTextObservationReader.Guard(repeated,p);
            for(var i=0;i<3;i++)Assert.Equal("1",r.GetString(0));Assert.Equal(183,op.Budget.Usage.InputBytes);
        }
        finally{CultureInfo.CurrentCulture=previous;}
    }
    [Fact] public async Task ConcurrentReadersCompeteAtomicallyForRemainingWireQuota()
    {
        var p=Policy();using var op=ExactProviderFixture.Operation(p);var successes=0;var rejections=0;
        op.Budget.ChargeResources(new(0,0,0,0,0,0,p.Profile.Limits.InputBytes-4,0));
        await Task.WhenAll(Enumerable.Range(0,2).Select(index=>Task.Run(()=>{
            using var trap=new ExactTextObservationReader(Encoding.UTF8.GetBytes("🙂"));using var reader=ExactTextObservationReader.Guard(trap,p);
            try{Assert.Equal("🙂",reader.GetString(0));Interlocked.Increment(ref successes);}
            catch(CapacityExceededException){AssertNoDecode(trap);Interlocked.Increment(ref rejections);}
        })));
        Assert.Equal(1,successes);Assert.Equal(1,rejections);Assert.Equal(p.Profile.Limits.InputBytes,op.Budget.Usage.InputBytes);
    }
    [Theory] [InlineData(false)] [InlineData(true)]
    public void DirectUtf16PreflightStopsAtQuotaCrossingBeforeMalformedTail(bool output)
    {
        var p=Policy();using var op=ExactProviderFixture.Operation(p);
        var remaining=20L;
        op.Budget.ChargeResources(new(0,0,0,0,0,0,output?0:p.Profile.Limits.InputBytes-remaining,output?p.Profile.Limits.OutputBytes-remaining:0));
        // 11 UTF-16 chars fit the cheap lower bound, but the seventh 3-byte scalar
        // exceeds 20 bytes. Reaching the lone surrogate would give FormatException.
        var input=new string('\u0800',10)+"\uD800";
        var before=op.Budget.Usage;
        Assert.Throws<CapacityExceededException>(()=>Measure(input,p,output));
        Assert.True(op.Budget.Usage.WorkUnits>before.WorkUnits);
        Assert.Equal(before.InputBytes,op.Budget.Usage.InputBytes);Assert.Equal(before.OutputBytes,op.Budget.Usage.OutputBytes);
    }
    [Theory] [InlineData("memory",-1)] [InlineData("memory",0)] [InlineData("memory",1)]
    [InlineData("work",-1)] [InlineData("work",0)] [InlineData("work",1)]
    public void TextDecodeReservationHasIndependentExactResourceBoundaries(string resource,int offset)
    {
        var p=Policy();using var op=ExactProviderFixture.Operation(p);
        // Fixed metadata 512*2 plus codec (65536+32*3)*2, independently derived.
        const long required=132288;
        if(resource=="memory")op.Budget.ChargeInfrastructure(p.Profile.Limits.EstimatedBytes-op.Budget.Usage.EstimatedBytes-required+offset,0);
        else op.Budget.ChargeResources(new(0,0,0,0,0,p.Profile.Limits.WorkUnits-op.Budget.Usage.WorkUnits-required+offset,0,0));
        using var trap=new ExactTextObservationReader(Encoding.UTF8.GetBytes("abc"));using var reader=ExactTextObservationReader.Guard(trap,p);
        if(offset>0){Assert.Throws<CapacityExceededException>(()=>reader.GetString(0));AssertNoDecode(trap);}
        else Assert.Equal("abc",reader.GetString(0));
        Assert.True(op.Budget.Usage.EstimatedBytes<=p.Profile.Limits.EstimatedBytes);Assert.True(op.Budget.Usage.WorkUnits<=p.Profile.Limits.WorkUnits);
    }
    [Theory] [InlineData(0)] [InlineData(1)] [InlineData(2)] [InlineData(3)]
    public void MalformedUtf16NeverUsesReplacementEncoding(int kind)
    {
        // Attribute strings themselves use UTF-8 metadata and cannot retain lone
        // surrogates. Construct the invalid UTF-16 code units at runtime instead.
        var high=new string((char)0xD800,1);var low=new string((char)0xDC00,1);
        var text=kind switch{0=>high,1=>low,2=>high+"x",_=>"x"+low};
        var p=Policy();using var op=ExactProviderFixture.Operation(p);
        Assert.Throws<FormatException>(()=>Measure(text,p,false));
        Assert.Throws<JsonException>(()=>ExactProviderJson.Deserialize<BigInteger>("\""+text+"\"",p));
        Assert.Throws<FormatException>(()=>p.ParseComponent(text));
    }
    [Fact] public void HugeStringsRejectBeforeScanningOrEncodingAndNumericBoundariesRemainExact()
    {
        var p=Policy();var enormous=new string('9',2000000);using var op=ExactProviderFixture.Operation(p);var before=op.Budget.Usage;
        Assert.Throws<CapacityExceededException>(()=>Measure(enormous,p,false));Assert.Equal(before,op.Budget.Usage);
        Assert.Throws<CapacityExceededException>(()=>ExactProviderJson.Deserialize<BigInteger>(enormous,p));Assert.Equal(before,op.Budget.Usage);
        Assert.Throws<CapacityExceededException>(()=>p.ParseComponent(enormous));Assert.Equal(before,op.Budget.Usage);
        Assert.Equal(0,Measure("",p,false));
        var max=(BigInteger.One<<1024)-1;Assert.Equal(max,p.ParseComponent(CanonicalInteger.Format(max)));
        Assert.Throws<ExactArithmeticLimitException>(()=>p.ParseComponent(CanonicalInteger.Format(max+1)));
        Assert.Throws<FormatException>(()=>p.ParseComponent("-0"));
    }
    [Theory] [InlineData(-1)] [InlineData(0)] [InlineData(1)]
    public void JsonAndNumericUnicodeRejectOnlyAfterCorrectUtf8Accounting(int offset)
    {
        var p=Policy();using var op=ExactProviderFixture.Operation(p);const string json="\"🙂\"";
        op.Budget.ChargeResources(new(0,0,0,0,0,0,p.Profile.Limits.InputBytes-6+offset,0));
        if(offset>0)Assert.Throws<CapacityExceededException>(()=>ExactProviderJson.Deserialize<BigInteger>(json,p));
        else{Assert.Throws<JsonException>(()=>ExactProviderJson.Deserialize<BigInteger>(json,p));Assert.Equal(p.Profile.Limits.InputBytes+offset,op.Budget.Usage.InputBytes);}
    }
    [Theory] [InlineData("۱",-1)] [InlineData("۱",0)] [InlineData("۱",1)]
    [InlineData("🙂",-1)] [InlineData("🙂",0)] [InlineData("🙂",1)]
    public void NumericInputUsesActualUtf8AndNeverTreatsLocalizedDigitsAsCanonical(string text,int offset)
    {
        var p=Policy();using var op=ExactProviderFixture.Operation(p);var bytes=Encoding.UTF8.GetByteCount(text);
        op.Budget.ChargeResources(new(0,0,0,0,0,0,p.Profile.Limits.InputBytes-bytes+offset,0));
        if(offset>0)Assert.Throws<CapacityExceededException>(()=>p.ParseComponent(text));
        else{Assert.Throws<FormatException>(()=>p.ParseComponent(text));Assert.Equal(p.Profile.Limits.InputBytes+offset,op.Budget.Usage.InputBytes);}
    }
    [Theory] [InlineData(false)] [InlineData(true)]
    public void DirectMeasureRequiresScopeBeforeAnyCharacterRead(bool output)
    {
        var p=Policy();Assert.Throws<InvalidOperationException>(()=>Measure("\uD800",p,output));
        using var op=ExactProviderFixture.Operation(p);var other=Policy(version:22);
        Assert.Throws<InvalidOperationException>(()=>Measure("\uD800",other,output));
    }
    [Fact] public void MaximumVerifiedBigIntegerTextAndCanonicalRationalRemainLossless()
    {
        var p=Policy(bits:65536,input:100000);using var op=ExactProviderFixture.Operation(p);
        var n=(BigInteger.One<<65536)-1;var text=CanonicalInteger.Format(n);
        Assert.Equal(n,p.ParseComponent(text));Assert.Equal(-n,p.ParseComponent("-"+text));
        var r=new Rational(-n,BigInteger.One<<65535);var json=ExactProviderJson.Serialize(r,p);
        Assert.Equal(r,ExactProviderJson.Deserialize<Rational>(json,p));
        Assert.Equal(112,MoneyUnits.Scale);Assert.Equal(28,PriceUnits.Scale);Assert.Equal(28,QuantityUnits.Scale);
        Assert.Equal("bigint-numeric-components-v4",ExactNumericPolicy.Format);Assert.Equal("exact-provider-resources-v4",ExactProviderOperation.ResourceModel);
        Assert.Throws<ExactArithmeticLimitException>(()=>p.ParseComponent(CanonicalInteger.Format(n+1)));
    }
    private static int Measure(string text,ExactNumericPolicy p,bool output)
        => MeasureCall(text,p,output);
    private static readonly Func<string,ExactNumericPolicy,bool,int> MeasureCall=typeof(ExactNumericPolicy).Assembly
        .GetType("TradeCore.Infrastructure.Persistence.ExactNumerics.ExactProviderEncoding",true)!
        .GetMethod("Measure",BindingFlags.Static|BindingFlags.NonPublic)!.CreateDelegate<Func<string,ExactNumericPolicy,bool,int>>();
    private static void AssertNoDecode(ExactTextObservationReader trap)
    { Assert.Equal(0,trap.CharacterScans);Assert.Equal(0,trap.StringDecodes);Assert.Equal(0,trap.StreamOpens);Assert.Equal(0,trap.BytesRead); }

    public static IEnumerable<object[]> NullPaths()
    {
        foreach(var type in new[]{"coefficient","price","quantity","money","array"})
            foreach(var path in type=="array"?new[]{"model","provider"}:new[]{"model","provider","embedded-model","embedded-provider"})
                foreach(var remaining in new[]{3,4,5})yield return new object[]{type,path,remaining};
    }
    private static RelationalTypeMapping Mapping(ExactProbeContext db,string type)
        => type=="array"?db.GetService<IRelationalTypeMappingSource>().FindMapping(typeof(BigInteger[]))!:
            db.Model.FindEntityType(typeof(ExactProbeRow))!.FindProperty(type switch {"price"=>"Price","quantity"=>"Quantity","money"=>"Money",_=>"Coefficient"})!.GetRelationalTypeMapping();
    private static string Null(RelationalTypeMapping m,string path)=>path switch{
        "model"=>m.GenerateSqlLiteral(null),"provider"=>m.GenerateProviderValueSqlLiteral(null),
        "embedded-model"=>((NpgsqlTypeMapping)m).GenerateEmbeddedSqlLiteral(null),
        _=>((NpgsqlTypeMapping)m).GenerateEmbeddedProviderValueSqlLiteral(null)};
    [Theory] [MemberData(nameof(NullPaths))]
    public void EveryNullLiteralOverloadChargesFourBytesAtomically(string type,string path,int remaining)
    {
        var p=Policy();using var op=ExactProviderFixture.Operation(p);using var db=new ExactProbeContext(new DbContextOptionsBuilder().UseNpgsql().Options,p);
        var mapping=Mapping(db,type);op.Budget.ChargeResources(new(0,0,0,0,0,0,0,p.Profile.Limits.OutputBytes-remaining));var initial=op.Budget.Usage;
        if(remaining<4){Assert.Throws<CapacityExceededException>(()=>Null(mapping,path));Assert.Equal(initial,op.Budget.Usage);}
        else{Assert.Equal("NULL",Null(mapping,path));Assert.Equal(initial.OutputBytes+4,op.Budget.Usage.OutputBytes);Assert.Equal(initial.Operations+1,op.Budget.Usage.Operations);}
    }
    [Theory] [InlineData("model")] [InlineData("provider")] [InlineData("embedded-model")] [InlineData("embedded-provider")]
    public void NullOverloadsRejectMissingDisposedScopesAndRetainRecoveryBudget(string path)
    {
        var p=Policy();using var db=new ExactProbeContext(new DbContextOptionsBuilder().UseNpgsql().Options,p);var m=Mapping(db,"money");
        Assert.Throws<InvalidOperationException>(()=>Null(m,path));var b=new CapacityOperationBudget(p.Profile);
        using(var op=p.BeginOperation(b)){Assert.Equal("NULL",Null(m,path));Assert.Equal(4,b.Usage.OutputBytes);}
        Assert.Throws<InvalidOperationException>(()=>Null(m,path));
        using(var op=p.BeginOperation(b)){Assert.Equal("NULL",Null(m,path));Assert.Equal(8,b.Usage.OutputBytes);}
        var wrong=Policy(version:22);Assert.Throws<InvalidOperationException>(()=>wrong.BeginOperation(b));Assert.Equal(8,b.Usage.OutputBytes);
    }
    [Theory] [InlineData("memory")] [InlineData("work")] [InlineData("operations")]
    public void NullResourceFailureIsAtomicAndCannotPublishSuccess(string resource)
    {
        var p=Policy();using var op=ExactProviderFixture.Operation(p);using var db=new ExactProbeContext(new DbContextOptionsBuilder().UseNpgsql().Options,p);var m=Mapping(db,"money");
        var cost=resource switch{
            "memory"=>new ResourceRequirements(0,0,0,0,p.Profile.Limits.EstimatedBytes-op.Budget.Usage.EstimatedBytes,0,0,0),
            "work"=>new ResourceRequirements(0,0,0,0,0,p.Profile.Limits.WorkUnits-op.Budget.Usage.WorkUnits,0,0),
            _=>new ResourceRequirements(0,0,p.Profile.Limits.AllocationSteps-op.Budget.Usage.Operations,0,0,0,0,0)};
        op.Budget.ChargeResources(cost);var before=op.Budget.Usage;
        Assert.Throws<CapacityExceededException>(()=>Null(m,"embedded-model"));Assert.Equal(before,op.Budget.Usage);
    }
    [Fact] public async Task RepeatedConcurrentAndClonedNullPathsCannotResetCounters()
    {
        var p=Policy();using var op=ExactProviderFixture.Operation(p);using var db=new ExactProbeContext(new DbContextOptionsBuilder().UseNpgsql().Options,p);var m=Mapping(db,"money");
        var clones=new[]{m,m.Clone(),m.WithPrecisionAndScale(null,null),m.WithStoreTypeAndSize("numeric",null)};
        await Task.WhenAll(Enumerable.Range(0,40).Select(i=>Task.Run(()=>Assert.Equal("NULL",Null(clones[i%4],i%2==0?"embedded-model":"embedded-provider")))));
        Assert.Equal(160,op.Budget.Usage.OutputBytes);Assert.Equal(41,op.Budget.Usage.Operations);
        Assert.All(clones,mapping=>Assert.Null(mapping.JsonValueReaderWriter));
    }
}
#pragma warning restore EF1001
