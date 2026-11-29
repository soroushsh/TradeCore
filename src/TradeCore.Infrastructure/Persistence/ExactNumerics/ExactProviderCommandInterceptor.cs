using System.Data;
using System.Data.Common;
using System.Numerics;
using Microsoft.EntityFrameworkCore.Diagnostics;
using Npgsql;
using NpgsqlTypes;

namespace TradeCore.Infrastructure.Persistence.ExactNumerics;

/// <summary>Enforces a pinned arena before driver encoding and wraps every EF reader,
/// including scalar/complex/DTO projections. Server read-only protection is still required.</summary>
internal sealed class ExactProviderCommandInterceptor : DbCommandInterceptor
{
    internal static readonly ExactProviderCommandInterceptor Instance = new();
    private ExactProviderCommandInterceptor() { }

    private static ExactNumericPolicy Prepare(DbCommand command, DbContextEventData eventData)
    {
        var policy = (eventData.Context as ExactFinancialDbContext)?.NumericPolicy
            ?? throw new InvalidOperationException("Exact provider context required.");
        var operation = ExactProviderOperation.Require(policy);
        // Raw text decoding below is explicitly UTF-8. Verify negotiated session
        // metadata, without executing SQL or changing any connection setting.
        if(command.Connection is not NpgsqlConnection connection ||
            !connection.PostgresParameters.TryGetValue("client_encoding",out var encoding) || encoding!="UTF8")
            throw new NotSupportedException("Exact provider requires UTF8 transport.");
        PrepareCommand(command, policy);
        return policy;
    }

    // Shared by both execution callbacks; kept separate from negotiated connection
    // metadata so offline regressions exercise the actual pre-driver boundary.
    internal static void PrepareCommand(DbCommand command, ExactNumericPolicy policy)
    {
        var operation = ExactProviderOperation.Require(policy);
        operation.FixedCost(65536, 65536);
        if (command.CommandText.Length > policy.Profile.Limits.InputBytes)
            throw new Application.FinancialArithmetic.Capacity.CapacityExceededException("input-bytes");
        _ = ExactProviderEncoding.Measure(command.CommandText, policy, false);
        foreach (DbParameter parameter in command.Parameters)
        {
            if (parameter is not NpgsqlParameter native || native.Direction != ParameterDirection.Input)
                throw new NotSupportedException("Exact provider requires input Npgsql parameters.");
            var value = native.Value;
            var name = native.DataTypeName;
            // Bound explicit metadata before Npgsql's enum getter parses it.
            if (name?.Length > 40)
                throw new NotSupportedException("Unsupported exact provider parameter type.");
            var type = native.NpgsqlDbType;
            // Npgsql supports an untyped DBNull (unspecified server type). A bare
            // CLR null without inferred/explicit metadata has no driver contract.
            if (type == NpgsqlDbType.Unknown && name is null && value is DBNull) continue;
            // Before a data source initializes Npgsql's inference resolver, these
            // public getters can report Unknown/null for ordinary CLR values.
            // Pin only the same supported carriers; never infer from a custom name.
            if (type == NpgsqlDbType.Unknown && name is null) type = InferredType(value);
            if (!SupportedName(name, type))
                throw new NotSupportedException("Unsupported exact provider parameter type.");
            if (type == (NpgsqlDbType.Array | NpgsqlDbType.Numeric))
            {
                // Snapshot/validate even raw caller-created parameters. Npgsql never sees
                // a mutable or unbounded enumerable after this point.
                if (value is not (null or DBNull)) native.Value = ExactNumericArrays.Snapshot(value, policy);
                native.NpgsqlDbType = type;
                continue;
            }
            // NULL has no value payload; retain the existing command-level charge.
            // Unsupported type metadata is rejected above even for NULL values.
            if (value is null or DBNull) continue;
            if (type == NpgsqlDbType.Numeric && value is BigInteger integer)
                policy.BeforeNativeWrite(integer);
            else if (type is NpgsqlDbType.Text or NpgsqlDbType.Varchar or NpgsqlDbType.Char or NpgsqlDbType.Name && value is string text)
            {
                if (text.Length > policy.Profile.Limits.InputBytes) throw new Application.FinancialArithmetic.Capacity.CapacityExceededException("input-bytes");
                // Non-numeric raw text is not parsed here. Prepay its maximum UTF-8/UTF-16
                // encoding; the typed numeric converter never accepts a text fallback.
                _ = ExactProviderEncoding.Measure(text, policy, false);
            }
            else if (!SupportedFixedValue(type, value))
                throw new NotSupportedException("Exact provider parameter metadata and CLR carrier must match.");
            native.NpgsqlDbType = type;
        }
    }

    private static NpgsqlDbType InferredType(object? value) => value switch
    {
        BigInteger => NpgsqlDbType.Numeric,
        BigInteger[] or BigInteger?[] or List<BigInteger> or List<BigInteger?> => NpgsqlDbType.Array | NpgsqlDbType.Numeric,
        string => NpgsqlDbType.Text,
        bool => NpgsqlDbType.Boolean,
        short or byte => NpgsqlDbType.Smallint,
        int => NpgsqlDbType.Integer,
        long => NpgsqlDbType.Bigint,
        Guid => NpgsqlDbType.Uuid,
        DateTime date => date.Kind == DateTimeKind.Utc ? NpgsqlDbType.TimestampTz : NpgsqlDbType.Timestamp,
        DateTimeOffset => NpgsqlDbType.TimestampTz,
        _ => NpgsqlDbType.Unknown
    };

