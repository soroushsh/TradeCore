using System.Collections;
using System.Data;
using System.Data.Common;
using System.Numerics;

namespace TradeCore.Infrastructure.Persistence.ExactNumerics;

/// <summary>Meter before native decoding, then enforce exact magnitude before returning any
/// BigInteger, even in scalar projections. Socket/result buffering precedes this boundary and
/// is provider owned. The reservation covers PostgreSQL's full integral NUMERIC decode range.</summary>
internal sealed class ExactProviderDataReader(DbDataReader inner, ExactNumericPolicy policy) : DbDataReader
{
    private readonly Dictionary<int, BigInteger> integers = new();
    private bool Numeric(int ordinal) => inner.GetDataTypeName(ordinal) == "numeric";
    private bool NumericArray(int ordinal) => inner.GetDataTypeName(ordinal) == "numeric[]";
    private bool Protected(int ordinal) => Numeric(ordinal) || NumericArray(ordinal) || inner.GetDataTypeName(ordinal) is "numrange" or "nummultirange" or "numrange[]";
    private void Step() { ExactProviderOperation.Require(policy).FixedCost(); integers.Clear(); }
    private static NotSupportedException Untyped() => new("Integral NUMERIC requires the metered BigInteger reader.");

    public override T GetFieldValue<T>(int ordinal)
    {
        _ = ExactProviderOperation.Require(policy);
        if (NumericArray(ordinal))
        {
            if (typeof(T) != typeof(BigInteger[]) && typeof(T) != typeof(BigInteger?[])) throw Untyped();
            ExactProviderOperation.Require(policy).FixedCost();
            // GetFieldValue<Stream> is Npgsql's public raw binary-field stream. Do not
            // invoke its whole-array decoder before checking count/element headers.
            using var stream = inner.GetFieldValue<Stream>(ordinal);
            return (T)(object)ExactNumericArrays.ReadBinary(stream, typeof(T) == typeof(BigInteger?[]), policy);
        }
        if (typeof(T) == typeof(BigInteger))
        {
            if (integers.TryGetValue(ordinal, out var cached)) return (T)(object)cached;
            policy.BeforeNativeRead(); // before the driver constructs the coefficient
            var value = policy.Validate(inner.GetFieldValue<BigInteger>(ordinal));
            integers.Add(ordinal, value);
            return (T)(object)value;
        }
        if (Protected(ordinal)) throw Untyped();
        if (typeof(T) == typeof(string)) return (T)(object)GetString(ordinal);
        if (typeof(T) != typeof(bool) && typeof(T) != typeof(int) && typeof(T) != typeof(long) && typeof(T) != typeof(short) &&
            typeof(T) != typeof(byte) && typeof(T) != typeof(char) && typeof(T) != typeof(Guid) && typeof(T) != typeof(DateTime) && typeof(T) != typeof(DateTimeOffset))
            throw Untyped();
        return inner.GetFieldValue<T>(ordinal);
    }
    public override Task<T> GetFieldValueAsync<T>(int ordinal, CancellationToken cancellationToken = default)
    { cancellationToken.ThrowIfCancellationRequested(); return Task.FromResult(GetFieldValue<T>(ordinal)); }

