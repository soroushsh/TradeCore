using System.Text;
using System.Reflection;
using Npgsql.PostgresTypes;
using TradeCore.Application.FinancialArithmetic.Capacity;
using TradeCore.Infrastructure.Persistence.ExactNumerics;
using TradeCore.ProviderTests;

namespace TradeCore.UnitTests;

/// <summary>Synthetic metadata controls; native qualification requires separately authorized SELECT tests.</summary>
public sealed class ExactProviderTypmodTests
{
    [Theory]
    [InlineData("character(16)", "éیک             ")]
    [InlineData("character varying(16)", "éیک")]
    public void ObservedNativeMetadataUsesPrepaidWireBoundary(string type, string value)
    {
        var p=ExactProviderFixture.Policy(); using var op=ExactProviderFixture.Operation(p);
        using var observed=new ExactTextObservationReader(Encoding.UTF8.GetBytes(value)){TypeName=type};
        using var guarded=ExactTextObservationReader.Guard(observed,p); var before=op.Budget.Usage;
        Assert.Equal(value,guarded.GetString(0));
        var bytes=Encoding.UTF8.GetByteCount(value); var limits=p.Profile.Limits;
        Assert.Equal(before with {Operations=before.Operations+2,
            EstimatedBytes=before.EstimatedBytes+(512+65536+32L*bytes)*limits.AllocationSafetyFactor,
            WorkUnits=before.WorkUnits+(512+65536+32L*bytes)*limits.WorkSafetyFactor,
            InputBytes=before.InputBytes+bytes},op.Budget.Usage);
        Assert.Equal(1,observed.MetadataCalls); Assert.Equal(1,observed.LengthCalls);
        Assert.Equal(1,observed.StreamOpens); Assert.Equal(bytes,observed.BytesRead);
        Assert.Equal(0,observed.CharacterScans); Assert.Equal(0,observed.StringDecodes);
    }

    public static IEnumerable<object[]> Accepted()
    {
        foreach(var type in new[]{"text","character","character varying","varchar","bpchar","name","citext","public.citext","unknown",
            "character(1)","character(2)","character(10485759)","character(10485760)",
            "character varying(1)","character varying(2)","character varying(10485759)","character varying(10485760)"})
            foreach(var value in new[]{"", "éفارسی🙂"}) yield return [type,value];
    }
    [Theory] [MemberData(nameof(Accepted))]
    public void AllowedGrammarPreservesPayloadAndFullAccounting(string type,string value)
        => ObservedNativeMetadataUsesPrepaidWireBoundary(type,value);

    public static IEnumerable<object[]> Rejected()
    {
        foreach(var type in new[]{"character()","character(","character)","character((16))","character(16))",
            "character(0)","character(-1)","character(+1)","character(01)","character( 1)","character(1 )",
            "character(1.0)","character(1e1)","character(۱)","character(١)","character(1,2)","character(10485761)",
            "character(99999999)","character(2147483647)","character(4294967296)","character(16) ","character(16)[]",
            "character(16)[1]","character(16).domain","character(16);","character(16)\0","CHARACTER(16)",
            "character (16)","character\tvarying(16)","character varying()","character varying(0)",
            "character varying(10485761)","character varying((16))","character varying(16) trailing",
            "character varying(00000001)","varchar(16)","bpchar(16)","char(16)","text(16)","name(16)",
            "citext(16)","public.citext(16)","other.citext","public.citext[]","unknown(16)","numeric(16)","numeric(16,2)","public.character(16)",
            "pg_catalog.character(16)","\"character\"(16)","my_character(16)","character_domain(16)",
            "character[]","character varying[]","character varying(16)[]","","character(\ud800)"}) yield return [type];
    }
    [Theory] [MemberData(nameof(Rejected))]
    public void InvalidGrammarStopsBeforeLengthAndPayload(string type)
    {
        var p=ExactProviderFixture.Policy();using var op=ExactProviderFixture.Operation(p);
        using var observed=new ExactTextObservationReader([0xff]){TypeName=type};
        using var guarded=ExactTextObservationReader.Guard(observed,p);var before=op.Budget.Usage;
        Assert.Throws<NotSupportedException>(()=>guarded.GetString(0));
        AssertMetadataOnly(before,op,p);Assert.Equal(1,observed.MetadataCalls);
        Assert.Equal(0,observed.LengthCalls);Assert.Equal(0,observed.StreamOpens);Assert.Equal(0,observed.BytesRead);
        Assert.Equal(0,observed.CharacterScans);Assert.Equal(0,observed.StringDecodes);
    }

    [Theory] [InlineData("character(")] [InlineData("character varying(")]
    public void ExcessivelyLongMetadataHasConstantBoundedRejection(string prefix)
        => InvalidGrammarStopsBeforeLengthAndPayload(prefix+new string('9',1000000)+")");

    [Theory] [InlineData("character(16)",-1)] [InlineData("character(16)",0)] [InlineData("character(16)",1)]
    [InlineData("character varying(16)",-1)] [InlineData("character varying(16)",0)] [InlineData("character varying(16)",1)]
    [InlineData("public.citext",-1)] [InlineData("public.citext",0)] [InlineData("public.citext",1)]
    public void RemainingWireBytesNotCharacterCountDetermineAdmission(string type,int spare)
    {
        const string text="éیک             ";var bytes=Encoding.UTF8.GetByteCount(text);
        var p=ExactProviderFixture.Policy();using var op=ExactProviderFixture.Operation(p);
        op.Budget.ChargeResources(new(0,0,0,0,0,0,p.Profile.Limits.InputBytes-bytes-spare,0));
        using var observed=new ExactTextObservationReader(Encoding.UTF8.GetBytes(text)){TypeName=type};
        using var guarded=ExactTextObservationReader.Guard(observed,p);var before=op.Budget.Usage;
        if(spare<0){Assert.Throws<CapacityExceededException>(()=>guarded.GetString(0));AssertMetadataOnly(before,op,p);Assert.Equal(0,observed.StreamOpens);}
        else {Assert.Equal(text,guarded.GetString(0));Assert.Equal(ReadCost(before,p,bytes),op.Budget.Usage);Assert.Equal(bytes,observed.BytesRead);}
        Assert.Equal(1,observed.LengthCalls);Assert.Equal(0,observed.CharacterScans);Assert.Equal(0,observed.StringDecodes);
    }