    private static bool SupportedName(string? name, NpgsqlDbType type)
    {
        // Reject domains/composites/custom schemas rather than resolving or
        // trusting an unqualified suffix. Npgsql's inferred names are checked too.
        if (name?.Length > 40) return false;
        var bare = name.AsSpan();
        if (bare.StartsWith("pg_catalog.", StringComparison.Ordinal)) bare = bare[11..];
        return type switch
        {
            NpgsqlDbType.Numeric => name is null || bare is "numeric" or "decimal",
            NpgsqlDbType.Array | NpgsqlDbType.Numeric => name is null || bare is "numeric[]" or "_numeric",
            NpgsqlDbType.Text => name is null || bare is "text",
            NpgsqlDbType.Varchar => name is null || bare is "varchar" or "character varying",
            NpgsqlDbType.Char => name is null || bare is "bpchar" or "character",
            NpgsqlDbType.Name => name is null || bare is "name",
            NpgsqlDbType.Boolean => name is null || bare is "bool" or "boolean",
            NpgsqlDbType.Smallint => name is null || bare is "int2" or "smallint",
            NpgsqlDbType.Integer => name is null || bare is "int4" or "integer",
            NpgsqlDbType.Bigint => name is null || bare is "int8" or "bigint",
            NpgsqlDbType.Uuid => name is null || bare is "uuid",
            NpgsqlDbType.Timestamp => name is null || bare is "timestamp" or "timestamp without time zone",
            NpgsqlDbType.TimestampTz => name is null || bare is "timestamptz" or "timestamp with time zone",
            _ => false
        };
    }

    // These bounded, non-financial primitives already belong to the isolated
    // reader/query contract. Command overhead covers their constant-size work.
    private static bool SupportedFixedValue(NpgsqlDbType type, object value) => type switch
    {
        NpgsqlDbType.Boolean => value is bool,
        NpgsqlDbType.Smallint => value is short or byte,
        NpgsqlDbType.Integer => value is int,
        NpgsqlDbType.Bigint => value is long,
        NpgsqlDbType.Uuid => value is Guid,
        NpgsqlDbType.Timestamp => value is DateTime,
        NpgsqlDbType.TimestampTz => value is DateTime or DateTimeOffset,
        _ => false
    };

    public override InterceptionResult<DbDataReader> ReaderExecuting(DbCommand command, CommandEventData eventData,
        InterceptionResult<DbDataReader> result) { Prepare(command, eventData); return result; }
    public override ValueTask<InterceptionResult<DbDataReader>> ReaderExecutingAsync(DbCommand command,
        CommandEventData eventData, InterceptionResult<DbDataReader> result, CancellationToken cancellationToken = default)
    { Prepare(command, eventData); return new(result); }

    public override DbDataReader ReaderExecuted(DbCommand command, CommandExecutedEventData eventData, DbDataReader result)
        => new ExactProviderDataReader(result, ((ExactFinancialDbContext)eventData.Context!).NumericPolicy);
    public override ValueTask<DbDataReader> ReaderExecutedAsync(DbCommand command, CommandExecutedEventData eventData,
        DbDataReader result, CancellationToken cancellationToken = default)
        => new(ReaderExecuted(command, eventData, result));

    public override void CommandFailed(DbCommand command, CommandErrorEventData eventData) => RethrowDivision(eventData.Exception);
    public override Task CommandFailedAsync(DbCommand command, CommandErrorEventData eventData, CancellationToken cancellationToken = default)
    { RethrowDivision(eventData.Exception); return Task.CompletedTask; }

    internal static void RethrowDivision(Exception error)
    {
        if (error is PostgresException { SqlState: PostgresErrorCodes.DivisionByZero })
            throw new DivideByZeroException("Exact integer division by zero.");
    }

    public override InterceptionResult<int> NonQueryExecuting(DbCommand command, CommandEventData eventData, InterceptionResult<int> result)
        => throw new NotSupportedException("Exact provider non-query execution is not authorized.");
    public override ValueTask<InterceptionResult<int>> NonQueryExecutingAsync(DbCommand command, CommandEventData eventData,
        InterceptionResult<int> result, CancellationToken cancellationToken = default)
        => throw new NotSupportedException("Exact provider non-query execution is not authorized.");
    public override InterceptionResult<object> ScalarExecuting(DbCommand command, CommandEventData eventData, InterceptionResult<object> result)
        => throw new NotSupportedException("Use a typed exact provider query, not an untyped scalar command.");
    public override ValueTask<InterceptionResult<object>> ScalarExecutingAsync(DbCommand command, CommandEventData eventData,
        InterceptionResult<object> result, CancellationToken cancellationToken = default)
        => throw new NotSupportedException("Use a typed exact provider query, not an untyped scalar command.");
}
