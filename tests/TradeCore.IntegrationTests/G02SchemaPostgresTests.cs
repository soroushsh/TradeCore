extern alias Migrator;

using System.Numerics;
using Microsoft.EntityFrameworkCore;
using Npgsql;
using Preflight = Migrator::TradeCore.DbMigrator.Preflight;
using TradeCore.Infrastructure.Persistence;
using TradeCore.Infrastructure.Persistence.G02;

namespace TradeCore.IntegrationTests;

public sealed class G02SchemaPostgresTests
{
    [Fact]
    public async Task AllSelectedTablesAndColumnsMatchTheExplicitEfCatalog()
    {
        await using var db = await PaperTestConnection.OpenVerifiedAsync(PaperTestConnection.CreateConfiguration());
        await using var cmd = new NpgsqlCommand("""
            SELECT c.relname,a.attname,pg_catalog.format_type(a.atttypid,a.atttypmod),a.attnotnull
            FROM pg_catalog.pg_class c JOIN pg_catalog.pg_namespace n ON n.oid=c.relnamespace
            JOIN pg_catalog.pg_attribute a ON a.attrelid=c.oid
            WHERE n.nspname='tc_finance' AND c.relkind='r' AND c.relname<>'__G02MigrationsHistory'
              AND a.attnum>0 AND NOT a.attisdropped
            """, db);
        var actual = new Dictionary<(string, string), (string, bool)>();
        await using (var r = await cmd.ExecuteReaderAsync())
            while (await r.ReadAsync()) actual.Add((r.GetString(0), r.GetString(1)), (r.GetString(2), r.GetBoolean(3)));
        var catalog = G02Catalog.Load();
        Assert.Equal(45, actual.Keys.Select(k => k.Item1).Distinct().Count());
        Assert.Equal(catalog.Tables.Sum(t => t.Columns.Count), actual.Count);
        foreach (var t in catalog.Tables)
            foreach (var (name, code) in t.Columns)
            {
                var type = code.TrimEnd('?') switch { "u" => "uuid", "n" => "numeric", "t" or "b" => "bytea", "i" => "integer", "l" => "bigint", "z" => "boolean", "d" => "timestamp with time zone", "p" => "name", _ => throw new InvalidOperationException() };
                Assert.Equal((type, !code.EndsWith('?')), actual[(t.Name, name)]);
            }
    }

    [Fact]
    public async Task RuntimeAndPublicCannotWriteTablesOrExecuteUnapprovedFunctions()
    {
        await using var db = await PaperTestConnection.OpenVerifiedAsync(PaperTestConnection.CreateConfiguration());
        await using var cmd = new NpgsqlCommand("""
            SELECT (SELECT count(*) FROM pg_catalog.pg_class c JOIN pg_catalog.pg_namespace n ON n.oid=c.relnamespace
                WHERE n.nspname='tc_finance' AND c.relkind='r' AND
                  pg_catalog.has_table_privilege(current_user,c.oid,'INSERT,UPDATE,DELETE,TRUNCATE,TRIGGER,REFERENCES')),
              (SELECT count(*) FROM pg_catalog.pg_proc p JOIN pg_catalog.pg_namespace n ON n.oid=p.pronamespace
                WHERE n.nspname='tc_finance' AND pg_catalog.has_function_privilege(current_user,p.oid,'EXECUTE')),
              pg_catalog.pg_has_role(current_user,'tradecore_financial_admin','MEMBER'),
              pg_catalog.pg_has_role(current_user,'tradecore_financial_recovery','MEMBER'),
              pg_catalog.has_schema_privilege(current_user,'tc_finance','CREATE'),
              (SELECT count(*) FROM pg_catalog.pg_proc p JOIN pg_catalog.pg_namespace n ON n.oid=p.pronamespace
                CROSS JOIN LATERAL pg_catalog.aclexplode(coalesce(p.proacl,pg_catalog.acldefault('f',p.proowner))) acl
                WHERE n.nspname='tc_finance' AND acl.grantee=0)
            """, db);
        await using var r = await cmd.ExecuteReaderAsync(); Assert.True(await r.ReadAsync());
        Assert.Equal(0L, r.GetInt64(0)); Assert.Equal(0L, r.GetInt64(1)); Assert.False(r.GetBoolean(2)); Assert.False(r.GetBoolean(3)); Assert.False(r.GetBoolean(4)); Assert.Equal(0L, r.GetInt64(5));
    }

