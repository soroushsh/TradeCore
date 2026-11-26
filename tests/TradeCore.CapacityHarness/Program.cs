using System.Diagnostics;
using System.Globalization;
using System.Text.Json;
using TradeCore.Application.FinancialArithmetic;
using TradeCore.UnitTests;

// Offline test process only. No API, database, secrets, production provider or execution references.
if (args.Length is not (2 or 4) || args[0] is not ("realistic" or "adversarial"))
    throw new ArgumentException("Usage: <realistic|adversarial> <bits> [--write-image|--recover-image <temporary test image>]");
var kind = args[0]; var bits = int.Parse(args[1], CultureInfo.InvariantCulture);
if (bits < 32 || bits > 4096) throw new ArgumentOutOfRangeException(nameof(bits));
// Cold workload timing begins inside managed Main, after argument parsing. It excludes
// OS process creation and preceding CLR startup; subsequent workload/JIT work is included.
var baseline = GC.GetAllocatedBytesForCurrentThread(); var start = Stopwatch.GetTimestamp();
var result = CapacityPathWorkload.Run(kind, bits);
if (args.Length == 4)
{
    // This bounded TEST TRANSPORT is not a production persistence provider. The receiving
    // process derives trusted root/head independently from the deterministic fixture.
    var options = ExactJson.CreateOptions(new ExactInputLimits(25000, 112));
    options.UnmappedMemberHandling = System.Text.Json.Serialization.JsonUnmappedMemberHandling.Disallow;
    var maximumBytes = checked(result.Image.Events.Length * result.LastProfile.Limits.EvidenceBytesPerOperation + result.Image.Origin.Certificate.Evidence.BaseBytes);
    var transportBudget = new TradeCore.Application.FinancialArithmetic.Capacity.CapacityOperationBudget(result.LastProfile);
    transportBudget.ChargeInfrastructure(checked(65536 + 32 * maximumBytes), checked(65536 + 512 * maximumBytes));
    if (args[2] == "--write-image")
    {
        var json = JsonSerializer.SerializeToUtf8Bytes(result.Image, options);
        if (json.LongLength > maximumBytes) throw new InvalidOperationException("Test image quota.");
        using var stream = new FileStream(args[3], FileMode.CreateNew, FileAccess.Write, FileShare.None);
        stream.Write(json); stream.Flush(flushToDisk: true);
    }
    else if (args[2] == "--recover-image")
    {
        using var stream = new FileStream(args[3], FileMode.Open, FileAccess.Read, FileShare.Read);
        if (stream.Length > maximumBytes || stream.Length > Array.MaxLength) throw new InvalidOperationException("Test image quota.");
        var bytes = new byte[checked((int)stream.Length)]; stream.ReadExactly(bytes);
        if (stream.Position != stream.Length) throw new InvalidOperationException("Test image changed.");
        // Only the independently regenerated bounded fixture is admitted to this TEST
        // decoder. Do not expose Stage 1 JSON rational normalization as an unmetered
        // arbitrary-input recovery endpoint. A production decoder is outside Stage 2.1.
        var expectedBytes = JsonSerializer.SerializeToUtf8Bytes(result.Image, options);
        if (!bytes.AsSpan().SequenceEqual(expectedBytes)) throw new InvalidOperationException("Unexpected test image.");
        var image = JsonSerializer.Deserialize<TradeCore.Application.FinancialArithmetic.Capacity.ReservationJournalImage>(bytes, options)
            ?? throw new InvalidOperationException("Invalid test image.");
        var recoveredStore = new DeterministicReservationJournal(new(1));
        recoveredStore.Recover(image, result.Root, result.Head, result.Registry);
        var recovered = recoveredStore.Read(result.Root.ScopeId);
        if (recovered.Checkpoint.Digest != result.Head.HeadDigest) throw new InvalidOperationException("Recovery failed.");
        var fixture = CapacityPathWorkload.Fixture(kind, bits);
        var retry = new TradeCore.Application.FinancialArithmetic.Capacity.ReservationCoordinator(recoveredStore, result.Registry)
            .Consume(result.Root.ScopeId, new("partial-0", 0,
                TradeCore.Application.FinancialArithmetic.Capacity.ReservationAction.Reduce,
                fixture.First.Id, fixture.First.Version, fixture.Step, fixture.Price, fixture.Rate, 0, 0));
        if (retry.Status != TradeCore.Application.FinancialArithmetic.Capacity.ConsumptionStatus.Replay)
            throw new InvalidOperationException("Restart replay failed.");
        Console.WriteLine("RECOVERY-PROCESS-PASSED");
    }
    else throw new ArgumentException("Unknown test command.");
}
var allocated = GC.GetAllocatedBytesForCurrentThread() - baseline;
var elapsed = (Stopwatch.GetTimestamp() - start) * 1_000_000 / Stopwatch.Frequency;
using var process = Process.GetCurrentProcess(); process.Refresh();
Console.WriteLine($"PROCESS-ID {Environment.ProcessId}");
Console.WriteLine(string.Create(CultureInfo.InvariantCulture,
    $"ISOLATED,{kind},{bits},{elapsed},{allocated},{process.PeakWorkingSet64},{GC.GetTotalMemory(false)},{result.EstimatedBytes}"));
