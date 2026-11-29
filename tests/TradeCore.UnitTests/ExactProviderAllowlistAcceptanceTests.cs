using System.Text;
using TradeCore.Application.FinancialArithmetic.Capacity;
using TradeCore.Infrastructure.Persistence.ExactNumerics;
using TradeCore.ProviderTests;

namespace TradeCore.UnitTests;

/// <summary>Offline branch coverage only. Synthetic type names do not prove native OID support.</summary>
public sealed class ExactProviderAllowlistAcceptanceTests
{
    [Theory]
    [InlineData("varchar",-1)] [InlineData("varchar",0)]
    [InlineData("bpchar",-1)] [InlineData("bpchar",0)]
    [InlineData("citext",-1)] [InlineData("citext",0)]
    [InlineData("unknown",-1)] [InlineData("unknown",0)]
    public void NonDefaultTextNamesUseSamePrepaidBoundary(string type,int spare)
    {
        // Retain room for profile metadata; exercise the tiny REMAINING quota by
        // charging the arena, not by making an invalid two-byte profile.
        var limits=ExactProviderFixture.Policy().Profile.Limits with {InputBytes=10000};
        var p=new ExactNumericPolicy(new CapacityProfile("provider-allowlist-preparation",41,256,
            "offline-only","Synthetic type names are not native driver evidence.",limits),4);
        using var op=ExactProviderFixture.Operation(p);
        op.Budget.ChargeResources(new(0,0,0,0,0,0,limits.InputBytes-2-spare,0));
        using var observed=new ExactTextObservationReader(Encoding.UTF8.GetBytes("é")){TypeName=type};
        using var guarded=ExactTextObservationReader.Guard(observed,p);var before=op.Budget.Usage;
        var metadata=before with{Operations=before.Operations+1,
            EstimatedBytes=before.EstimatedBytes+512*limits.AllocationSafetyFactor,
            WorkUnits=before.WorkUnits+512*limits.WorkSafetyFactor};
        if(spare<0)
        {
            Assert.Throws<CapacityExceededException>(()=>guarded.GetString(0));
            Assert.Equal(metadata,op.Budget.Usage);Assert.Equal(0,observed.StreamOpens);Assert.Equal(0,observed.BytesRead);
        }
        else
        {
            Assert.Equal("é",guarded.GetString(0));
            Assert.Equal(metadata with {Operations=metadata.Operations+1,
                EstimatedBytes=metadata.EstimatedBytes+(65536+64)*limits.AllocationSafetyFactor,
                WorkUnits=metadata.WorkUnits+(65536+64)*limits.WorkSafetyFactor,InputBytes=metadata.InputBytes+2},op.Budget.Usage);
            Assert.Equal(1,observed.StreamOpens);Assert.Equal(2,observed.BytesRead);
        }
        Assert.Equal(1,observed.LengthCalls);Assert.Equal(0,observed.CharacterScans);Assert.Equal(0,observed.StringDecodes);
    }
}
