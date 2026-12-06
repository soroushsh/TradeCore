using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Infrastructure;
using Microsoft.EntityFrameworkCore.Migrations;
using TradeCore.Infrastructure.Persistence.G02;

namespace TradeCore.UnitTests;

public sealed class G02SchemaTests
{
    private static G02FinancialDbContext Context() => new(new DbContextOptionsBuilder<G02FinancialDbContext>()
        .UseNpgsql("Host=localhost;Database=tradecore_paper_test;Username=unused-offline").Options);

    [Fact]
    public void CompleteCatalogMapsEveryColumnAndRestrictsEveryRelationship()
    {
        using var db = Context();
        var catalog = G02Catalog.Load();
        Assert.Equal(45, catalog.Tables.Length);
        Assert.Equal(Enumerable.Range(1, 45), catalog.Tables.Select(t => t.Id));
        foreach (var t in catalog.Tables)
        {
            var entity = db.Model.FindEntityType(t.Name)!;
            Assert.NotNull(entity);
            Assert.Equal(t.Key, entity.FindPrimaryKey()!.Properties.Select(p => p.Name));
            Assert.Equal(t.Columns.Keys.Order(), entity.GetProperties().Select(p => p.Name).Order());
            Assert.All(entity.GetForeignKeys(), f => Assert.Equal(DeleteBehavior.Restrict, f.DeleteBehavior));
            foreach (var (name, code) in t.Columns)
            {
                var p = entity.FindProperty(name)!;
                Assert.Equal(code.EndsWith('?'), p.IsNullable);
                if (code.TrimEnd('?') == "n") Assert.Equal("numeric", p.GetColumnType());
                // Canonical strings may contain NUL; PostgreSQL text cannot preserve them.
                if (code.TrimEnd('?') == "t") Assert.Equal("bytea", p.GetColumnType());
            }
        }
    }

    [Fact]
    public void MigrationIncludesDeferredClosureAndHistoryGuardsWithoutDestructiveUpgrade()
    {
        using var db = Context();
        var sql = db.GetService<IMigrator>().GenerateScript();
        Assert.DoesNotContain("DROP TABLE", sql, StringComparison.OrdinalIgnoreCase);
        Assert.DoesNotContain("DROP SCHEMA", sql, StringComparison.OrdinalIgnoreCase);
        Assert.Contains("DEFERRABLE INITIALLY DEFERRED", sql);
        Assert.Contains("incomplete financial write set", sql);
        Assert.Contains("epoch requires four exact dimensions", sql);
        Assert.Contains("immutable financial history", sql);
        Assert.Contains("'NaN','Infinity','-Infinity'", sql);
        Assert.Equal(45, G02Catalog.Load().Tables.Count(t => sql.Contains($"CREATE TABLE tc_finance.\"{t.Name}\"")));
    }

    [Fact]
    public void GenericSaveChangesAndDestructiveRollbackRemainUnavailable()
    {
        using var db = Context();
        Assert.Throws<NotSupportedException>(() => db.SaveChanges());
        Assert.Throws<NotSupportedException>(() => db.GetService<IMigrator>().GenerateScript(db.Database.GetMigrations().Last(), "0"));
    }
}
