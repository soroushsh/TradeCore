using System.Security.Cryptography;
using System.Text;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Infrastructure;
using Microsoft.EntityFrameworkCore.Migrations;
using Microsoft.EntityFrameworkCore.Migrations.Operations;
using TradeCore.Infrastructure.Persistence.G02;

namespace TradeCore.UnitTests;

public sealed class G02CurrentOriginalProofMigrationTests
{
    private const string Previous="20261208030000_G02RetentionAdministration";
    private const string Current="20261208190000_G02CurrentOriginalProof";

    [Fact]
    public void SeparateForwardRevisionKeepsFrozenModelAndHasNoDestructiveDown()
    {
        using var db=new G02FinancialDesignTimeFactory().CreateDbContext([]);var assembly=db.GetService<IMigrationsAssembly>();
        var old=assembly.CreateMigration(assembly.Migrations[Previous],db.Database.ProviderName!);
        var next=assembly.CreateMigration(assembly.Migrations[Current],db.Database.ProviderName!);
        var sql=Assert.IsType<SqlOperation>(Assert.Single(next.UpOperations));Assert.False(sql.SuppressTransaction);
        Assert.Equal(old.TargetModel.ToDebugString(MetadataDebugStringOptions.LongDefault),next.TargetModel.ToDebugString(MetadataDebugStringOptions.LongDefault));
        Assert.Throws<NotSupportedException>(()=>next.DownOperations);
        Assert.DoesNotContain("DROP TABLE",sql.Sql,StringComparison.OrdinalIgnoreCase);
        Assert.DoesNotContain("DROP FUNCTION",sql.Sql,StringComparison.OrdinalIgnoreCase);
    }

    [Fact]
    public void HistoricalSixthCompiledArtifactRemainsByteExact()
    {
        using var db=new G02FinancialDesignTimeFactory().CreateDbContext([]);
        var sql=db.GetService<IMigrator>().GenerateScript("20261204195500_G02RetentionWriter",Previous);
        Assert.Equal("0444c4988bcf3581b4a1cfa22a5fed4fc1cb0d405072067b31e404a0ee857c1c",Convert.ToHexString(SHA256.HashData(Encoding.UTF8.GetBytes(sql))).ToLowerInvariant());
    }

    [Fact]
    public void ActualCompiledArtifactContainsExactSafetyFunctionAndSeparateHistoryEntry()
    {
        using var db=new G02FinancialDesignTimeFactory().CreateDbContext([]);
        var sql=db.GetService<IMigrator>().GenerateScript(Previous,Current);
        Assert.StartsWith("START TRANSACTION;"+Environment.NewLine,sql);Assert.EndsWith("COMMIT;"+Environment.NewLine+Environment.NewLine,sql);
        Assert.Contains(G02RetentionOriginalProofSql.Definition.Replace("CREATE FUNCTION","CREATE OR REPLACE FUNCTION",StringComparison.Ordinal),sql);
        Assert.Contains(Current,sql,StringComparison.Ordinal);
        var path=Environment.GetEnvironmentVariable("TRADECORE_M06_PROOF_ARTIFACT");
        if(path is not null)
        {
            Assert.False(File.Exists(path));File.WriteAllBytes(path,Encoding.UTF8.GetBytes(sql));
            File.WriteAllText(path+".sha256",Convert.ToHexString(SHA256.HashData(Encoding.UTF8.GetBytes(sql))));
        }
    }
}
