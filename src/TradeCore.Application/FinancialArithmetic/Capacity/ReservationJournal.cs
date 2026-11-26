using System.Collections.Immutable;
using System.Numerics;

namespace TradeCore.Application.FinancialArithmetic.Capacity;

public enum ReservationAction { Reduce = 1, Rebase = 2 }

/// <summary>Exact component inputs; Profile identifies the pinned reduce profile or proposed
/// growth profile. ExpectedVersion and operation identity are part of the idempotency hash.</summary>
public sealed record ReservationCommand(string OperationId, BigInteger ExpectedVersion,
    ReservationAction Action, string ProfileId, int ProfileVersion, BigInteger Quantity,
    BigInteger Price, BigInteger FeeRate, BigInteger EntryNotional, BigInteger Margin)
{
    internal object[] Fields(string scope) => ["request-v2", scope, OperationId, ExpectedVersion,
        (int)Action, ProfileId, ProfileVersion, Quantity, Price, FeeRate, EntryNotional, Margin];
}

/// <summary>Versioned immutable consumed state. Restoration requires validated journal provenance,
/// not a caller-supplied checksum. Monetary fields are book-unit integers.</summary>
public sealed record ReservationCheckpoint(int FormatVersion, string CertificateDigest, BigInteger Version,
    long TotalOperations, long EpochOperations, BigInteger ClosedQuantity, BigInteger ExitNotional,
    BigInteger Fees, BigInteger Wallet, BigInteger Deficit, BigInteger GrossCredits, BigInteger GrossDebits,
    BigInteger EvidenceCharged, BigInteger WorkCharged, string PreviousDigest, string Digest)
{
    internal object[] Fields(bool digest) => ["checkpoint-v2", FormatVersion, CertificateDigest, Version,
        TotalOperations, EpochOperations, ClosedQuantity, ExitNotional, Fees, Wallet, Deficit, GrossCredits,
        GrossDebits, EvidenceCharged, WorkCharged, PreviousDigest, digest ? Digest : ""];
    internal CanonicalResult Encode(CapacityCertificate c, CapacityOperationBudget budget, bool hash = false)
        => BoundedCanonical.Encode(budget, c.Evidence.CheckpointBytes, c.CloseRequirements.StateBits + 1,
            () => Fields(!hash), hash);
    internal static ReservationCheckpoint Create(CloseReservation state, BigInteger version, long totalOperations,
        BigInteger evidence, BigInteger work, string previous, CapacityOperationBudget budget)
    {
        var c = state.Certificate;
        if (evidence > c.ReservedEvidenceBytes || work > c.ReservedWorkUnits ||
            totalOperations > state.Profile.Limits.RecoveryOperations || version > c.Envelope.CounterLimit)
            throw new CapacityExceededException("checkpoint-reservation");
        var snapshot = new ReservationCheckpoint(2, c.Digest, version, totalOperations, state.OperationsUsed,
            state.ClosedQuantity.Value, state.ExitNotional.Value, state.Fees.Value, state.Wallet.Value,
            state.Deficit.Value, state.GrossCredits.Value, state.GrossDebits.Value, evidence, work, previous, "");
        var hash = BoundedCanonical.Encode(budget, c.Evidence.CheckpointBytes, c.CloseRequirements.StateBits + 1,
            () => snapshot.Fields(false), hash: true).Hash;
        return snapshot with { Digest = hash };
    }
}

public sealed record ReservationState(CapacityCertificate Certificate, ReservationCheckpoint Checkpoint);
/// <summary>Receipt and state from ONE committed provider snapshot. An absent receipt and
/// stale version are resolved at this snapshot, never by combining separate reads.</summary>
public sealed record ReservationResolution(ReservationState State, ReservationEvent? Receipt);
public sealed record ReservationReceipt(string OperationId, string RequestHash, BigInteger PreviousVersion,
    string PreviousDigest, ReservationCheckpoint Next, BigInteger PostedGross, BigInteger Fee,
    BigInteger ReleasedMargin, Rational ResidualChange);
public sealed record ReservationEvent(ReservationCommand Command, ReservationReceipt Receipt,
    CapacityCertificate NextCertificate, string CanonicalEvidence);
public sealed record ReservationOrigin(CapacityCertificate Certificate, ReservationCheckpoint Checkpoint,
    string CanonicalCertificate, string CanonicalCheckpoint);
