using System.Security.Cryptography;
using System.Text.Json;
using TradeCore.Application.FinancialArithmetic.Reservations;
using TradeCore.Infrastructure.Persistence.G02;

namespace TradeCore.UnitTests;

// Detached deterministic protocol vectors, not admission, authentication, work sufficiency
// or durability evidence. The producer is Python struct/UUID code, independent of C#.
public sealed class RetentionCompanionGoldenTests
{
    private static Guid G(int n) => n == 0 ? Guid.Empty : Guid.Parse($"12345678-9abc-4def-8123-{n:x12}");
    private sealed record Fixture(EntryLifecycleState State, EntryLifecycleCommand Command,
        ProtectedDependencyFacts Facts, ReservationStageReceipt Admission, ReservationAmounts Grant);
    private static Fixture Create()
    {
        var identity = new ReservationIdentity(new(G(1), G(2), G(3)), G(4), G(5), G(6), G(7),
            new(G(8), G(9)), ExposureDirection.Long, ReservationPositionMode.OneWay, null);
        var origin = new DateTimeOffset(2026, 11, 30, 0, 0, 0, TimeSpan.Zero); var deadline = origin.AddMinutes(25);
        var receipt = ValidatedEntryReceipt.Create(identity, G(10), G(11), G(12), 7, origin, new(30, deadline));
        var epoch = new ReservationEpoch(G(13), G(14), 2, new string('A', 64));
        var order = new EntryOrderFacts(receipt, epoch, G(15), G(16), new(10));
        var grant = new ReservationAmounts(new(11), new(7), 3, 5);
        var state = new EntryLifecycleState(order, 3, G(17), EntryEligibilityEvaluator.Evaluate(receipt, deadline.AddTicks(1)),
            new([]), new([]), new([]), null, EntryCancellationKind.NotRequested, false, false, ReservationAmounts.Zero, ReservationAmounts.Zero);
        var facts = ProtectedDependencyFacts.Create(order, 1, G(21), true, deadline.AddTicks(1), 16384,
            [new("α\0e\u0301", G(15), G(16), Guid.Empty, "bucket", ProtectedDependencyState.Open, grant, 1, deadline)],
            [], [new("h", "", 1)], [0, 255, 1, 0]);
        var command = new EntryLifecycleCommand(G(18), G(19), G(20), order, 3, G(17), deadline.AddTicks(2), Dependency: new("offline-fixture", facts));
        var resource = new ReservationAccountState(identity, epoch, 1, G(10), grant, grant, ReservationAmounts.Zero, ReservationAmounts.Zero);
        var admission = new ReservationStageReceipt(new(G(10), identity, epoch, 0, Guid.Empty, ReservationChangeKind.Admit, grant), resource);
        return new(state, command, facts, admission, grant);
    }

