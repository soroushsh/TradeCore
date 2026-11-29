using System.Data.Common;
using System.Data;
using System.Numerics;
using System.Reflection;
using System.Text;
using Npgsql;
using NpgsqlTypes;
using TradeCore.Application.FinancialArithmetic.Capacity;
using TradeCore.Infrastructure.Persistence.ExactNumerics;
using TradeCore.ProviderTests;

namespace TradeCore.UnitTests;

public sealed class ExactProviderParameterTests(Xunit.Abstractions.ITestOutputHelper output)
{
    private const string Sql = "SELECT octet_length(@payload::bytea) = 2000000 AS \"Value\"";
    // This is the production method called by both interceptor callbacks, not a
    // substitute validator. No connection, driver execution or secret loading.
    private static readonly Action<DbCommand, ExactNumericPolicy> Prepare =
        typeof(ExactFinancialDbContext).Assembly
            .GetType("TradeCore.Infrastructure.Persistence.ExactNumerics.ExactProviderCommandInterceptor", true)!
            .GetMethod("PrepareCommand", BindingFlags.Static | BindingFlags.NonPublic)!
            .CreateDelegate<Action<DbCommand, ExactNumericPolicy>>();

    private static ExactNumericPolicy Policy(long input = 2000, int count = 4)
        => new(new CapacityProfile("aud01-offline", 1, 256, "parameter-contract",
            "Offline parameter validation only.", ExactProviderFixture.Policy().Profile.Limits with { InputBytes = input }), count);

    [Theory]
    [InlineData(false)]
    [InlineData(true)]
    public void OriginalByteaCounterexampleRejectsBeforeDriver(bool generic)
    {
        var policy = Policy();
        using var operation = ExactProviderFixture.Operation(policy);
        var payload = new byte[2_000_000];
        using var command = new NpgsqlCommand(Sql);
        command.Parameters.Add(generic
            ? new NpgsqlParameter<byte[]>("payload", payload) { NpgsqlDbType = NpgsqlDbType.Bytea }
            : new NpgsqlParameter("payload", NpgsqlDbType.Bytea) { Value = payload });
        var before = operation.Budget.Usage;
        Assert.Throws<NotSupportedException>(() => Prepare(command, policy));
        Assert.Equal(CommandCost(before, policy), operation.Budget.Usage);
        Assert.Same(payload, command.Parameters[0].Value);
        Assert.Null(command.Connection);
    }