public sealed record ReservationJournalImage(ReservationOrigin Origin, ImmutableArray<ReservationEvent> Events);
public sealed record RecoveryExpectation(string ProfileId, int ProfileVersion, BigInteger Version,
    long TotalOperations, string HeadDigest);
public enum ConsumptionStatus { Committed, Replay, VersionConflict, IdempotencyConflict, Rejected }
public sealed record ConsumptionResult(ConsumptionStatus Status, ReservationReceipt? Receipt, string Result);

/// <summary>Prepared ONLY by the trusted exact coordinator. A provider must atomically enforce
/// (scope, operationId) uniqueness, hash equality on replay, and version+seal CAS, then append
/// evidence/receipt and replace checkpoint together. No acknowledgement before all are committed.</summary>
public sealed class ReservationCommit
{
    public string ScopeId { get; }
    public ReservationEvent Event { get; }
    internal ReservationCommit(string scope, ReservationEvent entry) { ScopeId = scope; Event = entry; }
}

/// <summary>Persistence contract, not a production provider. Reads must return committed immutable
/// values. Resolve must atomically observe receipt and state; TryCommit must check replay before
/// CAS, including commits since Resolve. A conflicting hash cannot mutate state. Providers must retain
/// evidence and profiles, prevent rollback of their committed head, and bound index work.</summary>
public interface IReservationJournal
{
    bool Initialize(ReservationOrigin origin);
    ReservationState Read(string scopeId);
    ReservationEvent? Find(string scopeId, string operationId);
    ReservationResolution Resolve(string scopeId, string operationId);
    ConsumptionResult TryCommit(ReservationCommit commit);
}

/// <summary>Offline authoritative consumption facade. Pure CloseReservation.Reduce remains a
/// simulation; only a successful provider CAS consumes capacity. No execution/financial store.</summary>
public sealed class ReservationCoordinator(IReservationJournal journal, ICapacityProfileRegistry registry)
{
    public bool Initialize(CapacityCertificate certificate, AdmissionEnvelope trustedExpected)
    {
        if (trustedExpected.RetainedOperations != 0 || !trustedExpected.RetainedEvidenceBytes.IsZero ||
            !trustedExpected.RetainedWorkUnits.IsZero)
            throw new ArgumentException("Consumed history requires recovery, not initialization.");
        var p = registry.Find(certificate.ProfileId, certificate.ProfileVersion)
            ?? throw new ArgumentException("Unsupported profile.");
        var budget = new CapacityOperationBudget(p);
        budget.PrepareWholeOperation(certificate.CloseRequirements);
        budget.Charge(ResourceProof.IndexCost(p));
        var initial = CloseReservation.RestoreInitial(certificate, trustedExpected, registry, budget);
        var snapshot = ReservationCheckpoint.Create(initial, trustedExpected.CounterHighWater, 0,
            certificate.Evidence.BaseBytes, certificate.CloseRequirements.WorkUnits, "ROOT", budget);
        var text = certificate.Encode(budget).Text();
        return journal.Initialize(new(certificate, snapshot, text, snapshot.Encode(certificate, budget).Text()));
    }

    public ConsumptionResult Consume(string scopeId, ReservationCommand command)
    {
        try
        {
            var p = registry.Find(command.ProfileId, command.ProfileVersion);
            if (p is null) return new(ConsumptionStatus.Rejected, null, "unsupported-profile");
            var budget = new CapacityOperationBudget(p);
            budget.Charge(ResourceProof.IndexCost(p));
            BoundedCanonical.RequireId(scopeId, p.Limits); BoundedCanonical.RequireId(command.OperationId, p.Limits);
            var resolution = journal.Resolve(scopeId, command.OperationId);
            var replay = resolution.Receipt;
            if (replay is not null)
            {
                var replayPlan = ResourceProof.Complete(p, replay.NextCertificate.Envelope);
                budget.PrepareWholeOperation(replayPlan.Proof);
                var replayHash = HashRequest(scopeId, command, p, replayPlan.Proof, replayPlan.Evidence, budget);
                return replay.Receipt.RequestHash == replayHash ? new(ConsumptionStatus.Replay, replay.Receipt, "replay")
                    : new(ConsumptionStatus.IdempotencyConflict, null, "idempotency-conflict");
            }
            var current = resolution.State;
            var (proof, evidence) = ResourceProof.Complete(p, current.Certificate.Envelope);
            budget.PrepareWholeOperation(proof);
            var requestHash = HashRequest(scopeId, command, p, proof, evidence, budget);
            if (command.ExpectedVersion != current.Checkpoint.Version)
                return new(ConsumptionStatus.VersionConflict, null, "version-conflict");
            return journal.TryCommit(Prepare(current, scopeId, command, p, requestHash, registry, budget));
        }
        catch (CapacityExceededException e) { return new(ConsumptionStatus.Rejected, null, "capacity:" + e.Resource); }
        catch (ArgumentException) { return new(ConsumptionStatus.Rejected, null, "invalid-request"); }
        catch (OverflowException) { return new(ConsumptionStatus.Rejected, null, "unsupported-range"); }
        catch (KeyNotFoundException) { return new(ConsumptionStatus.Rejected, null, "scope-not-found"); }
    }