    [Theory]
    [InlineData("state")]
    [InlineData("command")]
    [InlineData("missingFactsCommand")]
    [InlineData("admission")]
    [InlineData("originalPdrS1")]
    [InlineData("work")]
    [InlineData("result")]
    [InlineData("writeSet")]
    public void IndependentPythonBytesMatchTheClosedCSharpProducerAndReader(string name)
    {
        using var json = JsonDocument.Parse(File.ReadAllBytes(Path.Combine(AppContext.BaseDirectory, "Fixtures", "retention-companions-v1.json")));
        var vector = json.RootElement.GetProperty("vectors").GetProperty(name); var expected = Convert.FromBase64String(vector.GetProperty("base64").GetString()!);
        Assert.Equal(vector.GetProperty("length").GetInt32(), expected.Length);
        Assert.Equal(vector.GetProperty("sha256").GetString(), Convert.ToHexString(SHA256.HashData(expected)));
        var f = Create(); var work = new ProtectedDependencyWork(1, 2, 3, 4, 5, 6, 7, 8, 9, 10);
        var missing = f.Command with { Dependency = f.Command.Dependency! with { Facts = null } };
        var result = new RetentionRecordCodec.StoredResult(G(18), 1, 3, G(17), 1, G(21), f.Grant, work);
        var actual = name switch
        {
            "state" => RetentionRecordCodec.EncodeState(f.State),
            "command" => RetentionRecordCodec.EncodeCommand(f.Command),
            "missingFactsCommand" => RetentionRecordCodec.EncodeCommand(missing),
            "admission" => RetentionRecordCodec.EncodeAdmission(f.Admission),
            "originalPdrS1" => ProtectedDependencyPersistenceCodec.Encode(f.Facts),
            "work" => RetentionRecordCodec.EncodeWork(work),
            "writeSet" => RetentionRecordCodec.EncodeWriteSet(CreateWriteSet(f, work)),
            _ => RetentionRecordCodec.EncodeResult(result)
        };
        Assert.Equal(expected, actual);
        switch (name)
        {
            case "state": Assert.Equal(f.State, RetentionRecordCodec.DecodeState(expected)); break;
            case "command": Assert.Equal(f.Command, RetentionRecordCodec.DecodeCommand(expected)); break;
            case "missingFactsCommand": Assert.Equal(missing, RetentionRecordCodec.DecodeCommand(expected)); break;
            case "admission": Assert.Equal(f.Admission, RetentionRecordCodec.DecodeAdmission(expected)); break;
            case "originalPdrS1": Assert.Equal(f.Facts, ProtectedDependencyPersistenceCodec.Decode(expected, f.Facts.Order)); break;
            case "work": Assert.Equal(work, RetentionRecordCodec.DecodeWork(expected)); break;
            case "result": Assert.Equal(result, RetentionRecordCodec.DecodeResult(expected)); break;
            case "writeSet": Assert.Equal(expected, RetentionRecordCodec.EncodeWriteSet(RetentionRecordCodec.DecodeWriteSet(expected))); break;
        }
    }

    private static RetentionRecordCodec.WriteSet CreateWriteSet(Fixture f, ProtectedDependencyWork work)
    {
        RetentionRecordCodec.AuthorityTuple Authority(int account, int accountHead, int lifecycle, int lifecycleHead) =>
            new(1, 2, G(22), G(28), account, G(accountHead), 3, lifecycle, G(lifecycleHead), 4, G(23), 1, G(10), 1, G(21));
        var members=RetentionRecordCodec.CreateSealMembers(G(18));
        return new(f.State.Order.Receipt.Identity.Owner,G(18),"TCWE\0\x01"u8.ToArray(),RetentionRecordCodec.EncodeCommand(f.Command),
            RetentionRecordCodec.EncodeState(f.State),RetentionRecordCodec.EncodeState(f.State),Authority(2,17,3,17),Authority(3,18,4,18),members,work);
    }

    [Fact]
    public void WholeSetRejectsChangedOrderMalformedLengthsAndTrailingBytes()
    {
        var set = CreateWriteSet(Create(),new()); var bytes=RetentionRecordCodec.EncodeWriteSet(set);
        Assert.Throws<ArgumentException>(()=>RetentionRecordCodec.DecodeWriteSet([..bytes,0]));
        Assert.Throws<ArgumentException>(()=>RetentionRecordCodec.DecodeWriteSet(bytes[..^1]));
        Assert.Throws<ArgumentException>(()=>RetentionRecordCodec.EncodeWriteSet(set with { Members=set.Members.Reverse().ToArray() }));
        Assert.Throws<ArgumentException>(()=>RetentionRecordCodec.EncodeWriteSet(set with { BeforeAuthority=set.BeforeAuthority with { AccountVersion=-1 } }));
        var changed=bytes.ToArray(); Array.Fill(changed,(byte)255,69,4);
        Assert.Throws<ArgumentException>(()=>RetentionRecordCodec.DecodeWriteSet(changed));
    }

    [Fact]
    public void NegativeExcessiveOrMalformedWorkCannotBecomeAContinuedBudget()
    {
        var valid = RetentionRecordCodec.EncodeWork(new()); var bad = valid.ToArray(); bad[6] = 255; bad[13] = 255;
        Assert.Throws<ArgumentException>(() => RetentionRecordCodec.DecodeWork(bad));
        Assert.Throws<ArgumentException>(() => RetentionRecordCodec.EncodeWork(new(Bytes: 100001)));
        Assert.Throws<ArgumentException>(() => RetentionRecordCodec.EncodeWork(new(99999, Vectors: 1)));
        Assert.Throws<ArgumentException>(() => RetentionRecordCodec.DecodeWork(valid[..^1]));
    }
}
