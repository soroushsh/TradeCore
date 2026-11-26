using System.Collections.Immutable;
using TradeCore.Application.FinancialArithmetic.Capacity;

namespace TradeCore.UnitTests;

internal enum JournalFault { BeforeCommit, AfterCommit }
internal sealed class SimulatedJournalCrash : IOException;

/// <summary>TEST ONLY. Fresh facades/workers share an explicit backing handle. Linked immutable
/// journal + persistent AVL receipt index avoid full-history copies on each close. No disk/DB durability.</summary>
internal sealed class DeterministicReservationBacking(int maximumReservations)
{
    internal readonly object Gate = new();
    internal ImmutableSortedDictionary<string, JournalEntry> Entries = ImmutableSortedDictionary.Create<string, JournalEntry>(StringComparer.Ordinal);
    internal int MaximumReservations { get; } = maximumReservations > 0 ? maximumReservations : throw new ArgumentOutOfRangeException(nameof(maximumReservations));
}
internal sealed record JournalNode(ReservationEvent Event, JournalNode? Previous);
internal sealed record JournalEntry(ReservationOrigin Origin, ReservationState Current,
    ImmutableSortedDictionary<string, ReservationEvent> Receipts, JournalNode? Tail);

internal sealed class DeterministicReservationJournal(DeterministicReservationBacking backing) : IReservationJournal
{
    internal Action<JournalFault>? Inject { get; set; }
    public bool Initialize(ReservationOrigin origin)
    {
        lock (backing.Gate)
        {
            var scope = origin.Certificate.Envelope.ScopeId;
            if (backing.Entries.ContainsKey(scope)) return false;
            if (backing.Entries.Count >= backing.MaximumReservations) throw new InvalidOperationException("Test journal scope quota.");
            backing.Entries = backing.Entries.Add(scope, new(origin, new(origin.Certificate, origin.Checkpoint),
                ImmutableSortedDictionary.Create<string, ReservationEvent>(StringComparer.Ordinal), null));
            return true;
        }
    }
    public ReservationState Read(string scopeId) { lock (backing.Gate) return backing.Entries[scopeId].Current; }
    public ReservationEvent? Find(string scopeId, string operationId)
    {
        lock (backing.Gate) return backing.Entries.TryGetValue(scopeId, out var e) ? e.Receipts.GetValueOrDefault(operationId) : null;
    }
    public ReservationResolution Resolve(string scopeId, string operationId)
    {
        lock (backing.Gate)
        {
            var entry = backing.Entries[scopeId];
            return new(entry.Current, entry.Receipts.GetValueOrDefault(operationId));
        }
    }
    public ConsumptionResult TryCommit(ReservationCommit commit)
    {
        lock (backing.Gate)
        {
            var old = backing.Entries[commit.ScopeId]; var entry = commit.Event;
            if (old.Receipts.TryGetValue(entry.Command.OperationId, out var replay))
                return replay.Receipt.RequestHash == entry.Receipt.RequestHash
                    ? new(ConsumptionStatus.Replay, replay.Receipt, "replay")
                    : new(ConsumptionStatus.IdempotencyConflict, null, "idempotency-conflict");
            if (old.Current.Checkpoint.Version != entry.Receipt.PreviousVersion ||
                old.Current.Checkpoint.Digest != entry.Receipt.PreviousDigest)
                return new(ConsumptionStatus.VersionConflict, null, "version-conflict");
            if (entry.Receipt.Next.Version != entry.Receipt.PreviousVersion + 1 ||
                entry.NextCertificate.Envelope.ScopeId != commit.ScopeId)
                throw new InvalidOperationException("Invalid prepared commit.");
            Inject?.Invoke(JournalFault.BeforeCommit);
            // Prepare every allocation before publishing ONE replacement; exceptions cannot
            // publish a receipt without the checkpoint/evidence or vice versa.
            var next = new JournalEntry(old.Origin, new(entry.NextCertificate, entry.Receipt.Next),
                old.Receipts.Add(entry.Command.OperationId, entry), new(entry, old.Tail));
            var replacement = backing.Entries.SetItem(commit.ScopeId, next);
            backing.Entries = replacement;
            Inject?.Invoke(JournalFault.AfterCommit); // committed but response lost
            return new(ConsumptionStatus.Committed, entry.Receipt, "committed-test-provider");
        }
    }

    internal ReservationJournalImage Export(string scope, CapacityOperationBudget budget)
    {
        lock (backing.Gate)
        {
            var e = backing.Entries[scope]; var count = e.Current.Checkpoint.TotalOperations;
            if (count > budget.Profile.Limits.RecoveryOperations) throw new ArgumentException("Recovery quota.");
            budget.ChargeInfrastructure(checked(65536 + count * 128), checked(65536 + count * 1024));
            var events = new ReservationEvent[checked((int)count)]; var node = e.Tail;
            for (var i = events.Length - 1; i >= 0; i--) { events[i] = node!.Event; node = node.Previous; }
            return new(e.Origin, [.. events]);
        }
    }
    internal void Recover(ReservationJournalImage image, AdmissionEnvelope root, RecoveryExpectation head,
        ICapacityProfileRegistry registry)
    {
        var state = ReservationRecovery.Recover(image, root, head, registry);
        var p = registry.Find(head.ProfileId, head.ProfileVersion)!;
        var budget = new CapacityOperationBudget(p);
        budget.ChargeInfrastructure(checked(65536 + image.Events.Length * 1024L), checked(65536 + image.Events.Length * 4096L));
        var receipts = ImmutableSortedDictionary.Create<string, ReservationEvent>(StringComparer.Ordinal); JournalNode? tail = null;
        foreach (var e in image.Events) { receipts = receipts.Add(e.Command.OperationId, e); tail = new(e, tail); }
        lock (backing.Gate)
        {
            if (backing.Entries.Count >= backing.MaximumReservations || backing.Entries.ContainsKey(root.ScopeId))
                throw new ArgumentException("Recovery cannot overwrite committed evidence.");
            backing.Entries = backing.Entries.Add(root.ScopeId, new(image.Origin, state, receipts, tail));
        }
    }
    internal static RecoveryExpectation Head(ReservationState state) => new(state.Certificate.ProfileId,
        state.Certificate.ProfileVersion, state.Checkpoint.Version, state.Checkpoint.TotalOperations, state.Checkpoint.Digest);
}
