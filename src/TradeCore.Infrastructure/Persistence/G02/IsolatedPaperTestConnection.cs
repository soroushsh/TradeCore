using System.Data;
using System.Text.Json;
using Npgsql;

namespace TradeCore.Infrastructure.Persistence.G02;

/// <summary>Explicit, unregistered connection boundary for the owner-authorized
/// isolated run. Actual TLS/SCRAM is established by OpenAsync, then server pins
/// and caller privilege identity are checked. Never uses DefaultConnection.</summary>
internal sealed class IsolatedPaperTestConnection : IAsyncDisposable
{
    private readonly IsolatedPaperTestTargetData target;
    private readonly NpgsqlConnection connection;
    private bool disposed;

    private IsolatedPaperTestConnection(IsolatedPaperTestTargetData target,NpgsqlConnection connection)
    { this.target=target;this.connection=connection; }

    internal static async Task<IsolatedPaperTestConnection> OpenAsync(IsolatedPaperTestTargetData target,
        CancellationToken cancellationToken=default)
    {
        ArgumentNullException.ThrowIfNull(target);
        var connection=target.CreateUnopenedConnectionData();
        try
        {
            await connection.OpenAsync(cancellationToken);
            var boundary=new IsolatedPaperTestConnection(target,connection);
            await boundary.VerifyAsync(null,cancellationToken);
            return boundary;
        }
        catch { await connection.DisposeAsync();throw; }
    }

    // Internal trusted orchestration only. A reference is not an immutable
    // lease: every consuming operation must VerifyAsync on its actual transaction.
    internal NpgsqlConnection Connection => !disposed ? connection : throw Invalid();

    internal async Task<NpgsqlTransaction> BeginSerializableAsync(CancellationToken cancellationToken=default)
    {
        RequireTransport();
        var transaction=await connection.BeginTransactionAsync(IsolationLevel.Serializable,cancellationToken);
        try { await VerifyAsync(transaction,cancellationToken);return transaction; }
        catch { await transaction.DisposeAsync();throw; }
    }

    internal async Task VerifyAsync(NpgsqlTransaction? transaction,CancellationToken cancellationToken=default)
    {
        RequireTransport();
        if(transaction is not null && (!ReferenceEquals(transaction.Connection,connection) ||
            transaction.IsolationLevel!=IsolationLevel.Serializable)) throw Invalid();
        await using var query=new NpgsqlCommand(IdentitySql,connection,transaction);
        var raw=(string?)await query.ExecuteScalarAsync(cancellationToken) ?? throw Invalid();
        var identity=ReadIdentityData(raw);
        target.RequireIdentityDataMatch(identity);
        RequireTransport();
    }

    internal const string IdentitySql="""
        SELECT json_build_object(
          'systemIdentifier',pins->>'system_identifier','dataDirectory',pins->>'data_directory',
          'databaseOid',d.oid::bigint,'roleOid',r.oid::bigint,'database',current_database(),
          'sessionUser',session_user,'currentUser',current_user,'address',host(inet_server_addr()),'port',inet_server_port(),
          'version',current_setting('server_version_num')::integer,'canLogin',r.rolcanlogin,'superuser',r.rolsuper,
          'createRole',r.rolcreaterole,'createDatabase',r.rolcreatedb,'replication',r.rolreplication,'bypassRls',r.rolbypassrls,
          'fsync',current_setting('fsync')='on','fullPageWrites',current_setting('full_page_writes')='on',
          'synchronousCommit',current_setting('synchronous_commit'),'ownsDatabase',pg_has_role(session_user,d.datdba,'MEMBER'),
          'unsafeMembership',EXISTS(SELECT 1 FROM pg_catalog.pg_roles unsafe
            WHERE unsafe.rolname IN ('pg_read_all_data','pg_write_all_data','pg_execute_server_program',
              'pg_read_server_files','pg_write_server_files','pg_signal_backend','pg_checkpoint','pg_monitor',
              'pg_read_all_settings','pg_read_all_stats','pg_stat_scan_tables','pg_database_owner',
              'tradecore_paper_test_migrator','tradecore_paper_test_owner','tradecore_paper_ledger_owner',
              'tradecore_financial_owner','tradecore_financial_recovery')
              AND pg_has_role(session_user,unsafe.oid,'MEMBER')),
          'unsafeSchemaAuthority',EXISTS(SELECT 1 FROM pg_catalog.pg_namespace n
            WHERE pg_catalog.pg_has_role(r.oid,n.nspowner,'MEMBER')
              OR pg_catalog.has_schema_privilege(r.oid,n.oid,'CREATE')),
          'tls',COALESCE((SELECT ssl FROM pg_catalog.pg_stat_ssl WHERE pid=pg_backend_pid()),false))::text
        FROM pg_catalog.pg_database d CROSS JOIN pg_catalog.pg_roles r
          CROSS JOIN LATERAL (SELECT tc_test.cluster_pins_v1() AS pins) p
        WHERE d.datname=current_database() AND r.rolname=session_user
        """;

