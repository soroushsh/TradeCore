using System.Numerics;
using System.Reflection;
using System.Text.Json;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Design;

namespace TradeCore.Infrastructure.Persistence.G02;

public sealed record G02ForeignKey(string[] Columns, string Target, string[] TargetColumns, string Schema, bool Deferred);
public sealed record G02Table(int Id, string Name, string[] Key, Dictionary<string, string> Columns,
    bool Mutable, string[][] Unique, string[] Checks, string[][] Indexes, G02ForeignKey[] ForeignKeys);
public sealed record G02Catalog(string Revision, string Environment, string Schema, G02Table[] Tables)
{
    public static G02Catalog Load()
    {
        using var stream = Assembly.GetExecutingAssembly().GetManifestResourceStream(
            "TradeCore.Infrastructure.Persistence.G02.G02SchemaCatalog.json")!;
        return JsonSerializer.Deserialize<G02Catalog>(stream, new JsonSerializerOptions { PropertyNameCaseInsensitive = true })!;
    }
}

/// <summary>Isolated explicit shared-type EF mapping. No application registration;
/// write authority belongs exclusively to reviewed caller-transaction routines, never EF SaveChanges.</summary>
public sealed class G02FinancialDbContext(DbContextOptions<G02FinancialDbContext> options) : DbContext(options)
{
    protected override void OnModelCreating(ModelBuilder model)
    {
        var catalog = G02Catalog.Load();
        var externals = catalog.Tables.SelectMany(t => t.ForeignKeys).Where(f => f.Schema == "public")
            .GroupBy(f => f.Target);
        foreach (var group in externals)
        {
            var keys = group.First().TargetColumns;
            model.SharedTypeEntity<Dictionary<string, object>>("public." + group.Key, e =>
            {
                e.ToTable(group.Key, "public", table => table.ExcludeFromMigrations());
                foreach (var key in group.SelectMany(f => f.TargetColumns).Distinct()) e.IndexerProperty<Guid>(key).ValueGeneratedNever();
                e.HasKey(keys);
                foreach (var alternate in group.Select(f => f.TargetColumns).Where(k => !k.SequenceEqual(keys))) e.HasAlternateKey(alternate);
            });
        }
        foreach (var t in catalog.Tables)
        {
            model.SharedTypeEntity<Dictionary<string, object>>(t.Name, e =>
            {
                e.ToTable(t.Name, catalog.Schema, table =>
                {
                    var i = 0;
                    foreach (var check in t.Checks) table.HasCheckConstraint($"CK_T{t.Id:00}_{i++}", check);
                    foreach (var (name, code) in t.Columns)
                    {
                        var quoted = '"' + name + '"';
                        var check = code.TrimEnd('?') switch
                        {
                            "u" => $"{quoted}<>'00000000-0000-0000-0000-000000000000'::uuid",
                            "n" => $"tc_finance.exact_integer({quoted})",
                            "t" => $"octet_length({quoted}) BETWEEN 1 AND 256",
                            "b" => $"octet_length({quoted}) BETWEEN 1 AND 1048576",
                            "p" => $"octet_length(convert_to({quoted}::text,'UTF8')) BETWEEN 1 AND 63",
                            _ => null
                        };
                        if (check is not null) table.HasCheckConstraint($"CK_T{t.Id:00}_{name}", check);
                    }
                });
                foreach (var (name, code) in t.Columns)
                {
                    var (type, sql) = code.TrimEnd('?') switch
                    {
                        "u" => (typeof(Guid), "uuid"),
                        "n" => (typeof(BigInteger), "numeric"),
                        "t" => (typeof(byte[]), "bytea"),
                        "b" => (typeof(byte[]), "bytea"),
                        "p" => (typeof(string), "name"),
                        "l" => (typeof(long), "bigint"),
                        "i" => (typeof(int), "integer"),
                        "z" => (typeof(bool), "boolean"),
                        "d" => (typeof(DateTimeOffset), "timestamp with time zone"),
                        _ => throw new InvalidOperationException("Unknown G02 column type.")
                    };
                    var optional = code.EndsWith('?');
                    if (optional && type.IsValueType) type = typeof(Nullable<>).MakeGenericType(type);
                    var property = e.IndexerProperty(type, name).HasColumnType(sql).IsRequired(!optional).ValueGeneratedNever();
                    if (t.Name == "OperationSeals" && name == "CreatingTransaction")
                        property.HasDefaultValueSql("pg_catalog.pg_current_xact_id()::text::bigint").ValueGeneratedOnAdd();
                    if (t.Mutable && name is "Version" or "Head") property.IsConcurrencyToken();
                }
                e.HasKey(t.Key).HasName($"PK_T{t.Id:00}");
                for (var i = 0; i < t.Unique.Length; i++)
                {
                    if (t.Unique[i].Any(c => t.Columns[c].EndsWith('?')))
                        e.HasIndex(t.Unique[i]).IsUnique().HasDatabaseName($"UX_T{t.Id:00}_{i}");
                    else e.HasAlternateKey(t.Unique[i]).HasName($"AK_T{t.Id:00}_{i}");
                }
                for (var i = 0; i < t.Indexes.Length; i++) e.HasIndex(t.Indexes[i]).HasDatabaseName($"IX_T{t.Id:00}_{i}");
            });
        }
        foreach (var t in catalog.Tables)
        {
            var e = model.SharedTypeEntity<Dictionary<string, object>>(t.Name);
            for (var i = 0; i < t.ForeignKeys.Length; i++)
            {
                var f = t.ForeignKeys[i];
                // EF rejects a PK-to-PK cycle even when PostgreSQL defers both ends.
                // The reverse receipt -> seal FK is emitted explicitly by the migration.
                if (t.Name == "FinancialOperationReceipts" && f.Target == "OperationSeals") continue;
                e.HasOne(f.Schema == "public" ? "public." + f.Target : f.Target, null).WithMany()
                    .HasForeignKey(f.Columns).HasPrincipalKey(f.TargetColumns).OnDelete(DeleteBehavior.Restrict)
                    .HasConstraintName($"FK_T{t.Id:00}_{i}");
            }
        }
    }

    public override int SaveChanges(bool acceptAllChangesOnSuccess) => throw new NotSupportedException("Use a reviewed caller-owned financial transaction.");
    public override Task<int> SaveChangesAsync(bool acceptAllChangesOnSuccess, CancellationToken cancellationToken = default)
        => throw new NotSupportedException("Use a reviewed caller-owned financial transaction.");
}

public sealed class G02FinancialDesignTimeFactory : IDesignTimeDbContextFactory<G02FinancialDbContext>
{
    public G02FinancialDbContext CreateDbContext(string[] args)
        => new(new DbContextOptionsBuilder<G02FinancialDbContext>()
            .UseNpgsql("Host=localhost;Database=tradecore_paper_test;Username=tradecore_paper_test_migrator",
                p => p.MigrationsHistoryTable("__G02MigrationsHistory", "tc_finance")).Options);
}
