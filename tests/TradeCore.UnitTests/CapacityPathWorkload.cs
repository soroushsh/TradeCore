using System.Numerics;
using TradeCore.Application.FinancialArithmetic;
using TradeCore.Application.FinancialArithmetic.Capacity;

namespace TradeCore.UnitTests;

/// <summary>Shared deterministic workload for xUnit and the isolated offline benchmark process.
/// No xUnit, database, runtime DI or execution dependency.</summary>
internal static class CapacityPathWorkload
{
    internal sealed record Result(long EstimatedBytes, long WorkUnits, long ActualEvidenceBytes,
        ReservationJournalImage Image, AdmissionEnvelope Root, RecoveryExpectation Head,
        CapacityProfileRegistry Registry, CapacityProfile LastProfile);

    internal static (CapacityProfile First, CapacityProfile Second, AdmissionEnvelope Envelope, BigInteger Step,
        BigInteger Price, BigInteger Rate) Fixture(string kind, int bits)
    {
        var v = BigInteger.Pow(10, 28); var book = BigInteger.Pow(10, 112);
        var limits = new CapacityLimits(65536, 65536, 65536, 65536, 10_000_000, 20_000_000,
            1_000_000_000_000, 10_000_000, 10_000_000, long.MaxValue, 1_000_000,
            BigInteger.One << 240, BigInteger.One << 200, 2_000_000, 2, 2, 128, 2_000_000);
        // Rebase multiplies the denominator by quantity and adds an integral 10^28
        // entry notional. Reserve bits for both exact products in the next anchor.
        var k = kind == "realistic" ? 512 : bits + 128;
        CapacityProfile Profile(int version) => new("offline-path", version, k, "stage21-release-v2",
            "Synthetic calibration only; linear USDT, bounded IDs, one fill per operation, retained history.", limits);
        var p1 = Profile(1); var p2 = Profile(2);
        var side = bits % 2 == 0 ? AllocationSide.Long : AllocationSide.Short;
        BigInteger step, price, rate, multiplier, margin, wallet, funding; Rational cost, gross;
        if (kind == "realistic")
        {
            step = v; price = 35 * BigInteger.Pow(10, 20); rate = 4 * BigInteger.Pow(10, 24);
            multiplier = v;
            cost = new Rational(price * (64 * step) * multiplier * v); gross = default;
            margin = cost.Numerator / 2; wallet = 1000 * book; funding = 1_000_000 * book;
        }
        else if (kind == "adversarial")
        {
            step = 1; price = 1; rate = 1; multiplier = 1;
            var n = (BigInteger.One << bits) - 1;
            cost = new Rational(n, n - 2); gross = cost * (int)side - new Rational(1);
            margin = 10; wallet = BigInteger.Pow(10, 90); funding = BigInteger.Pow(10, 100);
        }
        else throw new ArgumentException("Unknown offline workload.");
        var e = new AdmissionEnvelope("path-" + kind, new(side, new(64 * step), cost, gross),
            1, step, 2 * price, multiplier, rate, margin, wallet, funding, 0, 0, 0, 0, 0,
            (BigInteger.One << 256) - 1);
        return (p1, p2, e, step, price, rate);
    }

    internal static Result Run(string kind, int bits)
    {
        var (p1, p2, e, step, price, rate) = Fixture(kind, bits);
        var admitted = new CapacityAdmissionEvaluator().Evaluate(p1, e);
        var c = admitted.Certificate ?? throw new InvalidOperationException(admitted.Result);
        _ = c.ToCanonicalString(p1);
        var registry = new CapacityProfileRegistry([p1, p2]);
        if (!new CapacityCertificateVerifier(registry).Verify(c, e).Valid) throw new InvalidOperationException("Verification failed.");
        var store = new DeterministicReservationJournal(new(1)); var service = new ReservationCoordinator(store, registry);
        if (!service.Initialize(c, e)) throw new InvalidOperationException("Initialization failed.");
        var version = BigInteger.Zero;
        for (var i = 0; i < 4; i++) Reduce(p1, "partial-" + i, step);
        var growth = new ReservationCommand("rebase", version, ReservationAction.Rebase, p2.Id, p2.Version,
            2 * step, 0, 0, price * (2 * step) * e.MultiplierUnits * BigInteger.Pow(10, 28), e.MarginUnits);
        var rebased = service.Consume(e.ScopeId, growth);
        if (rebased.Status != ConsumptionStatus.Committed) throw new InvalidOperationException("Rebase: " + rebased.Result);
        version++;
        for (var i = 0; i < 2; i++) Reduce(p2, "after-rebase-" + i, step);
        Reduce(p2, "full-close", 60 * step);
        var current = store.Read(e.ScopeId);
        if (current.Checkpoint.ClosedQuantity != current.Certificate.Envelope.Anchor.Quantity.Value)
            throw new InvalidOperationException("Not flat.");
        var image = store.Export(e.ScopeId, new(p2)); var head = DeterministicReservationJournal.Head(current);
        var fresh = new DeterministicReservationJournal(new(1)); fresh.Recover(image, e, head, registry);
        if (fresh.Read(e.ScopeId) != current) throw new InvalidOperationException("Recovery mismatch.");
        var replay = new ReservationCoordinator(fresh, registry).Consume(e.ScopeId,
            new("partial-0", 0, ReservationAction.Reduce, p1.Id, p1.Version, step, price, rate, 0, 0));
        if (replay.Status != ConsumptionStatus.Replay) throw new InvalidOperationException("Replay failed.");
        long actualEvidence = System.Text.Encoding.UTF8.GetByteCount(image.Origin.CanonicalCertificate) +
            System.Text.Encoding.UTF8.GetByteCount(image.Origin.CanonicalCheckpoint);
        foreach (var entry in image.Events) actualEvidence += System.Text.Encoding.UTF8.GetByteCount(entry.CanonicalEvidence);
        if (actualEvidence > current.Checkpoint.EvidenceCharged) throw new InvalidOperationException("Evidence underestimated.");
        // 4 setup operations + 8 consumption operations + 8 replayed recovery operations,
        // plus export/replay allowance. Each requirement already includes full codec/index work.
        var bytes = checked(24 * Math.Max(c.CloseRequirements.EstimatedBytes, current.Certificate.CloseRequirements.EstimatedBytes));
        var work = checked(24 * Math.Max(c.CloseRequirements.WorkUnits, current.Certificate.CloseRequirements.WorkUnits));
        return new(bytes, work, actualEvidence, image, e, head, registry, p2);

        void Reduce(CapacityProfile p, string id, BigInteger quantity)
        {
            var result = service.Consume(e.ScopeId, new(id, version, ReservationAction.Reduce, p.Id, p.Version,
                quantity, price, rate, 0, 0));
            if (result.Status != ConsumptionStatus.Committed) throw new InvalidOperationException(id + ": " + result.Result);
            version++;
        }
    }
}
