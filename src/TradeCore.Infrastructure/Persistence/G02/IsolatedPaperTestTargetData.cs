using System.Globalization;
using System.Net;
using Npgsql;

namespace TradeCore.Infrastructure.Persistence.G02;

/// <summary>Untrusted configuration/identity DATA for the proposed isolated run.
/// No value here is approval, authenticated server identity or permission to
/// connect. No discovery, connection opening, query, filesystem access or fallback.
/// Existing read-only5432 and A3 boundaries remain unchanged.</summary>
internal sealed class IsolatedPaperTestTargetData
{
    internal const string ProfileName = "TradeCore:Phase5:IsolatedM06";
    internal const string RunTag = "m06-01a24d51-20261207";
    internal const string DataDirectory = "C:/Users/Tarahan/Documents/Codex/2026-12-07/tradecore-pg-m06-01a24d51/data";
    internal const int Port = 55435;
    internal const int MaximumConnectionCharacters = 4096;
    internal const string FixedStartupOptions = "-c search_path=public,pg_temp";
    internal const string CertificateDirectory = "C:/Users/Tarahan/Documents/Codex/2026-12-07/tradecore-pg-m06-01a24d51/certificates";
    private readonly string connectionString;
    private readonly IdentityData expected;

    internal sealed record IdentityData(string SystemIdentifier, uint DatabaseOid, uint LoginRoleOid,
        string Database, string SessionUser, string CurrentUser, string ServerAddress, int ServerPort,
        string ServerDataDirectory, int ServerVersionNumber, bool CanLogin, bool Superuser, bool CreateRole,
        bool CreateDatabase, bool Replication, bool BypassRls, bool Fsync, bool FullPageWrites, string SynchronousCommit);

    private IsolatedPaperTestTargetData(string connectionString, IdentityData expected)
    { this.connectionString = connectionString; this.expected = expected; }

    internal static IsolatedPaperTestTargetData CreateData(string profile, string run,
        string explicitlySuppliedConnectionString, IdentityData expectedIdentityData)
    {
        if (profile != ProfileName || run != RunTag || explicitlySuppliedConnectionString is null ||
            explicitlySuppliedConnectionString.Length is < 1 or > MaximumConnectionCharacters) throw Invalid();
        ValidateIdentityData(expectedIdentityData);
        NpgsqlConnectionStringBuilder settings;
        try { settings = new(explicitlySuppliedConnectionString); }
        catch (ArgumentException) { throw Invalid(); } // Never echo a secret-bearing parser message.
        // Only these explicitly supplied settings may enter the isolated profile.
        // No Options, multi-host, passfile, client certificate/key, alternate
        // service or caller ambient/pooling/search-path/security override.
        string[] allowed = ["Host", "Port", "Database", "Username", "Password", "Timeout", "Command Timeout"];
        foreach (string key in settings.Keys)
            if (!allowed.Contains(key, StringComparer.OrdinalIgnoreCase)) throw Invalid();
        if (settings.Host != "localhost" || settings.Port != Port || settings.Database != "tradecore_paper_test" ||
            settings.Username != expectedIdentityData.SessionUser || string.IsNullOrEmpty(settings.Password) ||
            settings.Timeout is < 1 or > 30 || settings.CommandTimeout is < 1 or > 30) throw Invalid();
        // These are mandatory input fields; builder defaults must not silently
        // supply a target, identity or credential from the environment.
        foreach (var key in new[] { "Host", "Port", "Database", "Username", "Password" })
            if (!settings.ContainsKey(key)) throw Invalid();
        settings.Pooling = false; settings.Multiplexing = false; settings.Enlist = false;
        settings.IncludeErrorDetail = false; settings.PersistSecurityInfo = false;
        // A password alone does not constrain the server-requested method.
        // Pin the reviewed SCRAM boundary and prevent ambient OS credentials
        // from being used for GSS encryption before password authentication.
        settings.RequireAuth = "ScramSHA256";
        settings.GssEncryptionMode = GssEncryptionMode.Disable;
        // Empty Options disappears in the connection-string round trip. This
        // nonempty closed value repeats the already fixed search path and
        // suppresses PGOPTIONS without reading/changing process configuration.
        settings.Options = FixedStartupOptions;
        // Owner selected this DESIGN, not provisioning/execution authority.
        // Explicit run paths suppress environment/default client credentials.
        // No file is read here; missing/unapproved artifacts cannot be treated
        // as a verified TLS session or permission to open this connection.
        settings.SslMode = SslMode.VerifyFull;
        settings.SslNegotiation = SslNegotiation.Postgres;
        settings.RootCertificate = CertificateDirectory + "/ca.crt";
        settings.SslCertificate = CertificateDirectory + "/" + settings.Username + ".crt";
        settings.SslKey = CertificateDirectory + "/" + settings.Username + ".key";
        settings.SearchPath = "public,pg_temp"; settings.ApplicationName = "TradeCore.Phase5.IsolatedM06";
        return new(settings.ConnectionString, expectedIdentityData with { ServerDataDirectory = CanonicalDirectory(expectedIdentityData.ServerDataDirectory) });
    }

