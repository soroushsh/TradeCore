using System.Numerics;
using System.Reflection;
using System.Text;
using Microsoft.EntityFrameworkCore;
using Npgsql;
using TradeCore.Application.FinancialArithmetic.Capacity;
using TradeCore.Infrastructure.Persistence.ExactNumerics;
using TradeCore.ProviderTests;

namespace TradeCore.IntegrationTests;

// Preparation only: never opens a connection implicitly or initializes schema.
internal static class ExactProviderAcceptanceSupport
{
    internal static ExactNumericPolicy Policy(long input = 10000000, int version = 41)
        => new(new CapacityProfile("provider-acceptance-preparation", version, 256, "test-only",
            "SELECT-only synthetic arena; logical estimates, not production capacity.",
            ExactProviderFixture.Policy().Profile.Limits with { InputBytes = input }), 4);

    internal static ExactProbeContext Context(NpgsqlConnection connection, ExactNumericPolicy policy)
        => new(new DbContextOptionsBuilder().UseNpgsql(connection).Options, policy);

    internal static async Task<NpgsqlConnection> Open()
    {
        var connection = await PaperTestConnection.OpenVerifiedAsync(PaperTestConnection.CreateConfiguration());
        try
        {
            await using var cmd = new NpgsqlCommand("""
                SELECT current_database(), session_user, current_user, current_schema(),
                  current_setting('transaction_read_only'), current_setting('client_encoding')
                """, connection);
            await using var r = await cmd.ExecuteReaderAsync();
            Assert.True(await r.ReadAsync());
            Assert.Equal(PaperTestConnection.ExpectedDatabase, r.GetString(0));
            Assert.Equal(PaperTestConnection.ExpectedRunner, r.GetString(1));
            Assert.Equal(PaperTestConnection.ExpectedRunner, r.GetString(2));
            Assert.Equal("public", r.GetString(3)); Assert.Equal("on", r.GetString(4)); Assert.Equal("UTF8", r.GetString(5));
            return connection;
        }
        catch { await connection.DisposeAsync(); throw; }
    }

    // Fixed closed switch: no user-supplied identifier interpolation.
    internal static string TextSql(string type) => type switch
    {
        "varchar" => "SELECT @v::pg_catalog.varchar",
        "bpchar" => "SELECT @v::pg_catalog.bpchar",
        "name" => "SELECT @v::pg_catalog.name",
        _ => throw new ArgumentOutOfRangeException(nameof(type))
    };

    internal static string NativeName(string type) => type switch
    { "varchar" => "character varying", "bpchar" => "character", "name" => "name", _ => throw new ArgumentOutOfRangeException(nameof(type)) };

    internal static readonly ResourceRequirements Zero = new(0, 0, 0, 0, 0, 0, 0, 0);
    internal static ResourceRequirements Add(ResourceRequirements a, ResourceRequirements b) => new(
        Math.Max(a.StateBits,b.StateBits), Math.Max(a.IntermediateBits,b.IntermediateBits),
        checked(a.Operations+b.Operations), checked(a.GcdSteps+b.GcdSteps),
        checked(a.EstimatedBytes+b.EstimatedBytes), checked(a.WorkUnits+b.WorkUnits),
        checked(a.InputBytes+b.InputBytes), checked(a.OutputBytes+b.OutputBytes));
    internal static ResourceRequirements Fixed(ExactNumericPolicy p, long bytes = 512) => new(0,0,1,0,
        bytes*p.Profile.Limits.AllocationSafetyFactor, bytes*p.Profile.Limits.WorkSafetyFactor,0,0);
    internal static ResourceRequirements Text(ExactNumericPolicy p, long bytes) => new(0,0,1,0,
        (65536+32*bytes)*p.Profile.Limits.AllocationSafetyFactor,
        (65536+32*bytes)*p.Profile.Limits.WorkSafetyFactor,bytes,0);
    internal static ResourceRequirements ReadText(ResourceRequirements before, ExactNumericPolicy p, string text)
        => Add(Add(before,Fixed(p)),Text(p,Encoding.UTF8.GetByteCount(text)));

    // Read-only observation of actual authority/ambient state, not a substitute owner.
    private static readonly Type Op = typeof(ExactProviderOperation);
    private static readonly FieldInfo AuthorityField = Op.GetField("authority",BindingFlags.Instance|BindingFlags.NonPublic)!;
    private static readonly FieldInfo DisposedField = Op.GetField("disposed",BindingFlags.Instance|BindingFlags.NonPublic)!;
    internal static readonly AsyncLocal<ExactProviderOperation?> Ambient =
        (AsyncLocal<ExactProviderOperation?>)Op.GetField("Ambient",BindingFlags.Static|BindingFlags.NonPublic)!.GetValue(null)!;
    internal sealed record State(bool Disposed, bool Active, object Authority, ExactProviderOperation? Ambient, ResourceRequirements Usage);
    internal static State Read(ExactProviderOperation operation)
    {
        var authority = AuthorityField.GetValue(operation)!;
        var type = authority.GetType();
        lock(type.GetField("Gate",BindingFlags.Instance|BindingFlags.NonPublic)!.GetValue(authority)!)
            return new((bool)DisposedField.GetValue(operation)!,
                (bool)type.GetField("Active",BindingFlags.Instance|BindingFlags.NonPublic)!.GetValue(authority)!,
                authority,Ambient.Value,operation.Budget.Usage);
    }
    internal static void Wait(ManualResetEventSlim signal) => Assert.True(signal.Wait(TimeSpan.FromSeconds(30)));
    internal static Task Worker(Action action) => Task.Factory.StartNew(action,CancellationToken.None,
        TaskCreationOptions.LongRunning,TaskScheduler.Default);
}