    [Theory]
    [InlineData("bytea-memory")] [InlineData("bytea-stream")]
    [InlineData("text-reader")] [InlineData("text-chars")]
    [InlineData("integer-array")] [InlineData("text-array")]
    [InlineData("bytea-array")] [InlineData("json")] [InlineData("jsonb")]
    [InlineData("jsonb-document")] [InlineData("composite")]
    [InlineData("numeric-range")] [InlineData("numeric-multirange")]
    [InlineData("integer-range")] [InlineData("integer-multirange")]
    [InlineData("range-array")] [InlineData("unknown")]
    [InlineData("custom-domain")] [InlineData("custom-text")]
    [InlineData("numeric-text")] [InlineData("numeric-decimal")]
    [InlineData("numeric-double")] [InlineData("numeric-float")]
    [InlineData("text-integer")] [InlineData("integer-bigint")]
    [InlineData("boolean-integer")] [InlineData("numeric-wrong-array")]
    [InlineData("numeric-enumerable")] [InlineData("numeric-matrix")]
    [InlineData("output")] [InlineData("untyped-null")]
    [InlineData("inferred-bytea")] [InlineData("inferred-json")]
    [InlineData("custom-numeric")] [InlineData("oversized-metadata")]
    public void UnsupportedShapesRejectWithOnlyCommandCharges(string scenario)
    {
        var policy = Policy();
        using var operation = ExactProviderFixture.Operation(policy);
        using var stream = new UnreadStream();
        using var reader = new StringReader("1");
        using var document = System.Text.Json.JsonDocument.Parse("{}");
        var enumerable = new Unenumerated();
        NpgsqlParameter parameter = scenario switch
        {
            "bytea-memory" => P(NpgsqlDbType.Bytea, new ReadOnlyMemory<byte>(new byte[10])),
            "bytea-stream" => P(NpgsqlDbType.Bytea, stream),
            "text-reader" => P(NpgsqlDbType.Text, reader),
            "text-chars" => P(NpgsqlDbType.Text, new[] { '1' }),
            "integer-array" => P(NpgsqlDbType.Array | NpgsqlDbType.Integer, new[] { 1 }),
            "text-array" => P(NpgsqlDbType.Array | NpgsqlDbType.Text, new[] { "1" }),
            "bytea-array" => P(NpgsqlDbType.Array | NpgsqlDbType.Bytea, new[] { new byte[1] }),
            "json" => P(NpgsqlDbType.Json, "{}"),
            "jsonb" => P(NpgsqlDbType.Jsonb, "{}"),
            "jsonb-document" => P(NpgsqlDbType.Jsonb, document),
            "composite" => new("payload", new { N = 1 }) { DataTypeName = "public.aud01_pair" },
            "numeric-range" => P(NpgsqlDbType.Range | NpgsqlDbType.Numeric, new NpgsqlRange<BigInteger>(1, 2)),
            "numeric-multirange" => P(NpgsqlDbType.Multirange | NpgsqlDbType.Numeric, new[] { new NpgsqlRange<BigInteger>(1, 2) }),
            "integer-range" => P(NpgsqlDbType.Range | NpgsqlDbType.Integer, new NpgsqlRange<int>(1, 2)),
            "integer-multirange" => P(NpgsqlDbType.Multirange | NpgsqlDbType.Integer, new[] { new NpgsqlRange<int>(1, 2) }),
            "range-array" => P(NpgsqlDbType.Array | NpgsqlDbType.Range | NpgsqlDbType.Numeric, new[] { new NpgsqlRange<BigInteger>(1, 2) }),
            "unknown" => P(NpgsqlDbType.Unknown, "1"),
            "custom-domain" => new("payload", BigInteger.One) { DataTypeName = "public.amount_domain" },
            "custom-text" => new("payload", "1") { DataTypeName = "public.text" },
            "numeric-text" => P(NpgsqlDbType.Numeric, "1"),
            "numeric-decimal" => P(NpgsqlDbType.Numeric, 1m),
            "numeric-double" => P(NpgsqlDbType.Numeric, 1d),
            "numeric-float" => P(NpgsqlDbType.Numeric, 1f),
            "text-integer" => P(NpgsqlDbType.Text, BigInteger.One),
            "integer-bigint" => P(NpgsqlDbType.Integer, BigInteger.One),
            "boolean-integer" => P(NpgsqlDbType.Boolean, 1),
            "numeric-wrong-array" => P(NpgsqlDbType.Numeric | NpgsqlDbType.Array, new[] { 1m }),
            "numeric-enumerable" => P(NpgsqlDbType.Numeric | NpgsqlDbType.Array, enumerable),
            "numeric-matrix" => P(NpgsqlDbType.Numeric | NpgsqlDbType.Array, new BigInteger[1, 1]),
            "output" => new("payload", NpgsqlDbType.Text) { Value = "1", Direction = ParameterDirection.Output },
            "untyped-null" => new("payload", (object?)null),
            "inferred-bytea" => new NpgsqlParameter<byte[]>("payload", new byte[2001]),
            "inferred-json" => new("payload", document),
            "custom-numeric" => new("payload", BigInteger.One) { DataTypeName = "public.numeric" },
            "oversized-metadata" => new("payload", "1") { DataTypeName = new string('x', 1000) },
            _ => throw new ArgumentOutOfRangeException(nameof(scenario))
        };
        using var command = Command(parameter);
        var before = operation.Budget.Usage;
        Assert.Throws<NotSupportedException>(() => Prepare(command, policy));
        Assert.Equal(CommandCost(before, policy), operation.Budget.Usage);
        Assert.Equal(0, stream.Reads);
        Assert.Equal(0, enumerable.Enumerations);
        Assert.Null(command.Connection);
    }

    [Theory]
    [InlineData(false)] [InlineData(true)]
    public void NumericScalarRetainsIndependentFullCost(bool generic)
    {
        var policy = Policy();
        using var operation = ExactProviderFixture.Operation(policy);
        using var command = Command(generic
            ? new NpgsqlParameter<BigInteger>("payload", -1) { NpgsqlDbType = NpgsqlDbType.Numeric }
            : P(NpgsqlDbType.Numeric, -BigInteger.One));
        var expected = NumericCost(CommandCost(operation.Budget.Usage, policy), policy);
        Prepare(command, policy);
        Assert.Equal(expected, operation.Budget.Usage);
        Assert.Equal(-BigInteger.One, command.Parameters[0].Value);
    }

