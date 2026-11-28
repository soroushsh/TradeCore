using System.Numerics;
using System.Text;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Storage;
using Npgsql;
using NpgsqlTypes;
using Npgsql.EntityFrameworkCore.PostgreSQL.Storage.Internal.Mapping;
using TradeCore.Application.FinancialArithmetic.Capacity;
using TradeCore.Infrastructure.Persistence.ExactNumerics;
using TradeCore.ProviderTests;
using Xunit.Abstractions;

namespace TradeCore.IntegrationTests;

#pragma warning disable EF1001 // Actual inherited mapping surface of the pinned Npgsql version.
#pragma warning disable EF1003 // Only fixed tokens and the mapping-generated NULL constant, never external SQL.
public sealed class ExactProviderTextNullPostgresTests(ITestOutputHelper output)
{
    private static ExactNumericPolicy Policy(long input=2000)
    {
        var limits=ExactProviderFixture.Policy().Profile.Limits with{InputBytes=input};
        return new(new CapacityProfile("stage3a21-pg",21,256,"test-only","Restricted read-only SELECTs; no production profile.",limits),4);
    }
    private static ExactProbeContext Context(NpgsqlConnection c,ExactNumericPolicy p)
        => new(new DbContextOptionsBuilder().UseNpgsql(c).Options,p);
    private async Task Verify(NpgsqlConnection c,NpgsqlTransaction tx)
    {
        await using var cmd=new NpgsqlCommand("SELECT current_database(),session_user,current_user,current_schema(),current_setting('transaction_read_only'),current_setting('client_encoding')",c,tx);
        await using var r=await cmd.ExecuteReaderAsync();Assert.True(await r.ReadAsync());
        Assert.Equal("tradecore_paper_test",r.GetString(0));Assert.Equal("tradecore_paper_test_runner",r.GetString(1));Assert.Equal(r.GetString(1),r.GetString(2));
        Assert.Equal("public",r.GetString(3));Assert.Equal("on",r.GetString(4));Assert.Equal("UTF8",r.GetString(5));
        output.WriteLine("Verified dedicated restricted runner, public, read-only=on, UTF8.");
    }
    [Theory] [InlineData("")] [InlineData("123456789")] [InlineData("éفارسی🙂")]
    [InlineData("-0.0000000000000000000000000000000000000000000000000000000000000000001")]
    public async Task ActualEfTextTransportPreservesUtf8AndExactNumericEvidence(string text)
    {
        var p=Policy(10000);using var op=ExactProviderFixture.Operation(p);
        await using var c=await PaperTestConnection.OpenVerifiedAsync(PaperTestConnection.CreateConfiguration());await using var tx=await c.BeginTransactionAsync();await Verify(c,tx);
        await using var db=Context(c,p);await db.Database.UseTransactionAsync(tx);
        var q=db.Database.SqlQueryRaw<string>("SELECT {0}::text AS \"Value\"",new NpgsqlParameter<string>("v",text){NpgsqlDbType=NpgsqlDbType.Text});
        Assert.Equal(text,await q.SingleAsync());
        // Input includes SQL, parameter and result. It must include both encoded values.
        Assert.True(op.Budget.Usage.InputBytes>=2L*Encoding.UTF8.GetByteCount(text));
    }
    [Theory] [InlineData(-1)] [InlineData(0)] [InlineData(1)]
    public async Task RealNpgsqlMetadataPreflightEnforcesCumulativeByteBoundaries(int offset)
    {
        const string text="éفارسی🙂";var bytes=Encoding.UTF8.GetByteCount(text);var p=Policy();using var op=ExactProviderFixture.Operation(p);
        await using var c=await PaperTestConnection.OpenVerifiedAsync(PaperTestConnection.CreateConfiguration());await using var tx=await c.BeginTransactionAsync();await Verify(c,tx);
        await using var cmd=new NpgsqlCommand("SELECT @v::text",c,tx);cmd.Parameters.AddWithValue("v",text);
        await using var raw=await cmd.ExecuteReaderAsync();Assert.True(await raw.ReadAsync());
        using var observed=new ExactTextObservationReader(raw);using var guarded=ExactTextObservationReader.Guard(observed,p);
        op.Budget.ChargeResources(new(0,0,0,0,0,0,p.Profile.Limits.InputBytes-bytes+offset,0));
        if(offset>0){Assert.Throws<CapacityExceededException>(()=>guarded.GetString(0));Assert.Equal(0,observed.StreamOpens);Assert.Equal(0,observed.BytesRead);}
        else{Assert.Equal(text,guarded.GetString(0));Assert.Equal(bytes,observed.BytesRead);Assert.Equal(p.Profile.Limits.InputBytes+offset,op.Budget.Usage.InputBytes);}
        Assert.Equal(0,observed.CharacterScans);Assert.Equal(0,observed.StringDecodes);Assert.Equal(1,observed.LengthCalls);
    }
    [Theory] [InlineData("9")] [InlineData("🙂")]
    public async Task OriginalLargeTextCounterexampleRejectsBeforeAnyPayloadDecode(string scalar)
    {
        var p=Policy();using var op=ExactProviderFixture.Operation(p);
        await using var c=await PaperTestConnection.OpenVerifiedAsync(PaperTestConnection.CreateConfiguration());await using var tx=await c.BeginTransactionAsync();await Verify(c,tx);
        await using(var cmd=new NpgsqlCommand("SELECT repeat(@v,2000000)",c,tx))
        {
            cmd.Parameters.AddWithValue("v",scalar);await using var raw=await cmd.ExecuteReaderAsync();Assert.True(await raw.ReadAsync());
            using var observed=new ExactTextObservationReader(raw);using var guarded=ExactTextObservationReader.Guard(observed,p);
            var before=op.Budget.Usage;Assert.Throws<CapacityExceededException>(()=>guarded.GetString(0));
            Assert.Equal(0,observed.CharacterScans);Assert.Equal(0,observed.StringDecodes);Assert.Equal(0,observed.StreamOpens);Assert.Equal(0,observed.BytesRead);
            Assert.Equal(before.InputBytes,op.Budget.Usage.InputBytes);Assert.True(op.Budget.Usage.WorkUnits>before.WorkUnits);
            output.WriteLine("Payload bytes={0}; GetChars/GetString/stream/read=0; metadata preflight work={1}.",2000000L*Encoding.UTF8.GetByteCount(scalar),op.Budget.Usage.WorkUnits-before.WorkUnits);
        }
        await using var db=Context(c,p);await db.Database.UseTransactionAsync(tx);
        await Assert.ThrowsAsync<CapacityExceededException>(()=>db.Database.SqlQueryRaw<string>("SELECT repeat({0}::text,2000000) AS \"Value\"",new NpgsqlParameter<string>("v",scalar){NpgsqlDbType=NpgsqlDbType.Text}).SingleAsync());
    }
    [Theory] [InlineData("model")] [InlineData("provider")] [InlineData("embedded-model")] [InlineData("embedded-provider")]
    public async Task EveryScalarNullLiteralOverloadHasFourByteChargeAndSqlNullSemantics(string path)
    {
        var p=Policy();using var op=ExactProviderFixture.Operation(p);
        await using var c=await PaperTestConnection.OpenVerifiedAsync(PaperTestConnection.CreateConfiguration());await using var tx=await c.BeginTransactionAsync();await Verify(c,tx);
        await using var db=Context(c,p);await db.Database.UseTransactionAsync(tx);
        var m=db.Model.FindEntityType(typeof(ExactProbeRow))!.FindProperty("Money")!.GetRelationalTypeMapping();var before=op.Budget.Usage.OutputBytes;
        var literal=path switch{"model"=>m.GenerateSqlLiteral(null),"provider"=>m.GenerateProviderValueSqlLiteral(null),
            "embedded-model"=>((NpgsqlTypeMapping)m).GenerateEmbeddedSqlLiteral(null),_=>((NpgsqlTypeMapping)m).GenerateEmbeddedProviderValueSqlLiteral(null)};
        Assert.Equal("NULL",literal);Assert.Equal(before+4,op.Budget.Usage.OutputBytes);
        Assert.Null(await db.Database.SqlQueryRaw<BigInteger?>("SELECT "+literal+"::numeric AS \"Value\"").SingleAsync());
    }
}
#pragma warning restore EF1003
#pragma warning restore EF1001
