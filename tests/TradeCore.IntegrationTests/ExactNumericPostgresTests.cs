using System.Globalization;
using System.Numerics;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Storage;
using Npgsql;
using NpgsqlTypes;
using TradeCore.Application.FinancialArithmetic;
using TradeCore.Infrastructure.Persistence.ExactNumerics;
using TradeCore.ProviderTests;
using Xunit.Abstractions;

namespace TradeCore.IntegrationTests;

/// <summary>Real PostgreSQL SELECT-only tests. No EnsureCreated/Migrate/SaveChanges/table DDL,
/// test-data writes or temporary tables. Failure to verify the existing runner is a failure.</summary>
public class ExactNumericPostgresTests(ITestOutputHelper output)
{
    private sealed class Session(NpgsqlConnection connection, NpgsqlTransaction transaction) : IAsyncDisposable
    {
        internal NpgsqlConnection Connection { get; } = connection;
        internal NpgsqlTransaction Transaction { get; } = transaction;
        public async ValueTask DisposeAsync()
        { await Transaction.DisposeAsync(); await Connection.DisposeAsync(); }
    }

    private async Task<Session> Open()
    {
        var connection = await PaperTestConnection.OpenVerifiedAsync(PaperTestConnection.CreateConfiguration(), readOnly:true);
        NpgsqlTransaction? transaction = null;
        try
        {
            transaction = await connection.BeginTransactionAsync(System.Data.IsolationLevel.RepeatableRead);
            await using var command = new NpgsqlCommand("""
                SELECT current_database(), session_user, current_user, current_schema(),
                       current_setting('transaction_read_only'), current_setting('server_version')
                """, connection, transaction);
            await using var reader = await command.ExecuteReaderAsync(); Assert.True(await reader.ReadAsync());
            Assert.Equal("tradecore_paper_test",reader.GetString(0));
            Assert.Equal("tradecore_paper_test_runner",reader.GetString(1));
            Assert.Equal("tradecore_paper_test_runner",reader.GetString(2));
            Assert.Equal("public",reader.GetString(3)); Assert.Equal("on",reader.GetString(4));
            output.WriteLine("Verified dedicated restricted runner; schema=public; transaction_read_only=on; PostgreSQL="+reader.GetString(5));
            return new(connection,transaction);
        }
        catch { if(transaction is not null) await transaction.DisposeAsync(); await connection.DisposeAsync(); throw; }
    }

    [Theory]
    [InlineData(0)] [InlineData(1)] [InlineData(96)] [InlineData(256)]
    [InlineData(4096)] [InlineData(16384)] [InlineData(65536)]
    public async Task NativeBinaryAndTextNumericRoundTripsAtProfileBoundaries(int bits)
    {
        var p=ExactProviderFixture.Policy(); var positive=(BigInteger.One<<bits)-1;
        using var operation=ExactProviderFixture.Operation(p);
        await using var session=await Open();
        foreach(var sign in new[]{1,-1})
        {
            var n=p.Validate(sign*positive);
            await using var command=new NpgsqlCommand("SELECT $1::numeric, $1::numeric::text, pg_typeof($1)::text",session.Connection,session.Transaction);
            command.Parameters.Add(new NpgsqlParameter<BigInteger>{TypedValue=n,NpgsqlDbType=NpgsqlDbType.Numeric});
            await using var reader=await command.ExecuteReaderAsync(); Assert.True(await reader.ReadAsync());
            Assert.Equal(n,reader.GetFieldValue<BigInteger>(0));
            Assert.Equal(n,BigInteger.Parse(reader.GetString(1),CultureInfo.InvariantCulture));
            Assert.Equal(n,p.ParseComponent(reader.GetString(1))); Assert.Equal("numeric",reader.GetString(2));
        }
        output.WriteLine($"Exact signed native NUMERIC round trip; max vector bits={bits}.");
    }

    [Theory]
    [InlineData(0)] [InlineData(1)] [InlineData(96)] [InlineData(4096)] [InlineData(65536)]
    public async Task FullEfUnitAndRationalPipelineUsesOnlySelectExpressions(int bits)
    {
        var policy=ExactProviderFixture.Policy(); var n=(BigInteger.One<<bits)-1;
        using var operation=ExactProviderFixture.Operation(policy);
        await using var session=await Open();
        await using var db=new ExactProbeContext(new DbContextOptionsBuilder().UseNpgsql(session.Connection).Options,policy);
        await db.Database.UseTransactionAsync(session.Transaction);
        foreach(var sign in new[]{1,-1})
        {
            var value=sign*n;
            var ratio=new Rational(-value,n>3?n-2:3);
            var quantity=value/2; var money=-value; var coefficient=value-sign;
            var optional=new PriceUnits(sign*(n>>2));
            var row=await SelectRow(db,policy,value,ratio.Numerator,ratio.Denominator,
                quantityValue:quantity,moneyValue:money,coefficientValue:coefficient,optionalValue:optional);
            Assert.Equal(new PriceUnits(value),row.Price); Assert.Equal(new QuantityUnits(quantity),row.Quantity);
            Assert.Equal(new MoneyUnits(money),row.Money); Assert.Equal(coefficient,row.Coefficient);
            Assert.Equal(optional,row.OptionalPrice); Assert.Equal(ratio,row.Ratio.ToRational(policy));
            Assert.Equal(ratio.Numerator,row.Ratio.Numerator); Assert.Equal(ratio.Denominator,row.Ratio.Denominator);
        }
        Assert.Empty(db.ChangeTracker.Entries()); // no tracking/persistence side effects
    }