    [Fact]
    public async Task Historical46DecimalMappingsRemainExactAndUnmodified()
    {
        using var model = new TradeCoreDbContext(new DbContextOptionsBuilder<TradeCoreDbContext>()
            .UseNpgsql("Host=localhost;Database=tradecore_paper_test;Username=offline-unused").Options);
        var expected = model.Model.GetEntityTypes().SelectMany(e => e.GetProperties().Where(p => (Nullable.GetUnderlyingType(p.ClrType) ?? p.ClrType) == typeof(decimal))
            .Select(p => (Table: e.GetTableName()!, Column: p.Name, Type: p.GetColumnType()!))).ToArray();
        Assert.Equal(46, expected.Length);
        await using var db = await PaperTestConnection.OpenVerifiedAsync(PaperTestConnection.CreateConfiguration());
        await using var cmd = new NpgsqlCommand("""
            SELECT c.relname,a.attname,pg_catalog.format_type(a.atttypid,a.atttypmod)
            FROM pg_catalog.pg_class c JOIN pg_catalog.pg_namespace n ON n.oid=c.relnamespace
            JOIN pg_catalog.pg_attribute a ON a.attrelid=c.oid
            WHERE n.nspname='public' AND c.relkind='r' AND a.atttypid='numeric'::regtype AND a.attnum>0 AND NOT a.attisdropped
            """, db);
        var actual = new Dictionary<(string, string), string>();
        await using (var r = await cmd.ExecuteReaderAsync()) while (await r.ReadAsync()) actual.Add((r.GetString(0), r.GetString(1)), r.GetString(2));
        Assert.Equal(46, actual.Count);
        foreach (var p in expected) Assert.Equal(p.Type.Replace(" ", ""), actual[(p.Table, p.Column)].Replace(" ", ""));
    }

    [Theory]
    [InlineData("NaN")]
    [InlineData("Infinity")]
    [InlineData("-Infinity")]
    [InlineData("0.5")]
    public async Task IntegralDomainRejectsNonfiniteAndFractionalValues(string number)
    {
        await using var db = await OpenFixtureConnection();
        await using var tx = await db.BeginTransactionAsync();
        await using (var role = new NpgsqlCommand("SET LOCAL ROLE tradecore_paper_ledger_owner", db, tx)) await role.ExecuteNonQueryAsync();
        await using var cmd = new NpgsqlCommand("SELECT tc_finance.exact_integer(CAST(@number AS numeric))", db, tx);
        cmd.Parameters.AddWithValue("number", number);
        Assert.False((bool)(await cmd.ExecuteScalarAsync())!);
        await tx.RollbackAsync();
    }

    [Fact]
    public async Task CanonicalIdentifiersPreserveNulAndTheExactDomainPreservesWideIntegers()
    {
        await using var db = await OpenFixtureConnection(); await using var tx = await db.BeginTransactionAsync();
        await using (var role = new NpgsqlCommand("SET LOCAL ROLE tradecore_paper_ledger_owner", db, tx)) await role.ExecuteNonQueryAsync();
        await using var cmd = new NpgsqlCommand("""
            INSERT INTO tc_finance."CapacityProfileHistory" ("ProfileId","ProfileVersion","ProfileHash","TextualId","CanonicalBytes")
            VALUES (@id,1,@hash,@text,@bytes) RETURNING "TextualId";
            SELECT tc_finance.exact_integer(@wide);
            """, db, tx);
        var text = "é\0e\u0301"u8.ToArray(); cmd.Parameters.AddWithValue("id", Guid.NewGuid()); cmd.Parameters.AddWithValue("hash", new byte[32]); cmd.Parameters.AddWithValue("text", text); cmd.Parameters.AddWithValue("bytes", new byte[] { 1 }); cmd.Parameters.AddWithValue("wide", BigInteger.One << 4095);
        await using (var r = await cmd.ExecuteReaderAsync()) { Assert.True(await r.ReadAsync()); Assert.Equal(text, r.GetFieldValue<byte[]>(0)); Assert.True(await r.NextResultAsync()); Assert.True(await r.ReadAsync()); Assert.True(r.GetBoolean(0)); }
        await tx.RollbackAsync();
    }

    // Privileged setup is explicitly distinct from runtime. Only the dedicated migrator
    // secret is used; runtime tests above authenticate as the separate restricted runner.
    internal static async Task<NpgsqlConnection> OpenFixtureConnection()
    {
        var settings = new NpgsqlConnectionStringBuilder(Preflight.ConnectionFrom(Preflight.CreateConfiguration()));
        var db = new NpgsqlConnection(settings.ConnectionString);
        try
        {
            await db.OpenAsync();
            await using (var check = new NpgsqlCommand("SELECT current_database()='tradecore_paper_test' AND session_user='tradecore_paper_test_migrator' AND current_user=session_user AND NOT rolsuper FROM pg_catalog.pg_roles WHERE rolname=current_user", db))
                if (await check.ExecuteScalarAsync() is not true) throw new InvalidOperationException("Unsafe synthetic fixture identity.");
            await using (var enable = new NpgsqlCommand("SET default_transaction_read_only=off", db)) await enable.ExecuteNonQueryAsync();
            return db;
        }
        catch { await db.DisposeAsync(); throw; }
    }
}