    [Theory]
    [InlineData("array")] [InlineData("nullable-array")]
    [InlineData("list")] [InlineData("nullable-list")] [InlineData("generic-array")]
    public void NumericCollectionsRetainSnapshotAndFullCost(string shape)
    {
        var policy = Policy();
        using var operation = ExactProviderFixture.Operation(policy);
        object values = shape switch
        {
            "nullable-array" => new BigInteger?[] { 1, null },
            "nullable-list" => new List<BigInteger?> { 1, null },
            "list" => new List<BigInteger> { 1, -1 },
            _ => new BigInteger[] { 1, -1 }
        };
        using var command = Command(shape == "generic-array"
            ? new NpgsqlParameter<BigInteger[]>("payload", (BigInteger[])values) { NpgsqlDbType = NpgsqlDbType.Array | NpgsqlDbType.Numeric }
            : P(NpgsqlDbType.Array | NpgsqlDbType.Numeric, values));
        var expected = CommandCost(operation.Budget.Usage, policy);
        expected = expected with
        {
            Operations = expected.Operations + 3,
            EstimatedBytes = expected.EstimatedBytes + 4352 * policy.Profile.Limits.AllocationSafetyFactor,
            WorkUnits = expected.WorkUnits + 4352 * policy.Profile.Limits.WorkSafetyFactor,
            InputBytes = expected.InputBytes + 28
        };
        expected = NumericCost(expected, policy);
        if (!shape.StartsWith("nullable", StringComparison.Ordinal)) expected = NumericCost(expected, policy);
        Prepare(command, policy);
        Assert.Equal(expected, operation.Budget.Usage);
        Assert.NotSame(values, command.Parameters[0].Value);
        if (values is BigInteger[] array)
        {
            array[0] = 99;
            Assert.Equal(BigInteger.One, ((BigInteger[])command.Parameters[0].Value!)[0]);
        }
    }

    [Theory]
    [InlineData(NpgsqlDbType.Text, false)] [InlineData(NpgsqlDbType.Text, true)]
    [InlineData(NpgsqlDbType.Varchar, false)] [InlineData(NpgsqlDbType.Char, false)]
    [InlineData(NpgsqlDbType.Name, false)]
    public void StringsRetainStrictUtf8AndFullCost(NpgsqlDbType type, bool generic)
    {
        const string value = "é😀";
        var policy = Policy();
        using var operation = ExactProviderFixture.Operation(policy);
        using var command = Command(generic ? new NpgsqlParameter<string>("payload", value) { NpgsqlDbType = type } : P(type, value));
        var expected = TextCost(CommandCost(operation.Budget.Usage, policy), policy, value);
        Prepare(command, policy);
        Assert.Equal(expected, operation.Budget.Usage);
        Assert.Equal(value, command.Parameters[0].Value);
    }

    [Theory]
    [InlineData("bool")] [InlineData("short")] [InlineData("byte")]
    [InlineData("int")] [InlineData("long")] [InlineData("guid")]
    [InlineData("timestamp")] [InlineData("utc")]
    [InlineData("offset")] [InlineData("inferred-int")]
    [InlineData("inferred-text")] [InlineData("inferred-numeric")]
    [InlineData("catalog-numeric")] [InlineData("catalog-text")]
    [InlineData("inferred-array")] [InlineData("inferred-list")]
    public void ExistingBoundedAndInferredCarriersRemainSupported(string kind)
    {
        var policy = Policy();
        using var operation = ExactProviderFixture.Operation(policy);
        var parameter = kind switch
        {
            "bool" => P(NpgsqlDbType.Boolean, true),
            "short" => P(NpgsqlDbType.Smallint, (short)1),
            "byte" => P(NpgsqlDbType.Smallint, (byte)1),
            "int" => P(NpgsqlDbType.Integer, 1),
            "long" => P(NpgsqlDbType.Bigint, 1L),
            "guid" => P(NpgsqlDbType.Uuid, Guid.Empty),
            "timestamp" => P(NpgsqlDbType.Timestamp, DateTime.SpecifyKind(DateTime.UnixEpoch, DateTimeKind.Unspecified)),
            "utc" => P(NpgsqlDbType.TimestampTz, DateTime.UnixEpoch),
            "offset" => P(NpgsqlDbType.TimestampTz, DateTimeOffset.UnixEpoch),
            "inferred-int" => new("payload", 1),
            "inferred-text" => new("payload", "1"),
            "inferred-numeric" => new("payload", BigInteger.One),
            "catalog-numeric" => new("payload", BigInteger.One) { DataTypeName = "pg_catalog.numeric" },
            "catalog-text" => new("payload", "1") { DataTypeName = "pg_catalog.text" },
            "inferred-array" => new NpgsqlParameter<BigInteger[]>("payload", [BigInteger.One]),
            "inferred-list" => new("payload", new List<BigInteger> { BigInteger.One }),
            _ => throw new ArgumentOutOfRangeException(nameof(kind))
        };
        using var command = Command(parameter);
        output.WriteLine($"Synthetic case {kind}: enum={parameter.NpgsqlDbType}, name={parameter.DataTypeName ?? "<null>"}, carrier={parameter.Value?.GetType().Name}");
        var expected = CommandCost(operation.Budget.Usage, policy);
        if (parameter.Value is BigInteger) expected = NumericCost(expected, policy);
        if (parameter.Value is string text) expected = TextCost(expected, policy, text);
        if (kind is "inferred-array" or "inferred-list")
        {
            expected = expected with { Operations = expected.Operations + 2,
                EstimatedBytes = expected.EstimatedBytes + 4224 * policy.Profile.Limits.AllocationSafetyFactor,
                WorkUnits = expected.WorkUnits + 4224 * policy.Profile.Limits.WorkSafetyFactor,
                InputBytes = expected.InputBytes + 24 };
            expected = NumericCost(expected, policy);
        }
        Prepare(command, policy);
        Assert.Equal(expected, operation.Budget.Usage);
    }