    internal static string HashRequest(string scope, ReservationCommand command, CapacityProfile p,
        ResourceRequirements proof, EvidenceRequirements evidence, CapacityOperationBudget budget)
        => BoundedCanonical.Encode(budget, evidence.OperationBytes, proof.StateBits + 1,
            () => command.Fields(scope), hash: true).Hash;

    internal static ReservationCommit Prepare(ReservationState current, string scope, ReservationCommand command,
        CapacityProfile p, string requestHash, ICapacityProfileRegistry registry, CapacityOperationBudget budget)
    {
        if (command.ExpectedVersion != current.Checkpoint.Version || command.ExpectedVersion.Sign < 0)
            throw new ArgumentException("Stale checkpoint.");
        var oldProfile = registry.Find(current.Certificate.ProfileId, current.Certificate.ProfileVersion)
            ?? throw new ArgumentException("Historical profile unavailable.");
        if (oldProfile.Hash != current.Certificate.ProfileHash) throw new ArgumentException("Historical profile changed.");
        ValidateCheckpoint(current, oldProfile, budget);
        var state = CloseReservation.FromValidatedCheckpoint(current.Certificate, oldProfile, current.Checkpoint);
        CloseReservation next; BigInteger posted = 0, fee = 0, released = 0; Rational residual = default;
        var version = current.Checkpoint.Version + 1;
        var operations = checked(current.Checkpoint.TotalOperations + 1);
        BigInteger evidenceCharge, workCharge;
        if (command.Action == ReservationAction.Reduce)
        {
            if (p.Hash != oldProfile.Hash || !command.EntryNotional.IsZero || !command.Margin.IsZero)
                throw new ArgumentException("Reduction must retain its profile and exact request grammar.");
            var simulation = state.Reduce(new(command.Quantity), new(command.Price), command.FeeRate, budget);
            next = simulation.Next; posted = simulation.PostedGrossChange.Value; fee = simulation.Fee.Value;
            released = simulation.ReleasedMargin.Value; residual = simulation.ResidualChange;
            evidenceCharge = current.Checkpoint.EvidenceCharged + current.Certificate.Evidence.OperationBytes;
            workCharge = current.Checkpoint.WorkCharged + current.Certificate.CloseRequirements.WorkUnits;
        }
        else if (command.Action == ReservationAction.Rebase)
        {
            if (!command.Price.IsZero || !command.FeeRate.IsZero) throw new ArgumentException("Invalid rebase grammar.");
            var growth = state.TryRebase(p, new(command.Quantity), new(command.EntryNotional), new(command.Margin),
                version, current.Checkpoint.EvidenceCharged, current.Checkpoint.WorkCharged, operations, budget);
            next = growth.Reservation ?? throw new ArgumentException("Rebase admission failed: " + growth.Result);
            evidenceCharge = current.Checkpoint.EvidenceCharged + next.Certificate.Evidence.BaseBytes;
            workCharge = current.Checkpoint.WorkCharged + next.Certificate.CloseRequirements.WorkUnits;
        }
        else throw new ArgumentException("Unsupported action.");
        var snapshot = ReservationCheckpoint.Create(next, version, operations, evidenceCharge, workCharge,
            current.Checkpoint.Digest, budget);
        var receipt = new ReservationReceipt(command.OperationId, requestHash, current.Checkpoint.Version,
            current.Checkpoint.Digest, snapshot, posted, fee, released, residual);
        var certificateText = command.Action == ReservationAction.Rebase ? next.Certificate.Encode(budget).Text() : "";
        var evidence = EncodeEvidence(command, receipt, next.Certificate, certificateText, budget);
        return new(scope, new(command, receipt, next.Certificate, evidence));
    }

