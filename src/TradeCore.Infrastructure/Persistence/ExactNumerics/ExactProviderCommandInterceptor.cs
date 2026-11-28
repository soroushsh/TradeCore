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
        operation.FixedCost(65536, 65536);
        if (command.CommandText.Length > policy.Profile.Limits.InputBytes)
            throw new Application.FinancialArithmetic.Capacity.CapacityExceededException("input-bytes");
        _ = ExactProviderEncoding.Measure(command.CommandText, policy, false);
        foreach (DbParameter parameter in command.Parameters)
        {
            if(parameter is NpgsqlParameter range &&
                (range.NpgsqlDbType & (NpgsqlDbType.Range | NpgsqlDbType.Multirange)) != 0 &&
                (range.NpgsqlDbType & ~(NpgsqlDbType.Array | NpgsqlDbType.Range | NpgsqlDbType.Multirange)) == NpgsqlDbType.Numeric)
                throw new NotSupportedException("Exact numeric ranges are unsupported.");
            if (parameter is NpgsqlParameter array && (array.NpgsqlDbType & NpgsqlDbType.Array) != 0 &&
                (array.NpgsqlDbType & ~NpgsqlDbType.Array) == NpgsqlDbType.Numeric)
            {
                // Snapshot/validate even raw caller-created parameters. Npgsql never sees
                // a mutable or unbounded enumerable after this point.
                if (parameter.Value is not (null or DBNull)) parameter.Value = ExactNumericArrays.Snapshot(parameter.Value, policy);
                continue;
            }
            if (parameter is NpgsqlParameter { NpgsqlDbType: NpgsqlDbType.Numeric } &&
                parameter.Value is not (BigInteger or DBNull))
                throw new NotSupportedException("Exact NUMERIC parameters require BigInteger components.");
            if (parameter.Value is BigInteger integer) policy.BeforeNativeWrite(integer);
            else if (parameter.Value is string text)
            {
                if (text.Length > policy.Profile.Limits.InputBytes) throw new Application.FinancialArithmetic.Capacity.CapacityExceededException("input-bytes");
                // Non-numeric raw text is not parsed here. Prepay its maximum UTF-8/UTF-16
                // encoding; the typed numeric converter never accepts a text fallback.
                _ = ExactProviderEncoding.Measure(text, policy, false);
            }
        }
        return policy;
    }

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
