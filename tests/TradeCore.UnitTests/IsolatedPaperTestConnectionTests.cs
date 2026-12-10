using System.Text.Json;
using TradeCore.Infrastructure.Persistence.G02;

namespace TradeCore.UnitTests;

public sealed class IsolatedPaperTestConnectionTests
{
    private static Dictionary<string,object> Projection()=>new()
    {
        ["systemIdentifier"]="1234567890123456789",["databaseOid"]=16384,["roleOid"]=16400,["database"]="tradecore_paper_test",
        ["sessionUser"]="tradecore_financial_test_operator",["currentUser"]="tradecore_financial_test_operator",
        ["address"]="::1",["port"]=55435,["dataDirectory"]=IsolatedPaperTestTargetData.DataDirectory,["version"]=180007,
        ["canLogin"]=true,["superuser"]=false,["createRole"]=false,["createDatabase"]=false,["replication"]=false,["bypassRls"]=false,
        ["fsync"]=true,["fullPageWrites"]=true,["synchronousCommit"]="on",["ownsDatabase"]=false,["unsafeMembership"]=false,
        ["unsafeSchemaAuthority"]=false,["tls"]=true
    };

    [Fact]
    public void SyntheticProjectionRemainsUntrustedIdentityDataRatherThanConnectedCapability()
    {
        var identity=IsolatedPaperTestConnection.ReadIdentityData(JsonSerializer.Serialize(Projection()));
        Assert.Equal(55435,identity.ServerPort);Assert.Equal("::1",identity.ServerAddress);
        Assert.Equal("tradecore_financial_test_operator",identity.SessionUser);
        Assert.Empty(typeof(IsolatedPaperTestConnection).GetConstructors());
    }

    [Theory]
    [InlineData("tls",false)]
    [InlineData("ownsDatabase",true)]
    [InlineData("unsafeMembership",true)]
    [InlineData("unsafeSchemaAuthority",true)]
    public void UnsafeObservedTransportOrInheritedPrivilegeCannotBecomeIdentityData(string field,bool value)
    {
        var projection=Projection();projection[field]=value;
        Assert.Throws<InvalidOperationException>(()=>IsolatedPaperTestConnection.ReadIdentityData(JsonSerializer.Serialize(projection)));
    }

    [Theory]
    [InlineData(0)]
    [InlineData(1)]
    [InlineData(8193)]
    public void ProjectionCharacterBoundaryRejectsBeforeJsonParsing(int size)
        =>Assert.Throws<InvalidOperationException>(()=>IsolatedPaperTestConnection.ReadIdentityData(new string(' ',size)));

    [Fact]
    public void ServerProjectionUsesBareHostRatherThanInetNetworkMaskText()
    {
        Assert.Contains("'address',host(inet_server_addr())",IsolatedPaperTestConnection.IdentitySql);
        Assert.DoesNotContain("inet_server_addr()::text",IsolatedPaperTestConnection.IdentitySql);
    }

    [Fact]
    public async Task NullTargetCannotOpenAConnection()
        =>await Assert.ThrowsAsync<ArgumentNullException>(()=>IsolatedPaperTestConnection.OpenAsync(null!));
}
