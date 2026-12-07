using System.Data;
using Npgsql;
using TradeCore.Infrastructure.Persistence.G02;
using Identity = TradeCore.Infrastructure.Persistence.G02.IsolatedPaperTestTargetData.IdentityData;

namespace TradeCore.UnitTests;

public sealed class IsolatedPaperTestTargetDataTests
{
    // Invented positive identity DATA, not a provisioned/authenticated server.
    private static Identity Pins => new("1234567890123456789", 16384, 16400,
        "tradecore_paper_test", "tradecore_financial_test_operator", "tradecore_financial_test_operator",
        "127.0.0.1", 55435, IsolatedPaperTestTargetData.DataDirectory, 180007,
        CanLogin:true, Superuser:false, CreateRole:false, CreateDatabase:false, Replication:false,
        BypassRls:false, Fsync:true, FullPageWrites:true, SynchronousCommit:"on");
    private const string Input = "Host=localhost;Port=55435;Database=tradecore_paper_test;Username=tradecore_financial_test_operator;Password=synthetic-only-secret";
    private static IsolatedPaperTestTargetData Create(string? input = Input, Identity? pins = null,
        string profile = IsolatedPaperTestTargetData.ProfileName, string run = IsolatedPaperTestTargetData.RunTag)
        => IsolatedPaperTestTargetData.CreateData(profile, run, input!, pins ?? Pins);

    [Fact]
    public void CandidatePinsOnlyCreateUnopenedDedicatedConnectionWithNoFallback()
    {
        var target = Create();
        using var connection = target.CreateUnopenedConnectionData();
        Assert.Equal(ConnectionState.Closed, connection.State);
        var settings = new NpgsqlConnectionStringBuilder(connection.ConnectionString);
        Assert.Equal("localhost", settings.Host); Assert.Equal(55435, settings.Port);
        Assert.Equal("tradecore_paper_test", settings.Database);
        Assert.Equal(Pins.SessionUser, settings.Username);
        Assert.False(settings.Pooling); Assert.False(settings.Multiplexing); Assert.False(settings.Enlist);
        Assert.False(settings.IncludeErrorDetail); Assert.False(settings.PersistSecurityInfo);
        Assert.Equal(IsolatedPaperTestTargetData.FixedStartupOptions,settings.Options);
        Assert.Equal("public,pg_temp",settings.SearchPath);
        Assert.DoesNotContain("synthetic-only-secret",target.ToString());
        target.RequireIdentityDataMatch(Pins);
    }

    [Theory]
    [InlineData("tradecore_paper_test_runner")]
    [InlineData("tradecore_financial_test_service")]
    [InlineData("tradecore_financial_test_operator")]
    public void ClosedLoginSetStillRequiresExactPinnedSessionAndCurrentLogin(string login)
    {
        var pins = Pins with { SessionUser = login, CurrentUser = login };
        var input = new NpgsqlConnectionStringBuilder(Input) { Username = login }.ConnectionString;
        var target = Create(input,pins); target.RequireIdentityDataMatch(pins);
        Assert.Throws<InvalidOperationException>(() => target.RequireIdentityDataMatch(pins with { CurrentUser = "tradecore_ledger_owner" }));
    }

    [Theory]
    [InlineData("Host=localhost;Port=5432;Database=tradecore_paper_test;Username=tradecore_financial_test_operator;Password=x")]
    [InlineData("Host=127.0.0.1;Port=55435;Database=tradecore_paper_test;Username=tradecore_financial_test_operator;Password=x")]
    [InlineData("Host=localhost,remote;Port=55435;Database=tradecore_paper_test;Username=tradecore_financial_test_operator;Password=x")]
    [InlineData("Host=remote;Port=55435;Database=tradecore_paper_test;Username=tradecore_financial_test_operator;Password=x")]
    [InlineData("Host=localhost;Port=55436;Database=tradecore_paper_test;Username=tradecore_financial_test_operator;Password=x")]
    [InlineData("Host=localhost;Port=55435;Database=tradecore;Username=tradecore_financial_test_operator;Password=x")]
    [InlineData("Host=localhost;Port=55435;Database=tradecore_paper_test;Username=postgres;Password=x")]
    [InlineData("Host=localhost;Port=55435;Database=tradecore_paper_test;Username=tradecore_financial_test_operator")]
    [InlineData("Host=localhost;Database=tradecore_paper_test;Username=tradecore_financial_test_operator;Password=x")]
    [InlineData("")]
    [InlineData(null)]
    [InlineData("this is not a connection string")]
    public void ExistingOrAmbiguousTargetMissingSecretsAndMalformedConfigurationDeny(string? input)
        => Assert.Throws<InvalidOperationException>(() => Create(input));

    [Theory]
    [InlineData("Options=-c search_path=evil")]
    [InlineData("Pooling=true")]
    [InlineData("Multiplexing=true")]
    [InlineData("Enlist=true")]
    [InlineData("Search Path=tc_finance")]
    [InlineData("Include Error Detail=true")]
    [InlineData("Persist Security Info=true")]
    [InlineData("Passfile=C:/old-passwords")]
    [InlineData("SSL Certificate=C:/old-client.pem")]
    [InlineData("Application Name=approved")]
    [InlineData("Timeout=0")]
    [InlineData("Command Timeout=0")]
    [InlineData("Command Timeout=31")]
    public void AlternateCredentialAndSessionOrResourceOverridesDeny(string suffix)
        => Assert.Throws<InvalidOperationException>(() => Create(Input+";"+suffix));

