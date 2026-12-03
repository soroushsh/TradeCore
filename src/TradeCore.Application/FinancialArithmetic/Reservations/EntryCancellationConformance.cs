using System.Collections;
using System.Numerics;
using TradeCore.Application.FinancialArithmetic.Capacity;

namespace TradeCore.Application.FinancialArithmetic.Reservations;

/// <summary>Detached ordered value collection. No array/dictionary alias or mutable view escapes.</summary>
public sealed class EntryFacts<T> : IReadOnlyList<T>, IEquatable<EntryFacts<T>>
{
    private readonly T[] items;
    public EntryFacts(IEnumerable<T> values) => items = values.ToArray();
    public int Count => items.Length;
    public T this[int index] => items[index];
    public IEnumerator<T> GetEnumerator() => ((IEnumerable<T>)items).GetEnumerator();
    IEnumerator IEnumerable.GetEnumerator() => GetEnumerator();
    public bool Equals(EntryFacts<T>? other) => other is not null && items.SequenceEqual(other.items);
    public override bool Equals(object? obj) => obj is EntryFacts<T> other && Equals(other);
    public override int GetHashCode() { var hash = new HashCode(); foreach (var item in items) hash.Add(item); return hash.ToHashCode(); }
}

public sealed record EntryOrderFacts(ValidatedEntryReceipt Receipt, ReservationEpoch Epoch,
    Guid OrderId, Guid OrderGeneration, QuantityUnits AcceptedQuantity);
public sealed record EntryFillFact(EntryOrderFacts Order, Guid FillId, long Revision, QuantityUnits Quantity,
    DateTimeOffset ExecutedUtc, Guid EvidenceId);
public sealed record EntryResourceAttribution(EntryOrderFacts Order, Guid FillId, QuantityUnits Quantity,
    Guid AttributionRevision, ReservationAmounts Consumed);
public enum EntryCancellationKind { NotRequested, Requested, TransportAcknowledged, Unknown, Final }
/// <summary>Final means the trusted host attests completeness through effective cancellation,
/// not merely a larger provider sequence. No provider authentication is implemented here.</summary>
public sealed record EntryCancellationEvidence(EntryOrderFacts Order, Guid CancellationId, Guid EvidenceId,
    EntryCancellationKind Kind, long FinalRevision, DateTimeOffset EffectiveUtc,
    QuantityUnits FilledQuantity, QuantityUnits CancelledQuantity, EntryFacts<Guid> CoveredFillIds);
public sealed record EntryUnusedAttribution(EntryOrderFacts Order, Guid CancellationEvidenceId,
    Guid AttributionRevision, ReservationAmounts ProvenUnused, ReservationAmounts Retained);
public sealed record EntryUnusedSupersession(EntryUnusedAttribution Observation, Guid ResolvingEvidenceId);

public sealed record EntryLifecycleCommand(Guid OperationId, Guid ConsumeOperationId, Guid ReleaseOperationId,
    EntryOrderFacts Order, BigInteger ExpectedVersion, Guid ExpectedHead, DateTimeOffset EvaluationUtc,
    EntryFillFact? Fill = null, EntryResourceAttribution? Attribution = null,
    EntryCancellationEvidence? Cancellation = null, EntryUnusedAttribution? Unused = null,
    EntryProfileHistoryEvidence? ProfileHistory = null, ProtectedDependencyRequest? Dependency = null);
public sealed record EntryLifecycleState(EntryOrderFacts Order, BigInteger Version, Guid Head,
    EntryEligibilityState Eligibility, EntryFacts<EntryFillFact> Fills,
    EntryFacts<EntryResourceAttribution> Attributions, EntryFacts<EntryCancellationEvidence> CancellationEvidence,
    EntryUnusedAttribution? Unused, EntryCancellationKind Cancellation, bool ReconciliationRequired,
    bool PermanentHold, ReservationAmounts Consumed, ReservationAmounts Released)
{
    // Unused is canonical validated authority only. Observations never replace it while held.
    public EntryFacts<EntryUnusedAttribution> UnusedObservations { get; init; } = new([]);
    public EntryFacts<EntryUnusedAttribution> ValidatedUnusedHistory { get; init; } = new([]);
    public EntryFacts<EntryUnusedSupersession> UnusedSupersessions { get; init; } = new([]);
    public bool CanEnter => Eligibility.Eligibility == EntryEligibility.Eligible &&
        !ReconciliationRequired && Cancellation == EntryCancellationKind.NotRequested;
}
public enum EntryLifecycleStatus { Staged, Held, Replay, Conflict, Rejected }
public sealed record EntryLifecycleReceipt(EntryLifecycleCommand Request, EntryLifecycleState Next,
    EntryLifecycleStatus Outcome);