    public override bool Read()
    {
        Step();
        try { return inner.Read(); } catch (Exception ex) { ExactProviderCommandInterceptor.RethrowDivision(ex); throw; }
    }
    public override async Task<bool> ReadAsync(CancellationToken cancellationToken)
    {
        Step();
        try { return await inner.ReadAsync(cancellationToken); }
        catch (Exception ex) { ExactProviderCommandInterceptor.RethrowDivision(ex); throw; }
    }
    public override bool NextResult() { Step(); return inner.NextResult(); }
    public override async Task<bool> NextResultAsync(CancellationToken cancellationToken)
    { Step(); return await inner.NextResultAsync(cancellationToken); }
    public override object GetValue(int ordinal) => throw Untyped();
    public override int GetValues(object[] values)
    { var count = Math.Min(values.Length, FieldCount); for (var i=0;i<count;i++) values[i]=GetValue(i); return count; }
    public override object GetProviderSpecificValue(int ordinal) => GetValue(ordinal);
    public override int GetProviderSpecificValues(object[] values) => GetValues(values);
    public override object this[int ordinal] => GetValue(ordinal);
    public override object this[string name] => GetValue(GetOrdinal(name));
    public override string GetString(int ordinal)
    {
        if (Protected(ordinal)) throw Untyped();
        var length = inner.GetChars(ordinal, 0, null, 0, 0);
        var operation = ExactProviderOperation.Require(policy);
        if(length>policy.Profile.Limits.InputBytes-operation.Budget.Usage.InputBytes)
            throw new Application.FinancialArithmetic.Capacity.CapacityExceededException("input-bytes");
        operation.Reserve(ExactProviderCosts.Codec(0, checked(4L * length), 0, policy.Profile.Limits) with {InputBytes=0});
        var value=inner.GetString(ordinal);
        _=ExactProviderEncoding.Measure(value,policy,false);
        return value;
    }
    public override decimal GetDecimal(int ordinal) => throw Untyped();
    public override double GetDouble(int ordinal) => throw Untyped();
    public override float GetFloat(int ordinal) => throw Untyped();
    public override bool GetBoolean(int ordinal) => Protected(ordinal) ? throw Untyped() : inner.GetBoolean(ordinal);
    public override byte GetByte(int ordinal) => Protected(ordinal) ? throw Untyped() : inner.GetByte(ordinal);
    public override char GetChar(int ordinal) => Protected(ordinal) ? throw Untyped() : inner.GetChar(ordinal);
    public override DateTime GetDateTime(int ordinal) => Protected(ordinal) ? throw Untyped() : inner.GetDateTime(ordinal);
    public override Guid GetGuid(int ordinal) => Protected(ordinal) ? throw Untyped() : inner.GetGuid(ordinal);
    public override short GetInt16(int ordinal) => Protected(ordinal) ? throw Untyped() : inner.GetInt16(ordinal);
    public override int GetInt32(int ordinal) => Protected(ordinal) ? throw Untyped() : inner.GetInt32(ordinal);
    public override long GetInt64(int ordinal) => Protected(ordinal) ? throw Untyped() : inner.GetInt64(ordinal);
    public override long GetBytes(int ordinal, long dataOffset, byte[]? buffer, int bufferOffset, int length)
        => throw Untyped();
    public override long GetChars(int ordinal, long dataOffset, char[]? buffer, int bufferOffset, int length)
        => throw Untyped();
    public override Stream GetStream(int ordinal) => throw Untyped();
    public override TextReader GetTextReader(int ordinal) => throw Untyped();
    public override bool IsDBNull(int ordinal) => inner.IsDBNull(ordinal);
    public override Task<bool> IsDBNullAsync(int ordinal, CancellationToken cancellationToken) => inner.IsDBNullAsync(ordinal, cancellationToken);
    public override string GetName(int ordinal) => inner.GetName(ordinal);
    public override int GetOrdinal(string name) => inner.GetOrdinal(name);
    public override string GetDataTypeName(int ordinal) => inner.GetDataTypeName(ordinal);
    public override Type GetFieldType(int ordinal) => inner.GetFieldType(ordinal);
    public override Type GetProviderSpecificFieldType(int ordinal) => inner.GetProviderSpecificFieldType(ordinal);
    public override int FieldCount => inner.FieldCount;
    public override int VisibleFieldCount => inner.VisibleFieldCount;
    public override int Depth => inner.Depth;
    public override bool HasRows => inner.HasRows;
    public override bool IsClosed => inner.IsClosed;
    public override int RecordsAffected => inner.RecordsAffected;
    public override DataTable? GetSchemaTable() => inner.GetSchemaTable();
    public override IEnumerator GetEnumerator() => new DbEnumerator(this, false);
    public override void Close() => inner.Close();
    protected override void Dispose(bool disposing) { if (disposing) inner.Dispose(); base.Dispose(disposing); }
    public override ValueTask DisposeAsync() => inner.DisposeAsync();
}
