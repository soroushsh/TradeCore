using System.Data;
using System.Text.Json;
using Microsoft.Extensions.Configuration;
using Npgsql;
using TradeCore.Infrastructure.Persistence.G02;

namespace TradeCore.IntegrationTests;

// Explicit opt-in owner-authorized isolated55435 target only. Never consumes
// historical5432/DefaultConnection configuration or changes server/role state.
[Collection("TradeCore isolated M06")]
public sealed class IsolatedPaperTestConnectionPostgresTests
{
    private static (IsolatedPaperTestTargetData.IdentityData Pins,string Connection) Input(string login)
    {
        var path=Environment.GetEnvironmentVariable("TRADECORE_M06_ISOLATED_PINS")
            ?? throw new InvalidOperationException("Explicit isolated M06 pin manifest required.");
        using var document=JsonDocument.Parse(File.ReadAllText(path));var p=document.RootElement;
        if(p.GetProperty("UserSecretsId").GetString()!="tradecore-m06-isolated-01a24d51")throw new InvalidOperationException("Wrong run profile.");
        var config=new ConfigurationBuilder().AddUserSecrets("tradecore-m06-isolated-01a24d51").Build();
        var password=config["TradeCore:Phase5:IsolatedM06:Credentials:"+login] ?? throw new InvalidOperationException("Isolated run credential missing.");
        var identity=new IsolatedPaperTestTargetData.IdentityData(p.GetProperty("systemIdentifier").GetString()!,
            p.GetProperty("databaseOid").GetUInt32(),p.GetProperty("logins").GetProperty(login).GetUInt32(),
            "tradecore_paper_test",login,login,"::1",55435,IsolatedPaperTestTargetData.DataDirectory,180007,
            true,false,false,false,false,false,true,true,"on");
        var cs=new NpgsqlConnectionStringBuilder{Host="localhost",Port=55435,Database="tradecore_paper_test",Username=login,Password=password,Timeout=5,CommandTimeout=5}.ConnectionString;
        return(identity,cs);
    }
    private static IsolatedPaperTestTargetData Target(string login)
    {
        var x=Input(login);return IsolatedPaperTestTargetData.CreateData(IsolatedPaperTestTargetData.ProfileName,IsolatedPaperTestTargetData.RunTag,x.Connection,x.Pins);
    }

    [Theory]
    [InlineData("tradecore_paper_test_runner")]
    [InlineData("tradecore_financial_test_service")]
    [InlineData("tradecore_financial_test_operator")]
    public async Task ActualTlsScramCallerAndSerializableTransactionMatchPinnedOwnedCluster(string login)
    {
        await using var boundary=await IsolatedPaperTestConnection.OpenAsync(Target(login));
        await using var tx=await boundary.BeginSerializableAsync();
        await using var query=new NpgsqlCommand("SELECT session_user::text,current_user::text,system_user,ssl FROM pg_stat_ssl WHERE pid=pg_backend_pid()",boundary.Connection,tx);
        await using(var rows=await query.ExecuteReaderAsync())
        {
            Assert.True(await rows.ReadAsync());Assert.Equal(login,rows.GetString(0));Assert.Equal(login,rows.GetString(1));
            Assert.StartsWith("scram-sha-256:",rows.GetString(2));Assert.True(rows.GetBoolean(3));Assert.False(await rows.ReadAsync());
        }
        Assert.Equal(IsolationLevel.Serializable,tx.IsolationLevel);await tx.RollbackAsync();
    }

    [Theory]
    [InlineData("system")]
    [InlineData("database")]
    [InlineData("role")]
    public async Task WrongPinsRejectAfterActualHandshakeAndDisposeFailedConnection(string fault)
    {
        const string login="tradecore_financial_test_operator";var x=Input(login);
        var wrong=fault switch{"system"=>x.Pins with{SystemIdentifier="1234567890123456789"},"database"=>x.Pins with{DatabaseOid=x.Pins.DatabaseOid+1},_=>x.Pins with{LoginRoleOid=x.Pins.LoginRoleOid+1}};
        await using var observer=await IsolatedPaperTestConnection.OpenAsync(Target(login));
        async Task<long> Count(){await using var query=new NpgsqlCommand("SELECT count(*) FROM pg_stat_activity WHERE usename=session_user AND application_name='TradeCore.Phase5.IsolatedM06'",observer.Connection);return (long)(await query.ExecuteScalarAsync())!;}
        var before=await Count();
        var candidate=IsolatedPaperTestTargetData.CreateData(IsolatedPaperTestTargetData.ProfileName,IsolatedPaperTestTargetData.RunTag,x.Connection,wrong);
        await Assert.ThrowsAsync<InvalidOperationException>(()=>IsolatedPaperTestConnection.OpenAsync(candidate));
        Assert.Equal(before,await Count());
    }