    [Theory]
    [InlineData("numeric")] [InlineData("array")] [InlineData("text")]
    [InlineData("integer")] [InlineData("untyped-dbnull")]
    [InlineData("generic-text")] [InlineData("generic-numeric")]
    [InlineData("generic-array")]
    public void SupportedNullsRetainCommandOnlyCharges(string kind)
    {
        var policy = Policy();
        using var operation = ExactProviderFixture.Operation(policy);
        var parameter = kind switch
        {
            "numeric" => P(NpgsqlDbType.Numeric, DBNull.Value),
            "array" => P(NpgsqlDbType.Array | NpgsqlDbType.Numeric, DBNull.Value),
            "text" => P(NpgsqlDbType.Text, DBNull.Value),
            "integer" => P(NpgsqlDbType.Integer, DBNull.Value),
            "untyped-dbnull" => new("payload", DBNull.Value),
            "generic-text" => new NpgsqlParameter<string?>("payload", null) { NpgsqlDbType = NpgsqlDbType.Text },
            "generic-numeric" => new NpgsqlParameter<BigInteger?>("payload", null) { NpgsqlDbType = NpgsqlDbType.Numeric },
            "generic-array" => new NpgsqlParameter<BigInteger[]?>("payload", null) { NpgsqlDbType = NpgsqlDbType.Numeric | NpgsqlDbType.Array },
            _ => throw new ArgumentOutOfRangeException(nameof(kind))
        };
        using var command = Command(parameter);
        var expected = CommandCost(operation.Budget.Usage, policy);
        Prepare(command, policy);
        Assert.Equal(expected, operation.Budget.Usage);
    }

    [Theory]
    [InlineData(NpgsqlDbType.Bytea)] [InlineData(NpgsqlDbType.Json)] [InlineData(NpgsqlDbType.Jsonb)]
    [InlineData(NpgsqlDbType.Array | NpgsqlDbType.Integer)]
    [InlineData(NpgsqlDbType.Range | NpgsqlDbType.Numeric)]
    [InlineData(NpgsqlDbType.Unknown)]
    public void TypedNullCannotBypassRejectedFamily(NpgsqlDbType type)
    {
        var policy = Policy();
        using var operation = ExactProviderFixture.Operation(policy);
        using var command = Command(P(type, DBNull.Value));
        var expected = CommandCost(operation.Budget.Usage, policy);
        Assert.Throws<NotSupportedException>(() => Prepare(command, policy));
        Assert.Equal(expected, operation.Budget.Usage);
    }

    [Theory]
    [InlineData(-1)] [InlineData(0)] [InlineData(1)]
    public void CumulativeStringBoundaryRetainsEarlierCharges(int spare)
    {
        var policy = Policy();
        using var operation = ExactProviderFixture.Operation(policy);
        operation.Budget.ChargeResources(new(0, 0, 0, 0, 0, 0, 2000 - Sql.Length - 4 - spare, 0));
        using var command = Command(P(NpgsqlDbType.Text, "é"), P(NpgsqlDbType.Text, "é"));
        var expected = TextCost(CommandCost(operation.Budget.Usage, policy), policy, "é");
        if (spare < 0)
        {
            // One UTF-16 unit fits the remaining one byte, so scan prepayment
            // succeeds before the two-byte UTF8 scalar is rejected.
            expected = ScanCost(expected, policy, 1);
            Assert.Equal("input-bytes", Assert.Throws<CapacityExceededException>(() => Prepare(command, policy)).Resource);
        }
        else
        {
            expected = TextCost(expected, policy, "é");
            Prepare(command, policy);
        }
        Assert.Equal(expected, operation.Budget.Usage);
    }