    private static void ValidateCheckpoint(ReservationState current, CapacityProfile p, CapacityOperationBudget budget)
    {
        var s = current.Checkpoint; var c = current.Certificate; var e = c.Envelope;
        var m = new BoundedArithmetic(p, budget);
        if (s.FormatVersion != 2 || s.CertificateDigest != c.Digest || s.EpochOperations < 0 ||
            s.EpochOperations > p.Limits.AllocationSteps || s.TotalOperations != e.RetainedOperations + s.EpochOperations ||
            s.Version != m.Add(e.CounterHighWater, s.EpochOperations) || s.Version > e.CounterLimit ||
            s.ClosedQuantity.Sign < 0 || s.ClosedQuantity > e.Anchor.Quantity.Value || s.Fees.Sign < 0 ||
            s.Wallet.Sign < 0 || s.Deficit.Sign < 0 || s.GrossCredits.Sign < 0 || s.GrossDebits.Sign < 0 ||
            !m.Divide(s.ClosedQuantity, e.QuantityStepUnits).Remainder.IsZero ||
            s.EpochOperations > m.Divide(s.ClosedQuantity, e.QuantityStepUnits).Quotient ||
            s.EvidenceCharged != m.Add(e.RetainedEvidenceBytes, m.Add(c.Evidence.BaseBytes,
                m.Multiply(s.EpochOperations, c.Evidence.OperationBytes))) ||
            s.WorkCharged != m.Add(e.RetainedWorkUnits, m.Multiply(s.EpochOperations + 1, c.CloseRequirements.WorkUnits)) ||
            s.EvidenceCharged > c.ReservedEvidenceBytes || s.WorkCharged > c.ReservedWorkUnits)
            throw new ArgumentException("Invalid consumed checkpoint.");
        if (s.ClosedQuantity.IsZero && (!s.ExitNotional.IsZero || !s.Fees.IsZero || !s.GrossCredits.IsZero ||
            !s.GrossDebits.IsZero || s.Wallet != e.WalletUnits || s.Deficit != e.ExistingLiabilityUnits))
            throw new ArgumentException("Invalid initial checkpoint.");
        if (!s.ClosedQuantity.IsZero)
        {
            if (s.EpochOperations == 0 || s.ExitNotional.Sign < 0 ||
                s.ExitNotional > m.Notional(e.MaximumPriceUnits, s.ClosedQuantity, e.MultiplierUnits).Value ||
                s.Fees > m.Fee(e.MaximumPriceUnits, s.ClosedQuantity, e.MultiplierUnits, e.MaximumFeeRateUnits).Value)
                throw new ArgumentException("Checkpoint products exceed envelope.");
        }
        var a = m.Evaluate(e.Anchor, new(s.ClosedQuantity), new(s.ExitNotional));
        var posted = m.Decompose(a.Gross).Posted.Value;
        var initial = m.Decompose(e.Anchor.Gross).Posted.Value;
        var net = m.Subtract(m.Subtract(posted, initial), s.Fees);
        var remainingMargin = m.Subtract(e.MarginUnits, m.Prefix(e.MarginUnits, s.ClosedQuantity, e.Anchor.Quantity.Value));
        if (m.Subtract(s.GrossCredits, s.GrossDebits) != net ||
            m.Subtract(s.Wallet, s.Deficit) != m.Add(e.WalletUnits, net) || s.Wallet < remainingMargin ||
            s.Wallet > c.Economic.Wallet || s.Deficit > c.Economic.Deficit ||
            s.GrossCredits > c.Economic.PositiveGross || s.GrossDebits > c.Economic.NegativeGrossAndFees ||
            s.Encode(c, budget, hash: true).Hash != s.Digest)
            throw new ArgumentException("Checkpoint seal/projection mismatch.");
    }

