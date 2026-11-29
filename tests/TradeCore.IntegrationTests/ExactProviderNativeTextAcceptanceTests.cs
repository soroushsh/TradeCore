using Npgsql;
using NpgsqlTypes;
using TradeCore.Application.FinancialArithmetic.Capacity;
using TradeCore.ProviderTests;
using Xunit.Abstractions;
using static TradeCore.IntegrationTests.ExactProviderAcceptanceSupport;

namespace TradeCore.IntegrationTests;

/// <summary>Prepared real-driver tests. No financial tables, extensions or schema are created.</summary>
public sealed class ExactProviderNativeTextAcceptanceTests(ITestOutputHelper output)
{
    public static IEnumerable<object?[]> Values()
    {
        foreach (var type in new[] { "varchar", "bpchar", "name" })
            foreach (var value in new string?[] { "-123456789", "éفارسی🙂", "", null })
                yield return new object?[] { type, value };
    }

    [Theory] [MemberData(nameof(Values))]
    public async Task NativeTextValuesPreserveWireContentAndNulls(string type, string? value)
    {
        var p=Policy(); using var op=ExactProviderFixture.Operation(p);
        await using var c=await Open(); await using var tx=await c.BeginTransactionAsync();
        await using var cmd=new NpgsqlCommand(TextSql(type),c,tx);
        cmd.Parameters.Add(new NpgsqlParameter("v",NpgsqlDbType.Text){Value=(object?)value??DBNull.Value});
        await using var raw=await cmd.ExecuteReaderAsync(); Assert.True(await raw.ReadAsync());
        Assert.Equal(NativeName(type),raw.GetDataTypeName(0));
        using var observed=new ExactTextObservationReader(raw); using var guarded=ExactTextObservationReader.Guard(observed,p);
        var before=op.Budget.Usage;
        if(value is null)
        {
            Assert.True(guarded.IsDBNull(0)); Assert.Equal(before,op.Budget.Usage);
            Assert.Equal(0,observed.LengthCalls); Assert.Equal(0,observed.StreamOpens);
        }
        else
        {
            Assert.False(guarded.IsDBNull(0)); Assert.Equal(value,guarded.GetString(0));
            Assert.Equal(ReadText(before,p,value),op.Budget.Usage);
            Assert.Equal(System.Text.Encoding.UTF8.GetByteCount(value),observed.BytesRead);
            Assert.Equal(1,observed.LengthCalls); Assert.Equal(1,observed.StreamOpens);
        }
        Assert.Equal(0,observed.CharacterScans); Assert.Equal(0,observed.StringDecodes);
        output.WriteLine("Native type={0}; complete logical usage={1}",raw.GetDataTypeName(0),op.Budget.Usage);
    }

    public static IEnumerable<object[]> Boundaries()
    {
        foreach(var type in new[]{"varchar","bpchar","name"})
            foreach(var spare in new[]{-1,0,1}) yield return new object[]{type,spare};
    }
    [Theory] [MemberData(nameof(Boundaries))]
    public async Task NativeTextWireBoundaryReservesBeforePayload(string type,int spare)
    {
        const string text="éفارسی🙂";
        var bytes=System.Text.Encoding.UTF8.GetByteCount(text);var p=Policy(10000);
        using var op=ExactProviderFixture.Operation(p);
        await using var c=await Open();await using var tx=await c.BeginTransactionAsync();
        await using var cmd=new NpgsqlCommand(TextSql(type),c,tx);cmd.Parameters.AddWithValue("v",text);
        await using var raw=await cmd.ExecuteReaderAsync();Assert.True(await raw.ReadAsync());
        using var observed=new ExactTextObservationReader(raw);using var guarded=ExactTextObservationReader.Guard(observed,p);
        op.Budget.ChargeResources(Zero with {InputBytes=p.Profile.Limits.InputBytes-bytes-spare});
        var before=op.Budget.Usage;
        if(spare<0)
        {
            Assert.Throws<CapacityExceededException>(()=>guarded.GetString(0));
            Assert.Equal(Add(before,Fixed(p)),op.Budget.Usage);
            Assert.Equal(0,observed.StreamOpens);Assert.Equal(0,observed.BytesRead);
        }
        else
        {
            Assert.Equal(text,guarded.GetString(0));Assert.Equal(ReadText(before,p,text),op.Budget.Usage);
            Assert.Equal(p.Profile.Limits.InputBytes-spare,op.Budget.Usage.InputBytes);
            Assert.Equal(bytes,observed.BytesRead);
        }
        Assert.Equal(1,observed.LengthCalls);Assert.Equal(0,observed.StringDecodes);Assert.Equal(0,observed.CharacterScans);
        output.WriteLine("Type={0}, remaining-minus-wire={1}, usage={2}",type,spare,op.Budget.Usage);
    }

    [Theory] [InlineData("jsonb")] [InlineData("uuid")] [InlineData("bytea")]
    public async Task NonTextNativeFieldsRejectBeforeWireLengthOrPayload(string type)
    {
        var sql=type switch {
            "jsonb"=>"SELECT '{}'::pg_catalog.jsonb",
            "uuid"=>"SELECT '00000000-0000-0000-0000-000000000001'::pg_catalog.uuid",
            "bytea"=>"SELECT 'abc'::pg_catalog.bytea",_=>throw new ArgumentOutOfRangeException(nameof(type))};
        var p=Policy();using var op=ExactProviderFixture.Operation(p);
        await using var c=await Open();await using var cmd=new NpgsqlCommand(sql,c);
        await using var raw=await cmd.ExecuteReaderAsync();Assert.True(await raw.ReadAsync());
        using var observed=new ExactTextObservationReader(raw);using var guarded=ExactTextObservationReader.Guard(observed,p);
        var before=op.Budget.Usage;Assert.Throws<NotSupportedException>(()=>guarded.GetString(0));
        Assert.Equal(Add(before,Fixed(p)),op.Budget.Usage);
        Assert.Equal(0,observed.LengthCalls);Assert.Equal(0,observed.StreamOpens);Assert.Equal(0,observed.BytesRead);
    }

