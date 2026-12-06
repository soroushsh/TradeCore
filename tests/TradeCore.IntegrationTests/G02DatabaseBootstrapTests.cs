using Npgsql;

namespace TradeCore.IntegrationTests;

public sealed class G02DatabaseBootstrapTests
{
    [Fact]
    public async Task NullColumnAclProducesNoExplicitGrantAndDoesNotCrashCatalogReview()
    {
        await using var db = await PaperTestConnection.OpenVerifiedAsync(PaperTestConnection.CreateConfiguration());
        await using var cmd = new NpgsqlCommand("SELECT count(*) FROM pg_catalog.aclexplode(NULL::aclitem[])", db);
        Assert.Equal(0L, await cmd.ExecuteScalarAsync());
    }

    [Fact]
    public async Task InstalledLegacyScaffoldIsOwnedAndRuntimeHasNoPostingAuthority()
    {
        await using var db = await PaperTestConnection.OpenVerifiedAsync(PaperTestConnection.CreateConfiguration());
        await using var cmd = new NpgsqlCommand("""
            SELECT count(*),bool_and(pg_catalog.pg_get_userbyid(c.relowner)='tradecore_paper_ledger_owner'),
              bool_and(NOT pg_catalog.has_table_privilege(current_user,c.oid,'INSERT,UPDATE,DELETE,TRUNCATE'))
            FROM pg_catalog.pg_class c JOIN pg_catalog.pg_namespace n ON n.oid=c.relnamespace
            WHERE n.nspname='public' AND c.relname LIKE 'Paper%' AND c.relkind='r'
            """, db);
        await using var r = await cmd.ExecuteReaderAsync();
        Assert.True(await r.ReadAsync()); Assert.Equal(11L, r.GetInt64(0)); Assert.True(r.GetBoolean(1)); Assert.True(r.GetBoolean(2));
    }
}