public sealed record EntryLifecycleSnapshot(ReservationOwner Owner, BigInteger WriterFence, BigInteger CurrentFence,
    BigInteger AccountVersion, ReservationAccountingDomain Domain, ReservationAccountState Reservation,
    ReservationStageReceipt Admission, EntryLifecycleState? State, EntryLifecycleReceipt? Receipt,
    CapacityProfile? HistoricalProfile = null, ProtectedDependencyFacts? Dependencies = null,
    int DependencyReceiptCount = 0);
public sealed record EntryLifecycleResult(EntryLifecycleStatus Status, string Reason,
    EntryLifecyclePlan? Plan = null, EntryLifecycleReceipt? Receipt = null,
    ProtectedDependencyEvaluation? Dependency = null);

/// <summary>Pure validated preparation. The caller revalidates under its gate, stages accepted
/// reservation effects and publishes ALL facts/receipts/effects together. Never commits.</summary>
public sealed class EntryLifecyclePlan
{
    public EntryLifecycleCommand Request { get; }
    public EntryLifecycleState Next { get; }
    public EntryFacts<ReservationChange> Effects { get; }
    public EntryLifecycleStatus Outcome { get; }
    public ProtectedDependencyEvaluation? Dependency { get; }
    private readonly EntryLifecycleSnapshot expected;
    private EntryLifecyclePlan(EntryLifecycleCommand request, EntryLifecycleSnapshot snapshot,
        EntryLifecycleState next, IEnumerable<ReservationChange> effects, ProtectedDependencyEvaluation? dependency = null)
    { Request = request; expected = snapshot; Next = next; Effects = new(effects);
        Outcome = next.ReconciliationRequired ? EntryLifecycleStatus.Held : EntryLifecycleStatus.Staged; Dependency = dependency; }

    public bool IsValidFor(EntryLifecycleSnapshot snapshot) => IsValidFor(snapshot, out _);

    public bool IsValidFor(EntryLifecycleSnapshot snapshot, out ProtectedDependencyWork work,
        ProtectedDependencyWork? dependencyWork = null)
    {
        work = dependencyWork ?? Dependency?.Work ?? new();
        // The private plan is authoritative for preparation work. Revalidation may
        // continue it, but a public seed must never restart it below that checkpoint.
        if (Dependency is not null)
        {
            if (!work.IsWithinLimit) return false;
            work = work.Include(Dependency.Work);
        }
        var result = Prepare(snapshot, Request, work);
        work = result.Dependency?.Work ?? new();
        var sameDependencies = true;
        if (Request.Dependency is not null && result.Plan is not null)
            work = ProtectedDependencyEvaluator.CompareRoots(expected.Dependencies, snapshot.Dependencies, work, out sameDependencies);
        // Registry implementations may materialize equal immutable profile instances.
        // Prepare validates their ID/version/canonical hash; object identity is not provenance.
        return sameDependencies && result.Plan is { } p &&
            (expected with { HistoricalProfile = null, Dependencies = null }) == (snapshot with { HistoricalProfile = null, Dependencies = null }) &&
            Next == p.Next && Effects.Equals(p.Effects) && Outcome == p.Outcome;
    }