    [Theory]
    [InlineData(-1)] [InlineData(0)] [InlineData(1)]
    public void CumulativeNumericBoundaryKeepsInspectionOnFailedNativeReservation(int spare)
    {
        var policy = Policy();
        using var operation = ExactProviderFixture.Operation(policy);
        operation.Budget.ChargeResources(new(0, 0, 0, 0, 0, 0, 2000 - Sql.Length - 36 - spare, 0));
        using var command = Command(P(NpgsqlDbType.Numeric, BigInteger.One), P(NpgsqlDbType.Numeric, BigInteger.One));
        var expected = NumericCost(CommandCost(operation.Budget.Usage, policy), policy);
        if (spare < 0)
        {
            expected = ComponentCost(expected, policy);
            Assert.Equal("input-bytes", Assert.Throws<CapacityExceededException>(() => Prepare(command, policy)).Resource);
        }
        else { expected = NumericCost(expected, policy); Prepare(command, policy); }
        Assert.Equal(expected, operation.Budget.Usage);
    }

    [Theory]
    [InlineData(-1)] [InlineData(0)] [InlineData(1)]
    public void CumulativeArrayBoundaryRetainsSnapshotAndInspectionCharges(int spare)
    {
        var policy = Policy();
        using var operation = ExactProviderFixture.Operation(policy);
        // Each one-element array reserves 24 framing bytes plus 18 native bytes.
        operation.Budget.ChargeResources(new(0, 0, 0, 0, 0, 0, 2000 - Sql.Length - 84 - spare, 0));
        using var command = Command(P(NpgsqlDbType.Array | NpgsqlDbType.Numeric, new BigInteger[] { 1 }),
            P(NpgsqlDbType.Array | NpgsqlDbType.Numeric, new BigInteger[] { 1 }));
        var expected = CommandCost(operation.Budget.Usage, policy);
        for (var i = 0; i < 2; i++)
        {
            expected = expected with { Operations = expected.Operations + 2,
                EstimatedBytes = expected.EstimatedBytes + 4224 * policy.Profile.Limits.AllocationSafetyFactor,
                WorkUnits = expected.WorkUnits + 4224 * policy.Profile.Limits.WorkSafetyFactor,
                InputBytes = expected.InputBytes + 24 };
            expected = i == 1 && spare < 0 ? ComponentCost(expected, policy) : NumericCost(expected, policy);
        }
        if (spare < 0)
            Assert.Equal("input-bytes", Assert.Throws<CapacityExceededException>(() => Prepare(command, policy)).Resource);
        else Prepare(command, policy);
        Assert.Equal(expected, operation.Budget.Usage);
    }

    [Theory]
    [InlineData("text")] [InlineData("array-count")] [InlineData("array-disabled")]
    [InlineData("numeric-bits")] [InlineData("malformed-text")]
    public void SupportedPayloadLimitsFailBeforeReturningToDriver(string kind)
    {
        var policy = Policy(count: kind == "array-disabled" ? 0 : 4);
        using var operation = ExactProviderFixture.Operation(policy);
        var parameter = kind switch
        {
            "text" => P(NpgsqlDbType.Text, new string('x', 2001)),
            "array-count" => P(NpgsqlDbType.Array | NpgsqlDbType.Numeric, new BigInteger[5]),
            "array-disabled" => P(NpgsqlDbType.Array | NpgsqlDbType.Numeric, new BigInteger[1]),
            "numeric-bits" => P(NpgsqlDbType.Numeric, BigInteger.One << 65536),
            _ => P(NpgsqlDbType.Text, "\ud800")
        };
        using var command = Command(parameter);
        var expected = CommandCost(operation.Budget.Usage, policy);
        if (kind == "array-disabled") Assert.Throws<NotSupportedException>(() => Prepare(command, policy));
        else if (kind == "numeric-bits") Assert.Throws<TradeCore.Application.FinancialArithmetic.ExactArithmeticLimitException>(() => Prepare(command, policy));
        else if (kind == "malformed-text")
        {
            expected = ScanCost(expected, policy, 1);
            Assert.Throws<FormatException>(() => Prepare(command, policy));
        }
        else Assert.Equal(kind == "text" ? "input-bytes" : "array-elements",
            Assert.Throws<CapacityExceededException>(() => Prepare(command, policy)).Resource);
        Assert.Equal(expected, operation.Budget.Usage);
    }