    // Pure untrusted data parser; it never creates this privately opened boundary.
    internal static IsolatedPaperTestTargetData.IdentityData ReadIdentityData(string raw)
    {
        if(raw is null || raw.Length is <2 or >8192)throw Invalid();
        using var document=JsonDocument.Parse(raw);var x=document.RootElement;
        if(!x.GetProperty("tls").GetBoolean() || x.GetProperty("ownsDatabase").GetBoolean() ||
            x.GetProperty("unsafeMembership").GetBoolean() || x.GetProperty("unsafeSchemaAuthority").GetBoolean())throw Invalid();
        return new(x.GetProperty("systemIdentifier").GetString()!,x.GetProperty("databaseOid").GetUInt32(),
            x.GetProperty("roleOid").GetUInt32(),x.GetProperty("database").GetString()!,
            x.GetProperty("sessionUser").GetString()!,x.GetProperty("currentUser").GetString()!,
            x.GetProperty("address").GetString()!,x.GetProperty("port").GetInt32(),
            x.GetProperty("dataDirectory").GetString()!,x.GetProperty("version").GetInt32(),
            x.GetProperty("canLogin").GetBoolean(),x.GetProperty("superuser").GetBoolean(),
            x.GetProperty("createRole").GetBoolean(),x.GetProperty("createDatabase").GetBoolean(),
            x.GetProperty("replication").GetBoolean(),x.GetProperty("bypassRls").GetBoolean(),
            x.GetProperty("fsync").GetBoolean(),x.GetProperty("fullPageWrites").GetBoolean(),
            x.GetProperty("synchronousCommit").GetString()!);
    }

    private void RequireTransport()
    {
        if(disposed || connection.State!=ConnectionState.Open || System.Transactions.Transaction.Current is not null)throw Invalid();
        var s=new NpgsqlConnectionStringBuilder(connection.ConnectionString);
        if(s.Host!="localhost" || s.Port!=55435 || s.Database!="tradecore_paper_test" || s.Pooling || s.Multiplexing || s.Enlist ||
            s.RequireAuth!="ScramSHA256" || s.GssEncryptionMode!=GssEncryptionMode.Disable || s.SslMode!=SslMode.VerifyFull ||
            s.SslNegotiation!=SslNegotiation.Postgres || s.Options!=IsolatedPaperTestTargetData.FixedStartupOptions ||
            s.SearchPath!="public,pg_temp" || s.RootCertificate!=IsolatedPaperTestTargetData.CertificateDirectory+"/ca.crt" ||
            s.SslCertificate!=IsolatedPaperTestTargetData.CertificateDirectory+"/"+s.Username+".crt" ||
            s.SslKey!=IsolatedPaperTestTargetData.CertificateDirectory+"/"+s.Username+".key")throw Invalid();
    }

    public async ValueTask DisposeAsync()
    { if(!disposed){disposed=true;await connection.DisposeAsync();} }
    private static InvalidOperationException Invalid()=>new("Isolated connection identity, transport or transaction is not established.");
}
