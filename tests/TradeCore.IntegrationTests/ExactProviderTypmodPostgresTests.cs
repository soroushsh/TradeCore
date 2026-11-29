using Npgsql;
using NpgsqlTypes;
using TradeCore.Application.FinancialArithmetic.Capacity;
using TradeCore.ProviderTests;
using Xunit.Abstractions;
using static TradeCore.IntegrationTests.ExactProviderAcceptanceSupport;

namespace TradeCore.IntegrationTests;

/// <summary>SELECT-only native typmod qualification. Compile offline; execute only under separate approval.</summary>
public sealed class ExactProviderTypmodPostgresTests(ITestOutputHelper output)
{
    private static string Sql(string type)=>type switch {
        "bpchar"=>"SELECT @v::pg_catalog.bpchar(16)",
        "varchar"=>"SELECT @v::pg_catalog.varchar(16)",_=>throw new ArgumentOutOfRangeException(nameof(type))};
    public static IEnumerable<object?[]> Values()
    {
        foreach(var type in new[]{"bpchar","varchar"})
            foreach(var value in new string?[]{"abc","éیک🙂","",null})yield return [type,value];
    }
    [Theory] [MemberData(nameof(Values))]
    public async Task NativeLengthQualifiedValuesPreservePaddingAndNulls(string type,string? value)
    {
        var p=Policy();using var op=ExactProviderFixture.Operation(p);
        await using var c=await Open();await using var cmd=new NpgsqlCommand(Sql(type),c);
        cmd.Parameters.Add(new NpgsqlParameter("v",NpgsqlDbType.Text){Value=(object?)value??DBNull.Value});
        await using var raw=await cmd.ExecuteReaderAsync();Assert.True(await raw.ReadAsync());
        Assert.Equal(type=="bpchar"?"character(16)":"character varying(16)",raw.GetDataTypeName(0));
        using var observed=new ExactTextObservationReader(raw);using var guarded=ExactTextObservationReader.Guard(observed,p);
        var before=op.Budget.Usage;
        if(value is null){Assert.True(guarded.IsDBNull(0));Assert.Equal(before,op.Budget.Usage);Assert.Equal(0,observed.StreamOpens);Assert.Equal(0,observed.LengthCalls);}
        else {
            // PostgreSQL lengths count Unicode scalars; CLR PadRight counts UTF-16 code units.
            var expected=type=="bpchar"?value+new string(' ',16-value.EnumerateRunes().Count()):value;
            Assert.Equal(expected,guarded.GetString(0));Assert.Equal(ReadText(before,p,expected),op.Budget.Usage);
            Assert.Equal(System.Text.Encoding.UTF8.GetByteCount(expected),observed.BytesRead);
        }
        Assert.Equal(0,observed.CharacterScans);Assert.Equal(0,observed.StringDecodes);
        output.WriteLine("SELECT native typmod={0}, usage={1}",raw.GetDataTypeName(0),op.Budget.Usage);
    }

    [Theory] [InlineData("bpchar",-1)] [InlineData("bpchar",0)] [InlineData("bpchar",1)]
    [InlineData("varchar",-1)] [InlineData("varchar",0)] [InlineData("varchar",1)]
    public async Task NativeLengthQualifiedWireQuotaIsAtomic(string type,int spare)
    {
        const string value="éیک";var expected=type=="bpchar"?value.PadRight(16):value;
        var bytes=System.Text.Encoding.UTF8.GetByteCount(expected);var p=Policy(10000);using var op=ExactProviderFixture.Operation(p);
        await using var c=await Open();await using var cmd=new NpgsqlCommand(Sql(type),c);cmd.Parameters.AddWithValue("v",value);
        await using var raw=await cmd.ExecuteReaderAsync();Assert.True(await raw.ReadAsync());
        using var observed=new ExactTextObservationReader(raw);using var guarded=ExactTextObservationReader.Guard(observed,p);
        op.Budget.ChargeResources(Zero with{InputBytes=p.Profile.Limits.InputBytes-bytes-spare});var before=op.Budget.Usage;
        if(spare<0){Assert.Throws<CapacityExceededException>(()=>guarded.GetString(0));Assert.Equal(Add(before,Fixed(p)),op.Budget.Usage);Assert.Equal(0,observed.StreamOpens);Assert.Equal(0,observed.BytesRead);}
        else {Assert.Equal(expected,guarded.GetString(0));Assert.Equal(ReadText(before,p,expected),op.Budget.Usage);Assert.Equal(bytes,observed.BytesRead);}
        Assert.Equal(1,observed.LengthCalls);Assert.Equal(0,observed.StringDecodes);Assert.Equal(0,observed.CharacterScans);
        output.WriteLine("SELECT type={0}; spare={1}; usage={2}",raw.GetDataTypeName(0),spare,op.Budget.Usage);
    }

    [Theory] [InlineData("bpchar1","character","é")]
    [InlineData("bpchar2","character(2)","é ")]
    [InlineData("varchar1","character varying(1)","é")]
    [InlineData("varcharMax","character varying(10485760)","é")]
    public async Task NativeModifierEdgesUseSmallPayloads(string shape,string metadata,string expected)
    {
        var sql=shape switch {"bpchar1"=>"SELECT 'é'::pg_catalog.bpchar(1)","bpchar2"=>"SELECT 'é'::pg_catalog.bpchar(2)",
            "varchar1"=>"SELECT 'é'::pg_catalog.varchar(1)","varcharMax"=>"SELECT 'é'::pg_catalog.varchar(10485760)",_=>throw new ArgumentOutOfRangeException(nameof(shape))};
        var p=Policy();using var op=ExactProviderFixture.Operation(p);await using var c=await Open();await using var cmd=new NpgsqlCommand(sql,c);
        await using var raw=await cmd.ExecuteReaderAsync();Assert.True(await raw.ReadAsync());Assert.Equal(metadata,raw.GetDataTypeName(0));
        using var guarded=ExactTextObservationReader.Guard(raw,p);var before=op.Budget.Usage;
        Assert.Equal(expected,guarded.GetString(0));Assert.Equal(ReadText(before,p,expected),op.Budget.Usage);
        output.WriteLine("{0}; metadata={1}; usage={2}",sql,metadata,op.Budget.Usage);
    }
}
