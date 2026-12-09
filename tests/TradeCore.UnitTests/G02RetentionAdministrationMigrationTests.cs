using System.Security.Cryptography;
using System.Text;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Infrastructure;
using Microsoft.EntityFrameworkCore.Migrations;
using Microsoft.EntityFrameworkCore.Migrations.Operations;
using TradeCore.Infrastructure.Persistence.G02;

namespace TradeCore.UnitTests;

public sealed class G02RetentionAdministrationMigrationTests
{
    private const string Previous="20261204195500_G02RetentionWriter";
    private const string Current="20261208030000_G02RetentionAdministration";
    [Fact]
    public void CompiledControlledMigrationHasOneTransactionalSqlOperationAndNoDestructiveDown()
    {
        using var db=new G02FinancialDesignTimeFactory().CreateDbContext([]);var assembly=db.GetService<IMigrationsAssembly>();
        var migration=assembly.CreateMigration(assembly.Migrations[Current],db.Database.ProviderName!);
        var sql=Assert.IsType<SqlOperation>(Assert.Single(migration.UpOperations));Assert.False(sql.SuppressTransaction);
        Assert.DoesNotContain("DROP TABLE",sql.Sql,StringComparison.OrdinalIgnoreCase);Assert.DoesNotContain("DROP SCHEMA",sql.Sql,StringComparison.OrdinalIgnoreCase);
        Assert.DoesNotContain("CASCADE",sql.Sql,StringComparison.OrdinalIgnoreCase);Assert.Throws<NotSupportedException>(()=>migration.DownOperations);
    }
    [Fact]
    public void FunctionOnlyMigrationKeepsExactlyThePreviousFrozenTargetModel()
    {
        using var db=new G02FinancialDesignTimeFactory().CreateDbContext([]);var assembly=db.GetService<IMigrationsAssembly>();
        var before=assembly.CreateMigration(assembly.Migrations[Previous],db.Database.ProviderName!);
        var after=assembly.CreateMigration(assembly.Migrations[Current],db.Database.ProviderName!);
        Assert.Equal(before.TargetModel.ToDebugString(MetadataDebugStringOptions.LongDefault),after.TargetModel.ToDebugString(MetadataDebugStringOptions.LongDefault));
    }
    [Fact]
    public void CompleteEfArtifactHasExplicitTransactionalFrameAndCanBePreservedWithoutDatabaseIo()
    {
        using var db=new G02FinancialDesignTimeFactory().CreateDbContext([]);var sql=db.GetService<IMigrator>().GenerateScript(Previous,Current);
        Assert.StartsWith("START TRANSACTION;"+Environment.NewLine,sql);Assert.EndsWith("COMMIT;"+Environment.NewLine+Environment.NewLine,sql);
        Assert.Contains(Current,sql,StringComparison.Ordinal);
        var path=Environment.GetEnvironmentVariable("TRADECORE_M06_A8_ARTIFACT");
        if(path is not null)
        {
            Assert.False(File.Exists(path));Directory.CreateDirectory(Path.GetDirectoryName(path)!);var bytes=Encoding.UTF8.GetBytes(sql);File.WriteAllBytes(path,bytes);
            File.WriteAllText(path+".sha256",Convert.ToHexString(SHA256.HashData(bytes)));
        }
    }
}
