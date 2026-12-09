using Npgsql;
using TradeCore.Infrastructure.Persistence;

namespace TradeCore.UnitTests;

public sealed class ApiRuntimeConnectionGuardTests
{
    private static NpgsqlConnection Connection(string database = "synthetic_api", string login = "synthetic_runtime",
        SslMode tls = SslMode.VerifyFull, bool multiplexing = false, bool persist = false) => new(new NpgsqlConnectionStringBuilder
        { Host = "unused.invalid", Database = database, Username = login, SslMode = tls, Multiplexing = multiplexing,
          PersistSecurityInfo = persist, GssEncryptionMode = GssEncryptionMode.Disable,
          Password = "synthetic-not-a-credential" }.ConnectionString);

    [Theory]
    [InlineData(null, "synthetic_runtime")]
    [InlineData("synthetic_api", null)]
    [InlineData("", "synthetic_runtime")]
    [InlineData("synthetic_api", " ")]
    [InlineData("other_database", "synthetic_runtime")]
    [InlineData("synthetic_api", "other_login")]
    [InlineData("synthetic_api", "bad\0login")]
    public void MissingOrMismatchedPinsRejectBeforeConnection(string? database, string? login)
    {
        using var connection = Connection();
        var failure = Assert.Throws<InvalidOperationException>(() => new ApiRuntimeConnectionGuard(database, login).ValidateConfiguration(connection));
        Assert.DoesNotContain("synthetic-not-a-credential", failure.ToString());
        Assert.Equal(System.Data.ConnectionState.Closed, connection.State);
    }

    [Theory]
    [InlineData(SslMode.Disable, false, false)]
    [InlineData(SslMode.Prefer, false, false)]
    [InlineData(SslMode.Require, false, false)]
    [InlineData(SslMode.VerifyCA, false, false)]
    [InlineData(SslMode.VerifyFull, true, false)]
    [InlineData(SslMode.VerifyFull, false, true)]
    public void UnsafeConnectionSettingsRejectBeforeIo(SslMode tls, bool multiplexing, bool persist)
    {
        using var connection = Connection(tls: tls, multiplexing: multiplexing, persist: persist);
        Assert.Throws<InvalidOperationException>(() => new ApiRuntimeConnectionGuard("synthetic_api", "synthetic_runtime").ValidateConfiguration(connection));
        Assert.Equal(System.Data.ConnectionState.Closed, connection.State);
    }

    [Fact]
    public void OversizedMultibytePinRejectsByBytesWithoutOpening()
    {
        using var connection = Connection();
        Assert.Throws<InvalidOperationException>(() => new ApiRuntimeConnectionGuard("synthetic_api", new string('é', 32)).ValidateConfiguration(connection));
    }

    [Fact]
    public void BoundedExactConfigurationAloneDoesNotOpenOrAttestSession()
    {
        using var connection = Connection();
        new ApiRuntimeConnectionGuard("synthetic_api", "synthetic_runtime").ValidateConfiguration(connection);
        Assert.Equal(System.Data.ConnectionState.Closed, connection.State);
    }

    [Fact]
    public void AlternateGssTransportCannotSubstituteForVerifiedTls()
    {
        using var connection = Connection();
        var settings = new NpgsqlConnectionStringBuilder(connection.ConnectionString) { GssEncryptionMode = GssEncryptionMode.Prefer };
        connection.ConnectionString = settings.ConnectionString;
        Assert.Throws<InvalidOperationException>(() => new ApiRuntimeConnectionGuard("synthetic_api", "synthetic_runtime").ValidateConfiguration(connection));
    }

    [Theory]
    [InlineData(false)]
    [InlineData(true)]
    public void InvalidUtf16IdentityCannotBeReplacementEncodedIntoAnotherPin(bool databasePin)
    {
        using var connection = Connection();
        var invalid = new string((char)0xd800, 1);
        var guard = new ApiRuntimeConnectionGuard(databasePin ? invalid : "synthetic_api", databasePin ? "synthetic_runtime" : invalid);
        Assert.Throws<InvalidOperationException>(() => guard.ValidateConfiguration(connection));
        Assert.Equal(System.Data.ConnectionState.Closed, connection.State);
    }
}