    [Fact]
    public async Task FixedCharacterPaddingIsServerSemanticsNotProviderTruncation()
    {
        const string value="éیک";var expected=value.PadRight(16);
        var p=Policy();using var op=ExactProviderFixture.Operation(p);
        await using var c=await Open();await using var cmd=new NpgsqlCommand("SELECT @v::pg_catalog.bpchar(16)",c);
        cmd.Parameters.AddWithValue("v",value);await using var raw=await cmd.ExecuteReaderAsync();Assert.True(await raw.ReadAsync());
        using var guarded=ExactTextObservationReader.Guard(raw,p);var before=op.Budget.Usage;
        Assert.Equal(expected,guarded.GetString(0));Assert.Equal(ReadText(before,p,expected),op.Budget.Usage);
    }

    [Fact]
    public async Task TopLevelUnknownLiteralReportsItsResolvedNativeType()
    {
        // PostgreSQL resolves a top-level unknown literal to text. This does NOT
        // claim that the production reader's literal "unknown" branch was reached.
        var p=Policy();using var op=ExactProviderFixture.Operation(p);
        await using var c=await Open();await using var cmd=new NpgsqlCommand("SELECT 'éفارسی🙂'",c);
        await using var raw=await cmd.ExecuteReaderAsync();Assert.True(await raw.ReadAsync());
        Assert.Equal("text",raw.GetDataTypeName(0));using var guarded=ExactTextObservationReader.Guard(raw,p);
        Assert.Equal("éفارسی🙂",guarded.GetString(0));output.WriteLine("Unknown literal resolved to text; native unknown OID remains unverified.");
    }
}

// Explicit separate opt-in filter. Missing extension is a qualification failure,
// never a silent skip or an instruction to install/CREATE anything.
public sealed class ExactProviderOptionalCitextAcceptanceTests
{
    [Fact]
    public async Task ExistingPublicCitextMustQualifyBeforeNativeTransport()
    {
        var p=Policy(10000);using var op=ExactProviderFixture.Operation(p);
        await using var c=await Open();
        await using(var check=new NpgsqlCommand("""
            SELECT EXISTS (SELECT 1 FROM pg_catalog.pg_type t
              JOIN pg_catalog.pg_namespace n ON n.oid=t.typnamespace
              JOIN pg_catalog.pg_depend d ON d.classid='pg_catalog.pg_type'::regclass
                AND d.objid=t.oid AND d.refclassid='pg_catalog.pg_extension'::regclass AND d.deptype='e'
              JOIN pg_catalog.pg_extension e ON e.oid=d.refobjid
              WHERE n.nspname='public' AND t.typname='citext' AND t.typtype='b' AND e.extname='citext'
                AND t.typinput='pg_catalog.textin'::regproc AND t.typoutput='pg_catalog.textout'::regproc
                AND t.typreceive='pg_catalog.textrecv'::regproc AND t.typsend='pg_catalog.textsend'::regproc)
            """,c))
            Assert.True((bool)(await check.ExecuteScalarAsync())!,"Existing public.citext prerequisite absent: do not install it; leave optional branch unverified.");
        foreach(var value in new string?[]{"-123","éفارسی🙂","",null})
        {
            await using var cmd=new NpgsqlCommand("SELECT @v::public.citext",c);
            cmd.Parameters.Add(new NpgsqlParameter("v",NpgsqlDbType.Text){Value=(object?)value??DBNull.Value});
            await using var raw=await cmd.ExecuteReaderAsync();Assert.True(await raw.ReadAsync());
            Assert.Equal("citext",raw.GetDataTypeName(0));using var observed=new ExactTextObservationReader(raw);
            using var guarded=ExactTextObservationReader.Guard(observed,p);var before=op.Budget.Usage;
            if(value is null){Assert.True(guarded.IsDBNull(0));Assert.Equal(before,op.Budget.Usage);}
            else {Assert.Equal(value,guarded.GetString(0));Assert.Equal(ReadText(before,p,value),op.Budget.Usage);}
        }
        // Same installed type, exact and one-byte-short cumulative boundaries.
        op.Dispose();
        foreach(var spare in new[]{0,-1})
        {
            using var boundary=ExactProviderFixture.Operation(p);
            await using var cmd=new NpgsqlCommand("SELECT 'é'::public.citext",c);
            await using var raw=await cmd.ExecuteReaderAsync();Assert.True(await raw.ReadAsync());
            using var observed=new ExactTextObservationReader(raw);using var guarded=ExactTextObservationReader.Guard(observed,p);
            boundary.Budget.ChargeResources(Zero with{InputBytes=p.Profile.Limits.InputBytes-2-spare});
            var before=boundary.Budget.Usage;
            if(spare==0){Assert.Equal("é",guarded.GetString(0));Assert.Equal(ReadText(before,p,"é"),boundary.Budget.Usage);}
            else {Assert.Throws<CapacityExceededException>(()=>guarded.GetString(0));Assert.Equal(Add(before,Fixed(p)),boundary.Budget.Usage);Assert.Equal(0,observed.StreamOpens);}
        }
    }
}
