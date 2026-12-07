using System.Data;
using Npgsql;
using TradeCore.Infrastructure.Persistence.G02;

namespace TradeCore.UnitTests;

// Representation-only fixtures. Never opens a connection or claims server auth.
public sealed class IsolatedPaperTestAuthenticationPolicyTests
{
    private static NpgsqlConnection Make(string login, string suffix = "")
    {
        var pins = new IsolatedPaperTestTargetData.IdentityData("1234567890123456789",16384,16400,
            "tradecore_paper_test",login,login,"127.0.0.1",55435,IsolatedPaperTestTargetData.DataDirectory,180007,
            CanLogin:true,Superuser:false,CreateRole:false,CreateDatabase:false,Replication:false,BypassRls:false,
            Fsync:true,FullPageWrites:true,SynchronousCommit:"on");
        var input = new NpgsqlConnectionStringBuilder { Host="localhost",Port=55435,Database="tradecore_paper_test",
            Username=login,Password="synthetic-test-password" }.ConnectionString;
        return IsolatedPaperTestTargetData.CreateData(IsolatedPaperTestTargetData.ProfileName,
            IsolatedPaperTestTargetData.RunTag,input+suffix,pins).CreateUnopenedConnectionData();
    }

    [Theory]
    [InlineData("tradecore_paper_test_runner")]
    [InlineData("tradecore_financial_test_service")]
    [InlineData("tradecore_financial_test_operator")]
    public void ExplicitPasswordDoesNotPermitTrustPlaintextMd5GssOrSspiFallback(string login)
    {
        using var connection = Make(login);
        Assert.Equal(ConnectionState.Closed,connection.State);
        var settings = new NpgsqlConnectionStringBuilder(connection.ConnectionString);
        // The public API takes a closed method-list string; the parsed flags
        // type is internal to Npgsql. Exact singleton excludes all alternatives.
        Assert.Equal("ScramSHA256",settings.RequireAuth);
    }

    [Theory]
    [InlineData("tradecore_paper_test_runner")]
    [InlineData("tradecore_financial_test_service")]
    [InlineData("tradecore_financial_test_operator")]
    public void UnopenedProfileCannotNegotiateGssEncryptionUsingAmbientCredentials(string login)
    {
        using var connection = Make(login);
        Assert.Equal(ConnectionState.Closed,connection.State);
        var settings = new NpgsqlConnectionStringBuilder(connection.ConnectionString);
        Assert.Equal(GssEncryptionMode.Disable,settings.GssEncryptionMode);
        Assert.False(settings.Enlist); Assert.False(settings.Multiplexing); Assert.False(settings.Pooling);
    }

    [Theory]
    [InlineData(";Require Auth=None")]
    [InlineData(";Require Auth=All")]
    [InlineData(";GSS Encryption Mode=Prefer")]
    [InlineData(";GSS Encryption Mode=Require")]
    public void CallerCannotRelaxClientAuthenticationPolicy(string suffix)
    {
        var error = Assert.Throws<InvalidOperationException>(() => Make("tradecore_financial_test_operator",suffix));
        Assert.DoesNotContain("synthetic-test-password",error.ToString());
    }

    [Fact]
    public void UnopenedSettingsExplicitlySuppressAmbientPgOptions()
    {
        using var connection = Make("tradecore_financial_test_operator");
        Assert.Equal(ConnectionState.Closed,connection.State);
        var settings = new NpgsqlConnectionStringBuilder(connection.ConnectionString);
        // Npgsql10 startup selects Settings.Options ?? environment PGOPTIONS.
        // A closed nonempty value survives connection-string round-tripping.
        Assert.Equal("-c search_path=public,pg_temp",settings.Options);
        Assert.Equal("public,pg_temp",settings.SearchPath);
    }

    [Theory]
    [InlineData("tradecore_paper_test_runner")]
    [InlineData("tradecore_financial_test_service")]
    [InlineData("tradecore_financial_test_operator")]
    public void ProposedVerifyFullTlsPinsDedicatedRunArtifactsWithoutReadingFiles(string login)
    {
        using var connection = Make(login);
        var settings = new NpgsqlConnectionStringBuilder(connection.ConnectionString);
        const string certificates = "C:/Users/Tarahan/Documents/Codex/2026-12-07/tradecore-pg-m06-01a24d51/certificates";
        Assert.Equal(SslMode.VerifyFull,settings.SslMode);
        Assert.Equal(SslNegotiation.Postgres,settings.SslNegotiation);
        Assert.Equal(certificates+"/ca.crt",settings.RootCertificate);
        Assert.Equal(certificates+"/"+login+".crt",settings.SslCertificate);
        Assert.Equal(certificates+"/"+login+".key",settings.SslKey);
        Assert.Equal(ConnectionState.Closed,connection.State);
    }
}