    // Every input parameter is created by its actual EF property type mapping. The result
    // goes through Npgsql BigInteger readers, EF converters and the ratio interceptor.
    private static Task<ExactProbeRow> SelectRow(ExactProbeContext db,ExactNumericPolicy policy,
        BigInteger value,BigInteger numerator,BigInteger denominator,bool invalidText=false,bool nullRequired=false,
        BigInteger? quantityValue=null,BigInteger? moneyValue=null,BigInteger? coefficientValue=null,PriceUnits? optionalValue=null,
        bool rawDenominator=false,bool rawPrice=false)
    {
        using var parameterFactory=new NpgsqlCommand();
        var root=db.Model.FindEntityType(typeof(ExactProbeRow))!;
        var ratio=root.FindComplexProperty("Ratio")!.ComplexType;
        object Parameter(string name,object? input,bool rational=false)
        {
            var property=rational?ratio.FindProperty(name)!:root.FindProperty(name)!;
            return property.GetRelationalTypeMapping().CreateParameter(parameterFactory,name,input);
        }
        object[] parameters=[Parameter("Price",new PriceUnits(rawPrice?0:value)),Parameter("Quantity",new QuantityUnits(quantityValue??value)),
            Parameter("Money",new MoneyUnits(moneyValue??value)),Parameter("Coefficient",coefficientValue??value),Parameter("OptionalPrice",optionalValue),
            Parameter("Numerator",numerator,true),Parameter("Denominator",rawDenominator?1:denominator,true)];
        // Explicit raw parameters simulate invalid external data on READ, bypassing only
        // test parameter construction; production converters/materialization remain active.
        if(rawDenominator) parameters[6]=new NpgsqlParameter<BigInteger>("Denominator",denominator){NpgsqlDbType=NpgsqlDbType.Numeric};
        if(rawPrice) parameters[0]=new NpgsqlParameter<BigInteger>("Price",value){NpgsqlDbType=NpgsqlDbType.Numeric};
        var price=invalidText?"'1.0000000000000000000000000001'::numeric":nullRequired?"NULL::numeric":"{0}::numeric";
        // Only fixed test-controlled SQL tokens above. All financial operands are parameters.
        var sql="SELECT 1::integer AS \"Id\", "+price+" AS \"Price\", {1}::numeric AS \"Quantity\", "+
            "{2}::numeric AS \"Money\", {3}::numeric AS \"Coefficient\", {4}::numeric AS \"OptionalPrice\", "+
            "{5}::numeric AS \"Ratio_Numerator\", {6}::numeric AS \"Ratio_Denominator\"";
        return db.Set<ExactProbeRow>().FromSqlRaw(sql,parameters).AsNoTracking().SingleAsync();
    }

    [Theory]
    [InlineData("en-US")] [InlineData("fa-IR")]
    public async Task SmallestBookUnitAndNominalScaleAreExact(string culture)
    {
        var previous=CultureInfo.CurrentCulture;
        try
        {
            CultureInfo.CurrentCulture=CultureInfo.GetCultureInfo(culture);
            await using var session=await Open();
            await using var db=new ExactProbeContext(new DbContextOptionsBuilder().UseNpgsql(session.Connection).Options,ExactProviderFixture.Policy());
            using var operation=ExactProviderFixture.Operation(db.NumericPolicy);
            await db.Database.UseTransactionAsync(session.Transaction);
            var row=await SelectRow(db,db.NumericPolicy,1,1,3);
            Assert.Equal(BigInteger.One,row.Money.Value); Assert.Equal(BigInteger.One,row.Price.Value);
            Assert.Equal(BigInteger.One,row.Quantity.Value); Assert.Equal(new Rational(1,3),row.Ratio.ToRational(db.NumericPolicy));
            await using var command=new NpgsqlCommand("SELECT ($1::numeric * 1e-112::numeric)::text",session.Connection,session.Transaction);
            command.Parameters.Add(new NpgsqlParameter<BigInteger>{TypedValue=row.Money.Value,NpgsqlDbType=NpgsqlDbType.Numeric});
            var nominal=(string)(await command.ExecuteScalarAsync())!;
            Assert.Equal("0."+new string('0',111)+"1",nominal);
            Assert.Equal(BigInteger.One,MoneyUnits.ParseNominal(nominal,new(113,112)).Value);
        }
        finally{CultureInfo.CurrentCulture=previous;}
    }

