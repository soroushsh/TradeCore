using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Infrastructure;
using Microsoft.EntityFrameworkCore.Migrations;
using TradeCore.Infrastructure.Persistence;

namespace TradeCore.IntegrationTests;

// Offline SQL generation only. These assertions do not execute or validate PostgreSQL DDL.
public sealed class PaperLedgerMigrationSqlTests
{
    private static string GeneratePaperSql()
    {
        var options = new DbContextOptionsBuilder<TradeCoreDbContext>()
            .UseNpgsql("Host=localhost;Database=tradecore_paper_test;Username=tradecore_paper_test_runner")
            .Options;
        using var db = new TradeCoreDbContext(options);
        return db.GetService<IMigrator>().GenerateScript("20261126013707_MessagingOutbox", "20261126112351_PaperIntegrityConstraints");
    }

    [Fact]
    public void UpgradeScriptContainsLedgerGuardsAndNoDestructiveDdl()
    {
        var options = new DbContextOptionsBuilder<TradeCoreDbContext>()
            .UseNpgsql("Host=localhost;Database=tradecore_paper_test;Username=tradecore_paper_test_runner")
            .Options;
        using var db = new TradeCoreDbContext(options);
        var sql = db.GetService<IMigrator>().GenerateScript("20261126013707_MessagingOutbox", "20261126112351_PaperIntegrityConstraints");

        Assert.DoesNotContain("DROP TABLE", sql, StringComparison.OrdinalIgnoreCase);
        Assert.DoesNotContain("DROP SCHEMA", sql, StringComparison.OrdinalIgnoreCase);
        var preflight = sql.IndexOf("existing paper schema requires a separately reviewed historical migration", StringComparison.Ordinal);
        Assert.True(preflight > 0 && preflight < sql.IndexOf("CREATE TABLE \"PaperAccounts\"", StringComparison.Ordinal));
        Assert.Contains("existing paper activity requires a separately reviewed historical migration", sql);
        Assert.Contains("dedicated non-login ledger owner", sql);
        Assert.Contains("DEFERRABLE INITIALLY DEFERRED", sql);
        Assert.Contains("paper_journal_finalize", sql);
        Assert.Contains("paper_seals_immutable", sql);
        Assert.Contains("paper_admin_adjust", sql);
        Assert.Contains("paper_reconcile_account", sql);
        Assert.Contains("unsupported or unaudited paper journal template", sql);
        Assert.Contains("unsafe inherited paper table privilege", sql);
        Assert.Contains("scale(p_amount) > 10", sql);
        Assert.Contains("CK_PaperPositions_Integrity", sql);
    }

    [Fact]
    public void GeneratedSqlDeclaresImmutableBalancedAuditedTemplatesAndPrivilegeBarriers()
    {
        var sql = GeneratePaperSql();
        Assert.Contains("n < 2 OR debits <> credits", sql);
        Assert.Contains("paper_journals_immutable BEFORE UPDATE OR DELETE", sql);
        Assert.Contains("paper_lines_no_truncate BEFORE TRUNCATE", sql);
        Assert.Contains("sealed journal cannot accept additional lines", sql);
        Assert.Contains("a.\"IdempotencyKey\"=NEW.\"OperationKey\"", sql);
        Assert.Contains("REVOKE ALL ON FUNCTION public.paper_admin_adjust", sql);
        Assert.Contains("unsafe inherited paper administrative privilege", sql);
        Assert.Contains("r.\"NormalizedName\"='ADMIN'", sql);
        Assert.Contains("a.\"OrderReserved\" = o.reserved", sql);
        Assert.Contains("s.fees = f.fees AND s.pnl = f.pnl", sql);
        Assert.Contains("ord.\"FilledQuantity\" <>", sql);
        Assert.Contains("LEFT JOIN public.\"PaperJournalSeals\" seal ON seal.\"JournalId\"=unsealed.\"Id\"", sql);
        Assert.Contains("unsealed.\"AccountId\"=a.\"Id\" AND seal.\"JournalId\" IS NULL", sql);
    }

    [Theory]
    [InlineData("PHASE5_TEST_PREREQUISITES.sql", "0", "20261126013707_MessagingOutbox")]
    [InlineData("PHASE5_PAPER_LEDGER_MIGRATION.sql", "20261126013707_MessagingOutbox", "20261126112351_PaperIntegrityConstraints")]
    public void ReviewScriptsPinSchemaAndContainExactEfMigrationBody(string fileName, string from, string to)
    {
        var options = new DbContextOptionsBuilder<TradeCoreDbContext>()
            .UseNpgsql("Host=localhost;Database=tradecore_paper_test;Username=tradecore_paper_test_runner")
            .Options;
        using var db = new TradeCoreDbContext(options);
        var generated = db.GetService<IMigrator>().GenerateScript(from, to, MigrationsSqlGenerationOptions.NoTransactions);
        var directory = new DirectoryInfo(AppContext.BaseDirectory);
        while (directory != null && !File.Exists(Path.Combine(directory.FullName, "TradeCore.sln"))) directory = directory.Parent;
        Assert.NotNull(directory);
        var reviewed = File.ReadAllText(Path.Combine(directory.FullName, "docs", fileName));
        static string Normalize(string value) => value.Replace("\r\n", "\n");
        Assert.Contains(Normalize(generated).Trim(), Normalize(reviewed));
        Assert.Contains("SET LOCAL search_path = public, pg_temp", reviewed);
        Assert.Contains("unsafe public schema ownership or CREATE privilege", reviewed);
        Assert.Contains("current_database() <> 'tradecore_paper_test'", reviewed);
    }
}