    [Fact]
    public void MissingArenaRejectsBeforeAnyParameterWork()
    {
        using var command = Command(P(NpgsqlDbType.Numeric, BigInteger.One));
        Assert.Throws<InvalidOperationException>(() => Prepare(command, Policy()));
    }

    private static NpgsqlParameter P(NpgsqlDbType type, object value) => new("payload", type) { Value = value };
    private static NpgsqlCommand Command(params NpgsqlParameter[] parameters)
    {
        var command = new NpgsqlCommand(Sql);
        for (var i = 0; i < parameters.Length; i++)
        {
            parameters[i].ParameterName = "p" + i;
            command.Parameters.Add(parameters[i]);
        }
        return command;
    }

    private static ResourceRequirements ComponentCost(ResourceRequirements before, ExactNumericPolicy policy)
        => before with { Operations = before.Operations + 1,
            EstimatedBytes = before.EstimatedBytes + 516 * policy.Profile.Limits.AllocationSafetyFactor,
            WorkUnits = before.WorkUnits + 516 * policy.Profile.Limits.WorkSafetyFactor };
    private static ResourceRequirements NumericCost(ResourceRequirements before, ExactNumericPolicy policy)
    {
        var component = ComponentCost(before, policy); // magnitude one: one bit
        return component with { Operations = component.Operations + 1,
            EstimatedBytes = component.EstimatedBytes + 65568 * policy.Profile.Limits.AllocationSafetyFactor,
            WorkUnits = component.WorkUnits + 65569 * policy.Profile.Limits.WorkSafetyFactor,
            InputBytes = component.InputBytes + 18 };
    }
    private static ResourceRequirements ScanCost(ResourceRequirements before, ExactNumericPolicy policy, int length)
        => before with { Operations = before.Operations + 1,
            EstimatedBytes = before.EstimatedBytes + (65536 + 128L * length) * policy.Profile.Limits.AllocationSafetyFactor,
            WorkUnits = before.WorkUnits + (65536 + 128L * length) * policy.Profile.Limits.WorkSafetyFactor };
    private static ResourceRequirements TextCost(ResourceRequirements before, ExactNumericPolicy policy, string text)
    {
        var scan = ScanCost(before, policy, text.Length);
        var bytes = Encoding.UTF8.GetByteCount(text);
        return scan with { Operations = scan.Operations + 1,
            EstimatedBytes = scan.EstimatedBytes + (65536 + 32L * bytes) * policy.Profile.Limits.AllocationSafetyFactor,
            WorkUnits = scan.WorkUnits + (65536 + 32L * bytes) * policy.Profile.Limits.WorkSafetyFactor,
            InputBytes = scan.InputBytes + bytes };
    }

    private sealed class UnreadStream : MemoryStream
    {
        public int Reads { get; private set; }
        public override int Read(byte[] buffer, int offset, int count) { Reads++; throw new InvalidOperationException("Payload read."); }
        public override int Read(Span<byte> buffer) { Reads++; throw new InvalidOperationException("Payload read."); }
    }
    private sealed class Unenumerated : IEnumerable<BigInteger>
    {
        public int Enumerations { get; private set; }
        public IEnumerator<BigInteger> GetEnumerator() { Enumerations++; throw new InvalidOperationException("Payload enumerated."); }
        System.Collections.IEnumerator System.Collections.IEnumerable.GetEnumerator() => GetEnumerator();
    }

    private static ResourceRequirements CommandCost(ResourceRequirements before, ExactNumericPolicy policy)
    {
        var limits = policy.Profile.Limits;
        // Independent formula: fixed command step plus UTF-16 scan prepayment
        // and actual ASCII SQL encoding. No parameter payload has been prepaid.
        var cost = 65536L + 65536 + 32L * (4L * Sql.Length) + 65536 + 32L * Sql.Length;
        return before with
        {
            Operations = before.Operations + 3,
            EstimatedBytes = before.EstimatedBytes + cost * limits.AllocationSafetyFactor,
            WorkUnits = before.WorkUnits + cost * limits.WorkSafetyFactor,
            InputBytes = before.InputBytes + Sql.Length
        };
    }
}