    [Fact]
    public async Task WrongPasswordFailsActualScramWithoutFallback()
    {
        var x=Input("tradecore_financial_test_operator");var settings=new NpgsqlConnectionStringBuilder(x.Connection){Password="deliberately-wrong-synthetic-password"};
        var target=IsolatedPaperTestTargetData.CreateData(IsolatedPaperTestTargetData.ProfileName,IsolatedPaperTestTargetData.RunTag,settings.ConnectionString,x.Pins);
        var error=await Assert.ThrowsAsync<PostgresException>(()=>IsolatedPaperTestConnection.OpenAsync(target));Assert.Equal("28P01",error.SqlState);
    }

    [Theory]
    [InlineData("wrong-client")]
    [InlineData("wrong-root")]
    [InlineData("no-tls")]
    public async Task ServerOrClientRejectsWrongCertificateOrUnencryptedTransport(string fault)
    {
        using var unopened=Target("tradecore_financial_test_operator").CreateUnopenedConnectionData();
        var settings=new NpgsqlConnectionStringBuilder(unopened.ConnectionString);
        if(fault=="wrong-client")
        {settings.SslCertificate=IsolatedPaperTestTargetData.CertificateDirectory+"/tradecore_financial_test_service.crt";settings.SslKey=IsolatedPaperTestTargetData.CertificateDirectory+"/tradecore_financial_test_service.key";}
        else if(fault=="wrong-root")settings.RootCertificate=IsolatedPaperTestTargetData.CertificateDirectory+"/tradecore_financial_test_service.crt";
        else settings.SslMode=SslMode.Disable;
        await using var connection=new NpgsqlConnection(settings.ConnectionString);
        await Assert.ThrowsAnyAsync<NpgsqlException>(()=>connection.OpenAsync());
        Assert.Equal(ConnectionState.Closed,connection.State);
    }

    [Fact]
    public async Task ChangedDurabilityWithinTransactionCannotPassRevalidation()
    {
        await using var boundary=await IsolatedPaperTestConnection.OpenAsync(Target("tradecore_financial_test_operator"));
        await using var tx=await boundary.BeginSerializableAsync();
        await using(var change=new NpgsqlCommand("SET LOCAL synchronous_commit=off",boundary.Connection,tx))await change.ExecuteNonQueryAsync();
        await Assert.ThrowsAsync<InvalidOperationException>(()=>boundary.VerifyAsync(tx));await tx.RollbackAsync();
        await boundary.VerifyAsync(null);
    }

    [Fact]
    public async Task ForeignTransactionAndDisposedBoundaryCannotBeConsumed()
    {
        await using var first=await IsolatedPaperTestConnection.OpenAsync(Target("tradecore_financial_test_operator"));
        await using var second=await IsolatedPaperTestConnection.OpenAsync(Target("tradecore_financial_test_operator"));
        await using(var tx=await second.BeginSerializableAsync())
        {await Assert.ThrowsAsync<InvalidOperationException>(()=>first.VerifyAsync(tx));await tx.RollbackAsync();}
        await first.DisposeAsync();await Assert.ThrowsAsync<InvalidOperationException>(()=>first.VerifyAsync(null));
    }

    [Fact]
    public async Task RuntimeCallerCannotBecomeAnotherLoginThroughSetRole()
    {
        await using var boundary=await IsolatedPaperTestConnection.OpenAsync(Target("tradecore_financial_test_service"));
        await using var tx=await boundary.BeginSerializableAsync();
        await using var query=new NpgsqlCommand("SET ROLE tradecore_financial_test_operator",boundary.Connection,tx);
        var error=await Assert.ThrowsAsync<PostgresException>(()=>query.ExecuteNonQueryAsync());Assert.Equal("42501",error.SqlState);await tx.RollbackAsync();
        await boundary.VerifyAsync(null);
    }

    [Fact]
    public async Task AlreadyCancelledConnectionAttemptProducesNoUsableBoundary()
    {
        using var cancelled=new CancellationTokenSource();cancelled.Cancel();
        await Assert.ThrowsAnyAsync<OperationCanceledException>(()=>IsolatedPaperTestConnection.OpenAsync(Target("tradecore_financial_test_operator"),cancelled.Token));
    }