    [Theory]
    [InlineData("1.1")] [InlineData("-1.1")] [InlineData("NaN")]
    [InlineData("Infinity")] [InlineData("-Infinity")]
    [InlineData("0.0000000000000000000000000000000000000001")]
    public async Task NativeReadRejectsFractionsAndSpecialValuesInsteadOfTruncating(string value)
    {
        await using var session=await Open();
        await using var command=new NpgsqlCommand("SELECT $1::numeric",session.Connection,session.Transaction);
        command.Parameters.Add(new NpgsqlParameter<string>{TypedValue=value,NpgsqlDbType=NpgsqlDbType.Text});
        await using var reader=await command.ExecuteReaderAsync(); Assert.True(await reader.ReadAsync());
        Assert.Throws<InvalidCastException>(()=>reader.GetFieldValue<BigInteger>(0));
    }

    [Theory]
    [InlineData("1.000",1)] [InlineData("-100.000",-100)] [InlineData("0.000",0)]
    public async Task NativeIntegralValuesWithTrailingZeroScalePreserveValue(string value,int expected)
    {
        await using var session=await Open();
        await using var command=new NpgsqlCommand("SELECT $1::numeric",session.Connection,session.Transaction);
        command.Parameters.Add(new NpgsqlParameter<string>{TypedValue=value,NpgsqlDbType=NpgsqlDbType.Text});
        await using var reader=await command.ExecuteReaderAsync(); Assert.True(await reader.ReadAsync());
        Assert.Equal(new BigInteger(expected),reader.GetFieldValue<BigInteger>(0));
    }

    [Theory]
    [InlineData(false)] [InlineData(true)]
    public async Task EfMaterializationRejectsFractionAndRequiredNull(bool requiredNull)
    {
        await using var session=await Open();
        await using var db=new ExactProbeContext(new DbContextOptionsBuilder().UseNpgsql(session.Connection).Options,ExactProviderFixture.Policy());
        using var operation=ExactProviderFixture.Operation(db.NumericPolicy);
        await db.Database.UseTransactionAsync(session.Transaction);
        await Assert.ThrowsAsync<InvalidCastException>(()=>SelectRow(db,db.NumericPolicy,1,1,3,!requiredNull,requiredNull));
    }

    [Theory]
    [InlineData(2,4)] [InlineData(0,2)]
    public async Task EntireNoncanonicalRationalRejectsDuringEfMaterialization(int n,int d)
    {
        await using var session=await Open();
        await using var db=new ExactProbeContext(new DbContextOptionsBuilder().UseNpgsql(session.Connection).Options,ExactProviderFixture.Policy());
        using var operation=ExactProviderFixture.Operation(db.NumericPolicy);
        await db.Database.UseTransactionAsync(session.Transaction);
        await Assert.ThrowsAsync<ArgumentException>(()=>SelectRow(db,db.NumericPolicy,1,n,d));
    }

    [Theory]
    [InlineData(0)] [InlineData(-1)]
    public async Task InvalidExternalDenominatorRejectsOnRead(int denominator)
    {
        await using var session=await Open();
        await using var db=new ExactProbeContext(new DbContextOptionsBuilder().UseNpgsql(session.Connection).Options,ExactProviderFixture.Policy());
        using var operation=ExactProviderFixture.Operation(db.NumericPolicy);
        await db.Database.UseTransactionAsync(session.Transaction);
        await Assert.ThrowsAsync<ArgumentException>(()=>SelectRow(db,db.NumericPolicy,1,1,denominator,rawDenominator:true));
    }

    [Fact]
    public async Task OversizedExternalNumericRejectsAtEfReadBoundary()
    {
        await using var session=await Open();
        await using var db=new ExactProbeContext(new DbContextOptionsBuilder().UseNpgsql(session.Connection).Options,ExactProviderFixture.Policy());
        using var operation=ExactProviderFixture.Operation(db.NumericPolicy);
        await db.Database.UseTransactionAsync(session.Transaction);
        await Assert.ThrowsAsync<ExactArithmeticLimitException>(()=>SelectRow(db,db.NumericPolicy,
            BigInteger.One<<db.NumericPolicy.MaximumBits,1,1,quantityValue:1,moneyValue:1,coefficientValue:1,rawPrice:true));
    }
}
