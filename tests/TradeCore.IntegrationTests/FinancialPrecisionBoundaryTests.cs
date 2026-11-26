using System.Text.Json;
using Microsoft.EntityFrameworkCore;
using Npgsql;
using TradeCore.Api;
using TradeCore.Application.Precision;
using TradeCore.Infrastructure.Persistence;
using Xunit.Abstractions;

namespace TradeCore.IntegrationTests;

public sealed class FinancialPrecisionBoundaryTests(ITestOutputHelper output)
{
    private static JsonSerializerOptions Options() => new() { Converters = { new DecimalStringConverter() } };

    [Theory]
    [InlineData("0.00000000000035")]
    [InlineData("-0.0000000000000000000000000012")]
    [InlineData("1e-28")]
    public void JsonNumbersAndStringsCannotLoseFinancialPrecision(string text)
    {
        Assert.True(DecimalPrecision.TryParseExact(text, out var expected, allowExponent: true));
        var value = JsonSerializer.Deserialize<decimal>(text, Options());
        Assert.Equal(expected, value);
        Assert.Equal(value, JsonSerializer.Deserialize<decimal>(JsonSerializer.Serialize(value, Options()), Options()));
    }

    [Theory]
    [InlineData("0.00000000000000000000000000001")]
    [InlineData("1.00000000000000000000000000001")]
    [InlineData("0.99999999999999999999999999999")]
    public void JsonRejectsOverPreciseTokensAndStringsBeforeAnyRounding(string text)
    {
        Assert.Throws<JsonException>(() => JsonSerializer.Deserialize<decimal>(text, Options()));
        Assert.Throws<JsonException>(() => JsonSerializer.Deserialize<decimal>("\"" + text + "\"", Options()));
    }

    // Real PostgreSQL SELECT expressions only: no DDL, table writes, migrations or provisioning.
    // These prove cast/protocol behavior, not committed financial persistence.
    [Theory]
    [InlineData("0.00000035")]
    [InlineData("0.00000000000035")]
    [InlineData("0.0000000000000000000000000001")]
    [InlineData("-0.0000000000000000000000000012")]
    public async Task PostgreSqlNumericCastsAndWireValuesAreCheckedAgainstExplicitPolicies(string text)
    {
        Assert.True(DecimalPrecision.TryParseExact(text, out var expected));
        await using var db = await PaperTestConnection.OpenVerifiedAsync(PaperTestConnection.CreateConfiguration());
        await using var command = new NpgsqlCommand("""
            SELECT @value::numeric::text, @value::numeric(38,28)::text, @value::numeric(28,10)::text,
              @value::numeric(38,28)
            """, db);
        command.Parameters.AddWithValue("value", text);
        await using var reader = await command.ExecuteReaderAsync();
        Assert.True(await reader.ReadAsync());
        Assert.True(DecimalPrecision.TryParseExact(reader.GetString(0), out var unconstrained));
        Assert.Equal(expected, unconstrained);
        Assert.True(DecimalPrecision.TryParseExact(reader.GetString(1), out var wide));
        Assert.Equal(expected, wide);
        Assert.Equal(expected, reader.GetDecimal(3));
        Assert.True(DecimalPrecision.TryParseExact(reader.GetString(2), out var legacy));
        Assert.Equal(new NumericStoragePolicy(28, 10).CanStoreExactly(expected), legacy == expected);
    }

    [Fact] public async Task PostgreSqlCanRepresentValuesThatMustBeRejectedByTheDecimalReadBoundary()
    {
        const string unsupported = "0.0000000000000000000000000000000000000001";
        await using var db = await PaperTestConnection.OpenVerifiedAsync(PaperTestConnection.CreateConfiguration());
        await using var command = new NpgsqlCommand("SELECT @value::numeric::text", db);
        command.Parameters.AddWithValue("value", unsupported);
        var exactText = (string)(await command.ExecuteScalarAsync())!;
        Assert.Equal(unsupported, exactText);
        Assert.False(DecimalPrecision.TryParseExact(exactText, out _));
    }

    [Fact] public async Task InstalledTestNumericColumnsMatchTheOfflineModelWhenPresent()
    {
        using var model = new TradeCoreDbContext(new DbContextOptionsBuilder<TradeCoreDbContext>().UseNpgsql((string?)null).Options);
        var expected = model.Model.GetEntityTypes().SelectMany(e => e.GetProperties()
            .Where(p => (Nullable.GetUnderlyingType(p.ClrType) ?? p.ClrType) == typeof(decimal))
            .Select(p => (Table: e.GetTableName()!, Column: p.Name, Type: p.GetColumnType()!)))
            .ToDictionary(p => (p.Table, p.Column), p => p.Type);
        await using var db = await PaperTestConnection.OpenVerifiedAsync(PaperTestConnection.CreateConfiguration());
        await using var command = new NpgsqlCommand("""
            SELECT c.relname, a.attname, pg_catalog.format_type(a.atttypid,a.atttypmod)
            FROM pg_catalog.pg_attribute a JOIN pg_catalog.pg_class c ON c.oid=a.attrelid
              JOIN pg_catalog.pg_namespace n ON n.oid=c.relnamespace
            WHERE n.nspname='public' AND c.relkind IN ('r','p') AND a.attnum>0 AND NOT a.attisdropped
              AND a.atttypid='pg_catalog.numeric'::regtype ORDER BY c.relname,a.attname
            """, db);
        await using var reader = await command.ExecuteReaderAsync();
        var count = 0;
        while (await reader.ReadAsync())
        {
            Assert.True(expected.TryGetValue((reader.GetString(0), reader.GetString(1)), out var type));
            Assert.Equal(type, reader.GetString(2));
            count++;
        }
        output.WriteLine("Verified test-database public numeric columns: {0}. Zero means schema coverage is absent, not validated persistence.", count);
    }
}