    public static EntryLifecycleResult Prepare(EntryLifecycleSnapshot snapshot, EntryLifecycleCommand command,
        ProtectedDependencyWork? dependencyWork = null)
    {
        ArgumentNullException.ThrowIfNull(snapshot); ArgumentNullException.ThrowIfNull(command);
        EntryLifecycleResult Reject(string reason) => new(EntryLifecycleStatus.Rejected, reason);
        if (command.Dependency is not null || snapshot.Receipt?.Request.Dependency is not null)
        {
            var evaluation = ProtectedDependencyEvaluator.Evaluate(snapshot, command, dependencyWork);
            if (evaluation.Outcome == ProtectedDependencyOutcome.OriginalReplay)
                return new(EntryLifecycleStatus.Replay, evaluation.Reason, Receipt: snapshot.Receipt, Dependency: evaluation);
            if (evaluation.Outcome == ProtectedDependencyOutcome.Reject)
                return new(EntryLifecycleStatus.Rejected, evaluation.Reason, Dependency: evaluation);
            var retained = snapshot.State! with { Version = snapshot.State!.Version + 1, Head = command.OperationId,
                ReconciliationRequired = snapshot.State.ReconciliationRequired || evaluation.Outcome == ProtectedDependencyOutcome.Hold };
            var retention = new EntryLifecyclePlan(command, snapshot, retained, [], evaluation);
            return new(retention.Outcome, evaluation.Reason, retention, Dependency: evaluation);
        }
        var order = command.Order;
        if (order?.Receipt is not { } receipt || order.Epoch is null || order.OrderId == Guid.Empty ||
            order.OrderGeneration == Guid.Empty || order.AcceptedQuantity.Value.Sign <= 0 ||
            command.OperationId == Guid.Empty || command.ConsumeOperationId == Guid.Empty || command.ReleaseOperationId == Guid.Empty ||
            new[] { command.OperationId, command.ConsumeOperationId, command.ReleaseOperationId, receipt.OriginOperationId }.Distinct().Count() != 4)
            return Reject("invalid-contract");
        if (receipt.Identity.Owner != snapshot.Owner) return Reject("ownership");
        if (snapshot.WriterFence != snapshot.CurrentFence) return Reject("stale-writer");
        if (snapshot.Receipt is { } old)
        {
            if (command.Dependency is not null || old.Request.Dependency is not null)
            {
                var replay = ProtectedDependencyEvaluator.Evaluate(snapshot, command, dependencyWork);
                return new(replay.Outcome == ProtectedDependencyOutcome.OriginalReplay ? EntryLifecycleStatus.Replay : EntryLifecycleStatus.Conflict,
                    replay.Reason, Receipt: replay.Outcome == ProtectedDependencyOutcome.OriginalReplay ? old : null, Dependency: replay);
            }
            return old.Request == command ? new(EntryLifecycleStatus.Replay, "replay", Receipt: old)
                : new(EntryLifecycleStatus.Conflict, "payload-conflict");
        }
        var reservation = snapshot.Reservation; var prior = snapshot.State;
        if (reservation.Identity != receipt.Identity || reservation.Epoch != order.Epoch ||
            !snapshot.Domain.IsCompatible(order.Epoch) || snapshot.Admission.Request.OperationId != receipt.OriginOperationId ||
            snapshot.Admission.Request.Kind != ReservationChangeKind.Admit || snapshot.Admission.Request.Identity != receipt.Identity ||
            snapshot.Admission.Request.Epoch != order.Epoch || snapshot.Admission.Next.Granted != reservation.Granted)
            return Reject("admission-domain-binding");
        if (prior is not null && prior.Order != order) return Reject("original-order-binding");
        if (command.ExpectedVersion != (prior?.Version ?? 0) || command.ExpectedHead != (prior?.Head ?? Guid.Empty))
            return new(EntryLifecycleStatus.Conflict, "lifecycle-version-or-head");
        if (reservation.Consumed != (prior?.Consumed ?? ReservationAmounts.Zero) ||
            reservation.Released != (prior?.Released ?? ReservationAmounts.Zero) ||
            !reservation.Remaining.IsNonnegative || reservation.Remaining + reservation.Consumed + reservation.Released != reservation.Granted)
            return Reject("unreconciled-reservation-effects");
        if (command.ProfileHistory is not null)
        {
            var error = EntryProfileHistoryConformance.Validate(snapshot, command);
            if (error is not null) return Reject(error);
            // Same epoch, same immutable financial facts/history, no reservation effects.
            // This branch cannot certify replacement, resize or resolve an existing hold.
            var successor = prior! with { Version = prior!.Version + 1, Head = command.OperationId,
                Eligibility = EntryEligibilityEvaluator.Evaluate(receipt, command.EvaluationUtc, prior.Eligibility) };
            var continuation = new EntryLifecyclePlan(command, snapshot, successor, []);
            return new(continuation.Outcome, "pinned-profile-continuation-only", continuation);
        }
        if (command.Fill is { } f && (f.Order != order || f.FillId == Guid.Empty || f.EvidenceId == Guid.Empty ||
            f.Revision <= 0 || f.Quantity.Value.Sign <= 0 || f.ExecutedUtc.Offset != TimeSpan.Zero || f.ExecutedUtc < receipt.ReceivedUtc))
            return Reject("fill-binding");
        if (command.Cancellation is { } c && (c.Order != order || c.CancellationId == Guid.Empty || c.EvidenceId == Guid.Empty ||
            !Enum.IsDefined(c.Kind) || c.Kind == EntryCancellationKind.NotRequested || c.CoveredFillIds is null))
            return Reject("evidence-binding");

        var fills = prior?.Fills.ToList() ?? [];
        var attributions = prior?.Attributions.ToList() ?? [];
        var evidence = prior?.CancellationEvidence.ToList() ?? [];
        var permanent = prior?.PermanentHold == true;
        if (command.Fill is { } fill)
        {
            var duplicate = fills.FirstOrDefault(x => x.FillId == fill.FillId);
            if (duplicate is not null && duplicate != fill) permanent = true;
            if (!fills.Contains(fill)) fills.Add(fill); // Preserve contradictory actual evidence too.
        }
        if (command.Attribution is { } attribution)
        {
            var duplicate = attributions.FirstOrDefault(x => x.FillId == attribution.FillId);
            if (duplicate is not null && duplicate != attribution) permanent = true;
            if (!attributions.Contains(attribution)) attributions.Add(attribution);
        }
        if (command.Cancellation is { } cancellation)
        {
            if (evidence.Any(x => x.CancellationId != cancellation.CancellationId)) permanent = true;
            if (evidence.Any(x => x.EvidenceId == cancellation.EvidenceId && x != cancellation)) permanent = true;
            if (evidence.Any(x => x.Kind == EntryCancellationKind.Final && cancellation.Kind == EntryCancellationKind.Final &&
                x.FinalRevision == cancellation.FinalRevision && x != cancellation)) permanent = true;
            if (prior?.Released != ReservationAmounts.Zero && prior is not null && cancellation.Kind == EntryCancellationKind.Final &&
                !evidence.Contains(cancellation)) permanent = true;
            if (!evidence.Contains(cancellation)) evidence.Add(cancellation);
        }
        var eligibility = EntryEligibilityEvaluator.Evaluate(receipt, command.EvaluationUtc, prior?.Eligibility);
        var observations = prior?.UnusedObservations.ToList() ?? [];
        var history = prior?.ValidatedUnusedHistory.ToList() ?? [];
        var supersessions = prior?.UnusedSupersessions.ToList() ?? [];
        if (command.Unused is { } observation && !observations.Contains(observation)) observations.Add(observation);
        if (command.Unused is { } replacement && history.Any(pinned =>
            pinned.CancellationEvidenceId == replacement.CancellationEvidenceId && pinned != replacement))
            permanent = true; // Compare immutable validated history, never the last held candidate.
        var unused = command.Unused ?? observations.LastOrDefault() ?? prior?.Unused;
        var final = evidence.Where(x => x.Kind == EntryCancellationKind.Final).OrderByDescending(x => x.FinalRevision).FirstOrDefault();
        var quantity = fills.Aggregate(BigInteger.Zero, (sum, x) => sum + x.Quantity.Value);
        if (quantity > order.AcceptedQuantity.Value) permanent = true;
        var hold = permanent;
        if (final is not null && command.Cancellation is { Kind: not EntryCancellationKind.Final }) hold = true;
        var total = ReservationAmounts.Zero;
        foreach (var item in attributions)
        {
            var observed = fills.SingleOrDefaultSafe(x => x.FillId == item.FillId);
            if (item.Order != order || observed is null || item.Quantity != observed.Quantity || item.AttributionRevision == Guid.Empty ||
                item.Consumed is null || !item.Consumed.IsNonnegative || item.Consumed.ProtectedClose != 0)
                hold = true;
            else total += item.Consumed;
        }
        if (fills.Any(x => !attributions.Any(a => a.FillId == x.FillId))) hold = true;
        if (!total.Fits(reservation.Granted) || !reservation.Consumed.Fits(total)) hold = true;
        var cancellationKind = final is not null ? EntryCancellationKind.Final : evidence.LastOrDefault()?.Kind ?? EntryCancellationKind.NotRequested;
        var complete = false;
        if (final is not null)
        {
            complete = final.FinalRevision > 0 && final.EffectiveUtc.Offset == TimeSpan.Zero &&
                final.EffectiveUtc >= receipt.ReceivedUtc && final.FilledQuantity.Value.Sign >= 0 && final.CancelledQuantity.Value.Sign >= 0 &&
                final.FilledQuantity.Value + final.CancelledQuantity.Value == order.AcceptedQuantity.Value &&
                final.CoveredFillIds.All(id => id != Guid.Empty) && final.CoveredFillIds.Distinct().Count() == final.CoveredFillIds.Count &&
                final.CoveredFillIds.Count == fills.Count && final.CoveredFillIds.ToHashSet().SetEquals(fills.Select(x => x.FillId)) &&
                final.FilledQuantity.Value == quantity && fills.All(x => x.Revision <= final.FinalRevision && x.ExecutedUtc <= final.EffectiveUtc);
            if (!complete) hold = true;
            if (command.Cancellation is { Kind: EntryCancellationKind.Final } incoming && incoming.FinalRevision < final.FinalRevision) hold = true;
            if (prior is not null && prior.Released != ReservationAmounts.Zero && !complete) permanent = hold = true;
        }
        var validUnused = unused is not null && !(unused.Order != order || final is null || unused.CancellationEvidenceId != final.EvidenceId ||
            unused.AttributionRevision == Guid.Empty || unused.ProvenUnused is null || unused.Retained is null ||
            !unused.ProvenUnused.IsNonnegative || !unused.Retained.IsNonnegative || unused.ProvenUnused.ProtectedClose != 0 ||
            total + unused.ProvenUnused + unused.Retained != reservation.Granted ||
            !reservation.Released.Fits(unused.ProvenUnused));
        if (unused is not null && !validUnused) hold = true;
        if (final is not null && unused is null) hold = true;
        if (unused is not null && final is not null && final.CancelledQuantity.Value.IsZero && unused.ProvenUnused != ReservationAmounts.Zero) hold = true;
        // A missing detail can resolve when that exact candidate validates. A newer complete
        // proof can supersede an older known proof before release (existing T08 contract).
        // An unrelated/unresolved candidate cannot disappear on a metadata-only command.
        var candidateValidated = !hold && complete && validUnused;
        var resolvedByNewerProof = new List<EntryUnusedAttribution>();
        foreach (var pending in observations.Where(x => !history.Contains(x) && !supersessions.Any(s => s.Observation == x)))
        {
            var older = evidence.FirstOrDefault(x => x.Kind == EntryCancellationKind.Final && x.EvidenceId == pending.CancellationEvidenceId);
            var superseded = complete && final is not null && older is not null && older.FinalRevision < final.FinalRevision &&
                reservation.Released == ReservationAmounts.Zero;
            if (superseded) resolvedByNewerProof.Add(pending);
            if (!(candidateValidated && pending == unused) && !superseded) hold = true;
        }
        var consume = ReservationAmounts.Zero; var release = ReservationAmounts.Zero;
        if (!hold)
        {
            consume = total - reservation.Consumed;
            if (complete && unused?.ProvenUnused is { } proven) release = proven - reservation.Released;
            if (!(consume + release).Fits(reservation.Remaining)) { hold = true; consume = release = ReservationAmounts.Zero; }
        }
        var canonical = prior?.Unused;
        if (!hold && complete && validUnused && unused is not null)
        {
            canonical = unused;
            if (!history.Contains(unused)) history.Add(unused);
            foreach (var resolved in resolvedByNewerProof)
                supersessions.Add(new(resolved, unused.CancellationEvidenceId));
        }
        var effects = new List<ReservationChange>();
        var version = reservation.Version; var head = reservation.Head;
        void Effect(Guid id, ReservationChangeKind kind, ReservationAmounts amount)
        {
            if (amount == ReservationAmounts.Zero) return;
            effects.Add(new(id, receipt.Identity, order.Epoch, version++, head, kind, amount)); head = id;
        }
        Effect(command.ConsumeOperationId, ReservationChangeKind.Consume, consume);
        Effect(command.ReleaseOperationId, ReservationChangeKind.ReleaseUnused, release);
        var next = new EntryLifecycleState(order, (prior?.Version ?? 0) + 1, command.OperationId, eligibility,
            new(fills), new(attributions), new(evidence), canonical, cancellationKind, hold, permanent,
            reservation.Consumed + consume, reservation.Released + release)
        { UnusedObservations = new(observations), ValidatedUnusedHistory = new(history), UnusedSupersessions = new(supersessions) };
        var plan = new EntryLifecyclePlan(command, snapshot, next, effects);
        return new(plan.Outcome, hold ? "observation-held-no-financial-effects" : "prepared-only", plan);
    }
}

internal static class EntryFactQueries
{
    internal static T? SingleOrDefaultSafe<T>(this IEnumerable<T> items, Func<T, bool> predicate) where T : class
    { var found = items.Where(predicate).Take(2).ToArray(); return found.Length == 1 ? found[0] : null; }
}
