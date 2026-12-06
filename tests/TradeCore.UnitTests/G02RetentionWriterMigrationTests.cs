using System.Security.Cryptography;
using System.Text;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Infrastructure;
using Microsoft.EntityFrameworkCore.Migrations;
using Microsoft.EntityFrameworkCore.Migrations.Operations;
using TradeCore.DbMigrator;
using TradeCore.Infrastructure.Persistence.G02;

namespace TradeCore.UnitTests;

public sealed class G02RetentionWriterMigrationTests
{
    [Fact]
    public void ReviewedWriterArtifactEqualsCompleteDefaultTransactionalEfOutput()
    {
        using var db=new G02FinancialDesignTimeFactory().CreateDbContext([]);
        var sql=db.GetService<IMigrator>().GenerateScript("20261204015950_G02RetentionCompanions","20261204195500_G02RetentionWriter");
        var bytes=File.ReadAllBytes(Path.Combine(AppContext.BaseDirectory,"Fixtures","G02_RETENTION_WRITER.sql"));
        Assert.Equal(bytes,Encoding.UTF8.GetBytes(sql));
        Assert.Equal(G02TransactionalMigration.RetentionWriterSha256,Convert.ToHexString(SHA256.HashData(bytes)));
        Assert.StartsWith("START TRANSACTION;"+Environment.NewLine,sql,StringComparison.Ordinal);
        Assert.EndsWith("COMMIT;"+Environment.NewLine+Environment.NewLine,sql,StringComparison.Ordinal);
    }

    [Fact]
    public void WriterInstallationNeverSuppressesTheOuterTransactionOrOffersDestructiveDown()
    {
        using var db=new G02FinancialDesignTimeFactory().CreateDbContext([]);
        var assembly=db.GetService<IMigrationsAssembly>();
        var migration=assembly.CreateMigration(assembly.Migrations["20261204195500_G02RetentionWriter"],db.Database.ProviderName!);
        var operation=Assert.IsType<SqlOperation>(Assert.Single(migration.UpOperations));
        Assert.False(operation.SuppressTransaction);
        Assert.Throws<NotSupportedException>(()=>migration.DownOperations);
    }
}