    [Fact]
    public async Task InheritedLedgerOwnershipIsRejectedEvenWithoutDirectRoleFlags()
    {
        // A separate authenticated bootstrap session grants then revokes one
        // explicit role in this exclusively owned disposable cluster.
        // The negative observation still uses a real operator login handshake.
        _=Input("tradecore_financial_test_operator");
        var secrets=new ConfigurationBuilder().AddUserSecrets("tradecore-m06-isolated-01a24d51").Build();
        var s=new NpgsqlConnectionStringBuilder
        {
            Host="localhost",Port=55435,Database="tradecore_paper_test",Username="tradecore_m06_bootstrap",
            Password=secrets["TradeCore:Phase5:IsolatedM06:Credentials:tradecore_m06_bootstrap"],
            SslMode=SslMode.VerifyFull,RequireAuth="ScramSHA256",GssEncryptionMode=GssEncryptionMode.Disable,
            SslNegotiation=SslNegotiation.Postgres,Pooling=false,Multiplexing=false,Enlist=false,
            RootCertificate=IsolatedPaperTestTargetData.CertificateDirectory+"/ca.crt",
            SslCertificate=IsolatedPaperTestTargetData.CertificateDirectory+"/tradecore_m06_bootstrap.crt",
            SslKey=IsolatedPaperTestTargetData.CertificateDirectory+"/tradecore_m06_bootstrap.key",
            Options=IsolatedPaperTestTargetData.FixedStartupOptions,SearchPath="public,pg_temp",Timeout=5,CommandTimeout=5
        };
        await using var bootstrap=new NpgsqlConnection(s.ConnectionString);await bootstrap.OpenAsync();
        await using(var proof=new NpgsqlCommand("""
            SELECT (SELECT system_identifier::text FROM pg_control_system())=@system
              AND current_setting('data_directory')=@directory AND inet_server_port()=55435
              AND current_database()='tradecore_paper_test' AND session_user='tradecore_m06_bootstrap'
              AND current_user=session_user AND current_setting('server_version_num')='180007'
              AND (SELECT datdba=(SELECT oid FROM pg_roles WHERE rolname=session_user)
                FROM pg_database WHERE datname=current_database())
              AND (SELECT ssl FROM pg_stat_ssl WHERE pid=pg_backend_pid())
            """,bootstrap))
        {
            proof.Parameters.AddWithValue("system",Input("tradecore_financial_test_operator").Pins.SystemIdentifier);
            proof.Parameters.AddWithValue("directory",IsolatedPaperTestTargetData.DataDirectory);
            Assert.True((bool)(await proof.ExecuteScalarAsync())!);
        }
        bool created;
        await using(var state=new NpgsqlCommand("""
            SELECT EXISTS(SELECT 1 FROM pg_roles WHERE rolname='tradecore_paper_ledger_owner'),
              NOT EXISTS(SELECT 1 FROM pg_roles WHERE rolname='tradecore_paper_ledger_owner'
                AND (rolcanlogin OR rolsuper OR rolcreatedb OR rolcreaterole OR rolreplication OR rolbypassrls)),
              NOT EXISTS(SELECT 1 FROM pg_roles WHERE rolname='tradecore_paper_ledger_owner'
                AND pg_has_role('tradecore_financial_test_operator',oid,'MEMBER'))
            """,bootstrap))
        {
            await using var rows=await state.ExecuteReaderAsync();Assert.True(await rows.ReadAsync());
            created=!rows.GetBoolean(0);Assert.True(rows.GetBoolean(1));Assert.True(rows.GetBoolean(2));
        }
        if(created)
        {await using var create=new NpgsqlCommand("CREATE ROLE tradecore_paper_ledger_owner NOLOGIN",bootstrap);await create.ExecuteNonQueryAsync();}
        try
        {
        await using(var setup=new NpgsqlCommand("GRANT tradecore_paper_ledger_owner TO tradecore_financial_test_operator",bootstrap))
            await setup.ExecuteNonQueryAsync();
            await Assert.ThrowsAsync<InvalidOperationException>(async()=>
            {
                await using var rejected=await IsolatedPaperTestConnection.OpenAsync(Target("tradecore_financial_test_operator"));
            });
        }
        finally
        {
            await using var cleanup=new NpgsqlCommand("REVOKE tradecore_paper_ledger_owner FROM tradecore_financial_test_operator"+
                (created?"; DROP ROLE tradecore_paper_ledger_owner":""),bootstrap);
            await cleanup.ExecuteNonQueryAsync();
        }
        await using var restored=await IsolatedPaperTestConnection.OpenAsync(Target("tradecore_financial_test_operator"));
        await using(var absent=new NpgsqlCommand("SELECT count(*) FROM pg_roles WHERE rolname='tradecore_paper_ledger_owner'",bootstrap))
            Assert.Equal(created?0L:1L,(long)(await absent.ExecuteScalarAsync())!);
    }
}