    [Theory] [InlineData("allocation")] [InlineData("work")] [InlineData("steps")]
    public void ExhaustedMetadataBudgetRejectsBeforeEvenTypeLookup(string resource)
    {
        var p=ExactProviderFixture.Policy();using var op=ExactProviderFixture.Operation(p);var l=p.Profile.Limits;
        var usage=op.Budget.Usage;
        op.Budget.ChargeResources(new(0,0,resource=="steps"?l.AllocationSteps-usage.Operations:0,0,
            resource=="allocation"?l.EstimatedBytes-usage.EstimatedBytes:0,
            resource=="work"?l.WorkUnits-usage.WorkUnits:0,0,0));
        using var observed=new ExactTextObservationReader([]){TypeName="character("+new string('9',1000000)+")"};
        using var guarded=ExactTextObservationReader.Guard(observed,p);var before=op.Budget.Usage;
        Assert.Throws<CapacityExceededException>(()=>guarded.GetString(0));Assert.Equal(before,op.Budget.Usage);
        Assert.Equal(0,observed.MetadataCalls);Assert.Equal(0,observed.LengthCalls);Assert.Equal(0,observed.StreamOpens);
    }

    [Theory] [InlineData("allocation")] [InlineData("work")] [InlineData("steps")]
    public void CodecReservationFailurePublishesOnlyMetadataCost(string resource)
    {
        var p=ExactProviderFixture.Policy();using var op=ExactProviderFixture.Operation(p);var l=p.Profile.Limits;
        var usage=op.Budget.Usage;
        op.Budget.ChargeResources(new(0,0,resource=="steps"?l.AllocationSteps-usage.Operations-1:0,0,
            resource=="allocation"?l.EstimatedBytes-usage.EstimatedBytes-512*l.AllocationSafetyFactor:0,
            resource=="work"?l.WorkUnits-usage.WorkUnits-512*l.WorkSafetyFactor:0,0,0));
        using var observed=new ExactTextObservationReader([0x61]){TypeName="character(16)"};
        using var guarded=ExactTextObservationReader.Guard(observed,p);var before=op.Budget.Usage;
        Assert.Throws<CapacityExceededException>(()=>guarded.GetString(0));AssertMetadataOnly(before,op,p);
        Assert.Equal(1,observed.LengthCalls);Assert.Equal(0,observed.StreamOpens);Assert.Equal(0,observed.BytesRead);
    }

    [Theory] [InlineData("character(16)")] [InlineData("character varying(16)")]
    public void MalformedUtf8StillRejectsAfterCompletePrepayment(string type)
    {
        var p=ExactProviderFixture.Policy();using var op=ExactProviderFixture.Operation(p);
        using var observed=new ExactTextObservationReader([0xc3,0x28]){TypeName=type};
        using var guarded=ExactTextObservationReader.Guard(observed,p);var before=op.Budget.Usage;
        Assert.Throws<FormatException>(()=>guarded.GetString(0));Assert.Equal(ReadCost(before,p,2),op.Budget.Usage);
        Assert.Equal(2,observed.BytesRead);Assert.Equal(1,observed.StreamOpens);
    }

    [Theory] [InlineData("bpchar",1042U,1,"character")]
    [InlineData("bpchar",1042U,16,"character(16)")]
    [InlineData("varchar",1043U,1,"character varying(1)")]
    [InlineData("varchar",1043U,16,"character varying(16)")]
    [InlineData("varchar",1043U,10485760,"character varying(10485760)")]
    public void PinnedNpgsqlMetadataFormatsCanonicalNamesOffline(string name,uint oid,int length,string expected)
    {
        // Installed driver metadata only: no connection, catalog lookup or invented alias facet.
        var type=(PostgresBaseType)Activator.CreateInstance(typeof(PostgresBaseType),BindingFlags.Instance|BindingFlags.NonPublic,
            null,["pg_catalog",name,oid],null)!;
        var method=typeof(PostgresType).GetMethod("GetDisplayNameWithFacets",BindingFlags.Instance|BindingFlags.Public|BindingFlags.NonPublic)!;
        Assert.Equal(expected,(string)method.Invoke(type,[length+4])!);
    }

    private static ResourceRequirements ReadCost(ResourceRequirements before,ExactNumericPolicy p,int bytes)
        => before with {Operations=before.Operations+2,
            EstimatedBytes=before.EstimatedBytes+(512+65536+32L*bytes)*p.Profile.Limits.AllocationSafetyFactor,
            WorkUnits=before.WorkUnits+(512+65536+32L*bytes)*p.Profile.Limits.WorkSafetyFactor,InputBytes=before.InputBytes+bytes};
    private static void AssertMetadataOnly(ResourceRequirements before,ExactProviderOperation op,ExactNumericPolicy p)
        => Assert.Equal(before with {Operations=before.Operations+1,
            EstimatedBytes=before.EstimatedBytes+512*p.Profile.Limits.AllocationSafetyFactor,
            WorkUnits=before.WorkUnits+512*p.Profile.Limits.WorkSafetyFactor},op.Budget.Usage);
}