    [Fact]
    public void DefaultConnectionWrongRunMissingPinsAndOversizedInputNeverFallBack()
    {
        Assert.Throws<InvalidOperationException>(() => Create(profile:"DefaultConnection"));
        Assert.Throws<InvalidOperationException>(() => Create(run:"m06-other"));
        Assert.Throws<InvalidOperationException>(() => IsolatedPaperTestTargetData.CreateData(
            IsolatedPaperTestTargetData.ProfileName,IsolatedPaperTestTargetData.RunTag,Input,null!));
        Assert.Throws<InvalidOperationException>(() => Create(new string('x',4097)));
        var error = Assert.Throws<InvalidOperationException>(() => Create("Host=localhost;Password=synthetic-only-secret;Bogus=synthetic-only-secret"));
        Assert.DoesNotContain("synthetic-only-secret",error.ToString());
        Assert.Null(error.InnerException);
    }

    private static IEnumerable<object[]> IdentityCases()
    {
        yield return ["missing-system",Pins with {SystemIdentifier=""}];
        yield return ["zero-system",Pins with {SystemIdentifier="0"}];
        yield return ["leading-zero-system",Pins with {SystemIdentifier="0123"}];
        yield return ["overflow-system",Pins with {SystemIdentifier="18446744073709551616"}];
        yield return ["zero-database-oid",Pins with {DatabaseOid=0}];
        yield return ["zero-role-oid",Pins with {LoginRoleOid=0}];
        yield return ["foreign-database",Pins with {Database="tradecore"}];
        yield return ["bootstrap",Pins with {SessionUser="tc_p5_m06_01a24d51_bootstrap",CurrentUser="tc_p5_m06_01a24d51_bootstrap"}];
        yield return ["set-role",Pins with {CurrentUser="tradecore_ledger_owner"}];
        yield return ["remote",Pins with {ServerAddress="192.0.2.1"}];
        yield return ["localhost-dns",Pins with {ServerAddress="localhost"}];
        yield return ["numeric-address-alias",Pins with {ServerAddress="2130706433"}];
        yield return ["mapped-address-alias",Pins with {ServerAddress="::ffff:127.0.0.1"}];
        yield return ["old-port",Pins with {ServerPort=5432}];
        yield return ["old-directory",Pins with {ServerDataDirectory="C:/Program Files/PostgreSQL/18/data"}];
        yield return ["relative-directory",Pins with {ServerDataDirectory="data"}];
        yield return ["directory-sibling",Pins with {ServerDataDirectory=IsolatedPaperTestTargetData.DataDirectory+"-old"}];
        yield return ["other-version",Pins with {ServerVersionNumber=170007}];
        yield return ["cannot-login",Pins with {CanLogin=false}];
        yield return ["superuser",Pins with {Superuser=true}];
        yield return ["create-role",Pins with {CreateRole=true}];
        yield return ["create-db",Pins with {CreateDatabase=true}];
        yield return ["replication",Pins with {Replication=true}];
        yield return ["bypass-rls",Pins with {BypassRls=true}];
        yield return ["unsafe-fsync",Pins with {Fsync=false}];
        yield return ["unsafe-full-page",Pins with {FullPageWrites=false}];
        yield return ["async-commit",Pins with {SynchronousCommit="off"}];
    }

    public static IEnumerable<object[]> InvalidIdentityCases() => IdentityCases().Select(row => new[] { row[0] });

    [Theory]
    [MemberData(nameof(InvalidIdentityCases))]
    public void UnsafeOrMissingExpectedAndObservedIdentityDataDeny(string scenario)
    {
        var bad = Assert.IsType<Identity>(IdentityCases().Single(row => (string)row[0] == scenario)[1]);
        Assert.False(string.IsNullOrEmpty(scenario));
        Assert.Throws<InvalidOperationException>(() => Create(pins:bad));
        Assert.Throws<InvalidOperationException>(() => Create().RequireIdentityDataMatch(bad));
    }

    [Fact]
    public void ValidLookingButDifferentSystemDatabaseRoleOrVersionStillDenyAgainstPins()
    {
        var target = Create();
        foreach (var other in new[] { Pins with {SystemIdentifier="1234567890123456790"}, Pins with {DatabaseOid=16385},
            Pins with {LoginRoleOid=16401}, Pins with {ServerVersionNumber=180008}, Pins with {ServerAddress="::1"},
            Pins with {SessionUser="tradecore_financial_test_service",CurrentUser="tradecore_financial_test_service"} })
            Assert.Throws<InvalidOperationException>(() => target.RequireIdentityDataMatch(other));
        Assert.Throws<InvalidOperationException>(() => target.RequireIdentityDataMatch(null!));
    }

    [Fact]
    public void CanonicalDirectoryCaseAndSeparatorsDoNotInventNewIdentity()
    {
        var pins = Pins with {ServerDataDirectory=IsolatedPaperTestTargetData.DataDirectory.ToUpperInvariant().Replace('/','\\')+"\\"};
        Create(pins:pins).RequireIdentityDataMatch(Pins);
    }
}