    // The name and return type deliberately describe an UNOPENED DATA adapter.
    // Opening/verification/consumption is a separate authorized operation.
    internal NpgsqlConnection CreateUnopenedConnectionData() => new(connectionString);

    internal void RequireIdentityDataMatch(IdentityData observedIdentityData)
    {
        ValidateIdentityData(observedIdentityData);
        if (observedIdentityData with { ServerDataDirectory = CanonicalDirectory(observedIdentityData.ServerDataDirectory) } != expected)
            throw Invalid();
    }

    private static void ValidateIdentityData(IdentityData identity)
    {
        if (identity is null || identity.SystemIdentifier is null || identity.SystemIdentifier.Length is < 1 or > 20 ||
            !ulong.TryParse(identity.SystemIdentifier, NumberStyles.None, CultureInfo.InvariantCulture, out var systemId) ||
            systemId == 0 || systemId.ToString(CultureInfo.InvariantCulture) != identity.SystemIdentifier ||
            identity.DatabaseOid == 0 || identity.LoginRoleOid == 0 || identity.Database != "tradecore_paper_test" ||
            identity.SessionUser is not ("tradecore_paper_test_runner" or "tradecore_financial_test_service" or "tradecore_financial_test_operator") ||
            identity.CurrentUser != identity.SessionUser || identity.ServerAddress is not ("127.0.0.1" or "::1") ||
            !IPAddress.TryParse(identity.ServerAddress, out var address) || !IPAddress.IsLoopback(address) ||
            identity.ServerPort != Port || identity.ServerVersionNumber is < 180000 or >= 190000 ||
            !identity.CanLogin || identity.Superuser || identity.CreateRole || identity.CreateDatabase || identity.Replication || identity.BypassRls ||
            !identity.Fsync || !identity.FullPageWrites || identity.SynchronousCommit != "on") throw Invalid();
        if (!string.Equals(CanonicalDirectory(identity.ServerDataDirectory), CanonicalDirectory(DataDirectory), StringComparison.OrdinalIgnoreCase)) throw Invalid();
    }

    private static string CanonicalDirectory(string value)
    {
        if (value is null || value.Length is < 1 or > 512 || !Path.IsPathFullyQualified(value)) throw Invalid();
        try { return Path.GetFullPath(value).TrimEnd(Path.DirectorySeparatorChar, Path.AltDirectorySeparatorChar).ToUpperInvariant(); }
        catch (ArgumentException) { throw Invalid(); }
        catch (NotSupportedException) { throw Invalid(); }
        // This performs lexical normalization only, never filesystem/symlink or
        // new/empty-directory verification. Those remain owner-gated E0 checks.
    }

    public override string ToString() => "isolated-paper-test-target-DATA; unverified; unopened; no execution authority";
    private static InvalidOperationException Invalid() => new("Isolated Paper test target DATA is missing, unsafe or mismatched.");
}
