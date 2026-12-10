using Npgsql;
using TradeCore.Infrastructure.Persistence.G02;
using static TradeCore.IntegrationTests.IsolatedM06Fixture;

namespace TradeCore.IntegrationTests;

[Collection("TradeCore isolated M06")]
public sealed class IsolatedM06SchemaAdmissionPostgresTests
{
    [Theory]
    [InlineData("tradecore_paper_test_runner",false)]
    [InlineData("tradecore_financial_test_service",false)]
    [InlineData("tradecore_financial_test_operator",false)]
    [InlineData("tradecore_paper_test_runner",true)]
    [InlineData("tradecore_financial_test_service",true)]
    [InlineData("tradecore_financial_test_operator",true)]
    public async Task SchemaCreateOrOwnershipCannotAdmitOrRevalidateAnIsolatedConnection(string login,bool ownership)
    {
        var schema="m06_admission_"+Guid.NewGuid().ToString("N");
        await using var existing=await IsolatedPaperTestConnection.OpenAsync(Target(login));
        await using var db=await BootstrapAsync();
        // Only a freshly named ordinary schema is created. No financial
        // object, system namespace, existing role or membership is rewritten.
        async Task Change(string sql)
        {
            // Fresh guarded ownership/identity readback before every change.
            await using var guard=await BootstrapAsync();
            await using var query=new NpgsqlCommand(sql,guard);
            await query.ExecuteNonQueryAsync();
        }
        await Change($"CREATE SCHEMA {schema} AUTHORIZATION tradecore_m06_bootstrap");
        try
        {
            // USAGE alone remains admissible and must not mask later CREATE.
            await Change($"GRANT USAGE ON SCHEMA {schema} TO {login}");
            await existing.VerifyAsync(null);
            if(ownership)
            {
                await Change($"ALTER SCHEMA {schema} OWNER TO {login}");
                await Change($"REVOKE CREATE ON SCHEMA {schema} FROM {login}");
            }
            else await Change($"GRANT CREATE ON SCHEMA {schema} TO {login}");
            await using(var capability=new NpgsqlCommand("""
                SELECT n.nspowner=(SELECT oid FROM pg_roles WHERE rolname=@login),
                  has_schema_privilege(@login,n.oid,'CREATE')
                FROM pg_namespace n WHERE n.nspname=@schema
                """,db))
            {
                capability.Parameters.AddWithValue("login",login);
                capability.Parameters.AddWithValue("schema",schema);
                await using var rows=await capability.ExecuteReaderAsync();
                Assert.True(await rows.ReadAsync());
                Assert.Equal(ownership,rows.GetBoolean(0));
                Assert.Equal(!ownership,rows.GetBoolean(1));
                Assert.False(await rows.ReadAsync());
            }
            // Collect both failures before asserting so the original-source
            // red run covers open and revalidation without leaving a connection.
            var revalidation=await Record.ExceptionAsync(()=>existing.VerifyAsync(null));
            var opening=await Record.ExceptionAsync(async()=>
            {
                await using var denied=await IsolatedPaperTestConnection.OpenAsync(Target(login));
            });
            Assert.IsType<InvalidOperationException>(revalidation);
            Assert.IsType<InvalidOperationException>(opening);
        }
        finally
        {
            if(ownership)await Change($"ALTER SCHEMA {schema} OWNER TO tradecore_m06_bootstrap");
            // No CASCADE; unexpected objects/dependencies stop cleanup safely.
            await Change($"DROP SCHEMA {schema}");
        }
        await existing.VerifyAsync(null);
        await using var restored=await IsolatedPaperTestConnection.OpenAsync(Target(login));
        await restored.VerifyAsync(null);
    }
}