    private static string EncodeEvidence(ReservationCommand command, ReservationReceipt receipt,
        CapacityCertificate certificate, string certificateText, CapacityOperationBudget budget)
        => BoundedCanonical.Encode(budget, certificate.Evidence.OperationBytes, certificate.CloseRequirements.StateBits + 1,
            () => ["consumption-v2", .. command.Fields(certificate.Envelope.ScopeId), receipt.RequestHash,
                receipt.PreviousVersion, receipt.PreviousDigest, .. receipt.Next.Fields(true), receipt.PostedGross,
                receipt.Fee, receipt.ReleasedMargin, receipt.ResidualChange.Numerator,
                receipt.ResidualChange.Denominator, certificate.Digest, certificateText]).Text();
}

/// <summary>Replays a bounded committed image, validating every checkpoint, request hash,
/// certificate, receipt and encoded evidence. The root and committed head are trusted expectations
/// from the provider; unkeyed hashes alone cannot authenticate a replacement or truncated journal.</summary>
public static class ReservationRecovery
{
    public static ReservationState Recover(ReservationJournalImage image, AdmissionEnvelope trustedRoot,
        RecoveryExpectation trustedHead, ICapacityProfileRegistry registry)
    {
        var currentProfile = registry.Find(trustedHead.ProfileId, trustedHead.ProfileVersion)
            ?? throw new ArgumentException("Recovery profile unavailable.");
        if (image.Events.IsDefault || trustedHead.TotalOperations < 0 || trustedHead.TotalOperations > currentProfile.Limits.RecoveryOperations ||
            image.Events.Length != trustedHead.TotalOperations)
            throw new ArgumentException("Incomplete or oversized recovery image.");
        var root = image.Origin;
        if (trustedRoot.RetainedOperations != 0 ||
            !trustedRoot.RetainedEvidenceBytes.IsZero || !trustedRoot.RetainedWorkUnits.IsZero)
            throw new ArgumentException("Recovery origin mismatch.");
        var rootProfile = registry.Find(root.Certificate.ProfileId, root.Certificate.ProfileVersion)
            ?? throw new ArgumentException("Origin profile unavailable.");
        var budget = new CapacityOperationBudget(rootProfile);
        // Verification preflights trusted facts before comparing the supplied root envelope.
        var initial = CloseReservation.RestoreInitial(root.Certificate, trustedRoot, registry, budget);
        var snapshot = ReservationCheckpoint.Create(initial, trustedRoot.CounterHighWater, 0,
            root.Certificate.Evidence.BaseBytes, root.Certificate.CloseRequirements.WorkUnits, "ROOT", budget);
        if (snapshot != root.Checkpoint || root.CanonicalCertificate != root.Certificate.Encode(budget).Text() ||
            root.CanonicalCheckpoint != snapshot.Encode(root.Certificate, budget).Text())
            throw new ArgumentException("Recovery origin seal mismatch.");
        var state = new ReservationState(root.Certificate, snapshot);
        var ids = ImmutableSortedSet.Create<string>(StringComparer.Ordinal);
        foreach (var entry in image.Events)
        {
            var p = registry.Find(entry.Command.ProfileId, entry.Command.ProfileVersion)
                ?? throw new ArgumentException("Historical grammar/profile unavailable.");
            BoundedCanonical.RequireId(entry.Command.OperationId, p.Limits);
            if (ids.Contains(entry.Command.OperationId)) throw new ArgumentException("Duplicate recovery operation.");
            var step = new CapacityOperationBudget(p);
            var (proof, evidence) = ResourceProof.Complete(p, state.Certificate.Envelope);
            step.PrepareWholeOperation(proof); step.Charge(ResourceProof.IndexCost(p));
            var hash = ReservationCoordinator.HashRequest(trustedRoot.ScopeId, entry.Command, p, proof, evidence, step);
            var expected = ReservationCoordinator.Prepare(state, trustedRoot.ScopeId, entry.Command, p, hash, registry, step).Event;
            if (expected != entry) throw new ArgumentException("Recovery transition mismatch.");
            ids = ids.Add(entry.Command.OperationId);
            state = new(entry.NextCertificate, entry.Receipt.Next);
        }
        if (state.Checkpoint.Version != trustedHead.Version || state.Checkpoint.Digest != trustedHead.HeadDigest ||
            state.Certificate.ProfileId != trustedHead.ProfileId || state.Certificate.ProfileVersion != trustedHead.ProfileVersion)
            throw new ArgumentException("Committed head mismatch.");
        return state;
    }
}
