using System.Collections.Immutable;
using System.Numerics;
using TradeCore.Application.FinancialArithmetic.Capacity;

namespace TradeCore.Application.FinancialArithmetic.Reservations;

public sealed record OwnedRecoveryEvent(ReservationChange Change, ReservationTransactionSnapshot Snapshot,
    BigInteger WriterFence, AllowedDirections Directions);
public sealed record OwnedRecoveryEffect(Guid OperationId, ReservationIdentity Identity, ReservationEpoch Epoch,
    BigInteger PreviousVersion, Guid PreviousHead, BigInteger NextVersion, Guid NextHead,
    ReservationAccountState Before, ReservationAccountState After, ReservationAmounts AvailableDelta);
public sealed record OwnedRecoveryPayload(string Grammar, string ProfileId, int ProfileVersion,
    ReservationAccountingDomain Domain, ReservationAccountState Origin, ImmutableArray<OwnedRecoveryEvent> Events,
    ImmutableArray<ReservationStageReceipt> Receipts, ImmutableArray<OwnedRecoveryEffect> Effects);
public sealed record OwnedRecoveryEvidence(string Header, ImmutableArray<string> Events, string Head);
public sealed record OwnedRecoveryOracle(ReservationJournalImage Image);
public sealed record OwnedRecoveryImage(OwnedRecoveryPayload Payload, OwnedRecoveryEvidence Evidence, OwnedRecoveryOracle Oracle);
public sealed record OwnedRecoveryExpectation(string ProfileId, int ProfileVersion, ReservationAccountingDomain Domain,
    ReservationAccountState Origin, ReservationAccountState FinalState, int Events, string Head,
    AdmissionEnvelope OracleRoot, RecoveryExpectation OracleHead);
public sealed record OwnedRecoveryObservation(ReservationAccountState State, int Events, string Head,
    ReservationState OracleState)
{
    public bool AuthorizesNewExposure => false;
    public ReservationAmounts ResourcesReleased => ReservationAmounts.Zero;
    public ReservationAmounts ResourcesConsumed => ReservationAmounts.Zero;
}
public sealed record OwnedRecoveryResult(bool Accepted, string Reason, OwnedRecoveryObservation? Observation, OwnedRecoveryUsage Usage);

/// <summary>Pure supplied-fact consistency. Expectations are trusted caller inputs, not authenticated here.
/// No transaction/provider callbacks, registration, staging, mutation or financial authority.</summary>
public static class OwnedReservationRecovery
{
    public const string Grammar = "owned-reservation-recovery-v1";

    /// <summary>Deterministic evidence authoring only. A matching checksum is never a trust anchor.</summary>
    public static OwnedRecoveryEvidence CreateEvidence(OwnedRecoveryPayload payload,
        ImmutableArray<CapacityProfile> profiles, OwnedRecoveryLimits? limits = null)
    {
        limits ??= OwnedRecoveryLimits.Maximum;
        limits.Validate();
        var budget = new OwnedRecoveryBudget(limits);
        Shape(payload, budget);
        var registry = new OwnedRecoveryProfiles(profiles, budget);
        var p = registry.Find(payload.ProfileId, payload.ProfileVersion) ?? throw new ArgumentException("profile");
        var native = new CapacityOperationBudget(p, budget.Native);
        return Encode(payload, p, native, budget);
    }

    public static OwnedRecoveryResult Verify(OwnedRecoveryImage image, OwnedRecoveryExpectation? trusted,
        ImmutableArray<CapacityProfile> profiles, OwnedRecoveryLimits? limits = null)
    {
        limits ??= OwnedRecoveryLimits.Maximum;
        var budget = new OwnedRecoveryBudget(limits);
        try
        {
            limits.Validate();
            budget.Visit(1);
            Need(image); trusted = Need(trusted);
            var payload = Need(image.Payload);
            Shape(payload, budget);
            var registry = new OwnedRecoveryProfiles(profiles, budget);
            var p = registry.Find(payload.ProfileId, payload.ProfileVersion) ?? throw new ArgumentException("profile");
            var native = new CapacityOperationBudget(p, budget.Native);
            var fields = new OwnedRecoveryFields(budget, p);
            fields.Header(payload);
            fields.State(Need(trusted.Origin)); fields.State(Need(trusted.FinalState));
            fields.Domain(Need(trusted.Domain)); fields.Id(trusted.ProfileId);
            fields.Text(trusted.Head, 64);
            Require(trusted.Head.Length == 64 && trusted.Events == payload.Events.Length);
            Equal(payload.ProfileId, trusted.ProfileId, budget);
            Require(payload.ProfileVersion == trusted.ProfileVersion);
            Same(payload.Domain, trusted.Domain, 3, budget);
            Same(payload.Origin, trusted.Origin, 35, budget);
            ValidateState(payload.Origin, fields.MaximumBits, p, budget);
            budget.Bytes(128); budget.Compare(256);
            Require(payload.Domain.IsCompatible(payload.Origin.Epoch));
            Equal(payload.Domain.ProfileHash, p.Hash, budget);
            Require(payload.Domain.ProfileVersion == p.Version);
            var evidence = Need(image.Evidence);
            Require(!evidence.Events.IsDefault && evidence.Events.Length == payload.Events.Length);
            fields.Reset();
            fields.CheckText(evidence.Header, limits.CanonicalBytes);
            fields.Reset();
            fields.CheckText(evidence.Head, 64);
            foreach (var item in evidence.Events) { fields.Reset(); fields.CheckText(item, limits.CanonicalBytes); }
            var recomputed = Encode(payload, p, native, budget);
            Equal(evidence.Header, recomputed.Header, budget);
            Equal(evidence.Head, recomputed.Head, budget);
            for (var i = 0; i < payload.Events.Length; i++)
                Equal(evidence.Events[i], recomputed.Events[i], budget);
            Equal(recomputed.Head, trusted.Head, budget);

            var state = payload.Origin;
            for (var i = 0; i < payload.Events.Length; i++)
            {
                budget.Visit(1);
                var e = Need(payload.Events[i]);
                var receipt = Need(payload.Receipts[i]);
                var effect = Need(payload.Effects[i]);
                Require(e.Change.Kind is ReservationChangeKind.Consume or ReservationChangeKind.ReleaseUnused);
                Require(e.Change.Amounts.ProtectedClose.IsZero);
                Require(e.Snapshot.Receipt is null && Enum.IsDefined(e.Directions));
                Require(e.Snapshot.ReleaseAuthority != UnusedReleaseAuthority.ConfirmedFlat);
                if (e.Change.Kind == ReservationChangeKind.ReleaseUnused)
                    Require(e.Snapshot.ReleaseAuthority == UnusedReleaseAuthority.ConfirmedEntryRemainder);
                for (var j = 0; j < i; j++)
                {
                    budget.Visit(1); budget.Compare(32);
                    Require(payload.Events[j].Change.OperationId != e.Change.OperationId);
                }
                Same(e.Snapshot.State, state, 35, budget);
                Same(e.Snapshot.AccountingDomain, payload.Domain, 3, budget);
                Same(e.Change.Identity, payload.Origin.Identity, 13, budget);
                Same(e.Change.Epoch, payload.Origin.Epoch, 4, budget);
                fields.Reset(); fields.Event(e); fields.State(state);
                PrepayArithmetic(17, fields.MaximumBits, p, budget);
                budget.Visit(256);
                budget.Compare(checked(512L * (128L + (limits.IntegerBits + 7L) / 8)));
                var status = PreparedReservationChange.Prepare(payload.Origin.Identity.Owner, e.WriterFence,
                    e.Directions, e.Snapshot, e.Change, out var prepared);
                Require(status.Status == ReservationStageStatus.Prepared && prepared is not null);
                fields.Reset(); fields.State(prepared!.Next);
                Same(receipt.Request, e.Change, 25, budget);
                Same(receipt.Next, prepared.Next, 35, budget);
                budget.Visit(96);
                var expectedEffect = new OwnedRecoveryEffect(e.Change.OperationId, e.Change.Identity, e.Change.Epoch,
                    state.Version, state.Head, prepared.Next.Version, prepared.Next.Head,
                    state, prepared.Next, prepared.AvailableDelta);
                Same(effect, expectedEffect, 96, budget);
                state = prepared.Next;
            }
            Same(state, trusted.FinalState, 35, budget);
            var oracle = Need(image.Oracle);
            var oracleState = BoundedOwnedRecoveryOracle.Recover(Need(oracle.Image), Need(trusted.OracleRoot),
                Need(trusted.OracleHead), registry, native, budget);
            budget.Visit(1); budget.Charge(final: 1); budget.Copy(256);
            return new(true, "consistent-supplied-facts", new(state, payload.Events.Length, recomputed.Head, oracleState), budget.Usage);
        }
        catch (CapacityExceededException) { return new(false, "resource-limit", null, budget.Usage); }
        catch (OverflowException) { return new(false, "overflow", null, budget.Usage); }
        catch (ArgumentException) { return new(false, "invalid-evidence", null, budget.Usage); }
        catch (InvalidOperationException) { return new(false, "oracle-invariant", null, budget.Usage); }
    }

    private static void Shape(OwnedRecoveryPayload payload, OwnedRecoveryBudget budget)
    {
        Need(payload); budget.Visit(8);
        Equal(payload.Grammar, Grammar, budget);
        Require(!payload.Events.IsDefault && !payload.Receipts.IsDefault && !payload.Effects.IsDefault);
        Require(payload.Events.Length == payload.Receipts.Length && payload.Events.Length == payload.Effects.Length);
        budget.Charge(events: payload.Events.Length, receipts: payload.Receipts.Length, effects: payload.Effects.Length);
    }

    private static OwnedRecoveryEvidence Encode(OwnedRecoveryPayload payload, CapacityProfile profile,
        CapacityOperationBudget native, OwnedRecoveryBudget budget)
    {
        budget.Visit(1); budget.Copy(checked(256L + payload.Events.Length * 16L));
        var texts = ImmutableArray.CreateBuilder<string>(payload.Events.Length);
        var f = new OwnedRecoveryFields(budget, profile);
        f.Header(payload);
        var header = Canonical(f, native, budget);
        var head = header.Hash;
        for (var i = 0; i < payload.Events.Length; i++)
        {
            f.Reset(); f.Number(i); f.Text(head, 64);
            f.Event(Need(payload.Events[i]));
            f.Receipt(Need(payload.Receipts[i]));
            f.Effect(Need(payload.Effects[i]));
            var item = Canonical(f, native, budget);
            texts.Add(item.Text); head = item.Hash;
        }
        return new(header.Text, texts.MoveToImmutable(), head);
    }

    private static (string Text, string Hash) Canonical(OwnedRecoveryFields fields, CapacityOperationBudget native,
        OwnedRecoveryBudget budget)
    {
        var bound = fields.EncodedBound;
        Require(bound <= budget.Limits.CanonicalBytes);
        var encoded = BoundedCanonical.Encode(native, bound, fields.MaximumBits + 1, fields.Array, hash: true);
        budget.Copy(checked(2L * encoded.Count));
        return (encoded.Text(), encoded.Hash);
    }

    internal static void ValidateState(ReservationAccountState state, int bits, CapacityProfile profile, OwnedRecoveryBudget budget)
    {
        PrepayArithmetic(8, bits, profile, budget); budget.Visit(35);
        Require(state.Version.Sign > 0 && state.Head != Guid.Empty &&
            state.Granted.IsNonnegative && state.Remaining.IsNonnegative && state.Consumed.IsNonnegative && state.Released.IsNonnegative);
        Same(state.Remaining + state.Consumed + state.Released, state.Granted, 4, budget);
    }

    internal static void PrepayArithmetic(int nodes, int bits, CapacityProfile p, OwnedRecoveryBudget budget)
    {
        var b = checked(bits + 2);
        Require(b <= p.Limits.IntegerBits && b <= p.Limits.ProductBits);
        budget.Native(new(0, b, nodes, 0,
            checked(nodes * ResourceProof.NodeBytes(b, p.Limits.AllocationSafetyFactor)),
            checked(nodes * ResourceProof.NodeWork(b, p.Limits.WorkSafetyFactor)), 0, 0));
    }

    internal static void Same<T>(T a, T b, int leaves, OwnedRecoveryBudget budget)
    {
        budget.Compare(checked(2L * leaves * (128L + (budget.Limits.IntegerBits + 7L) / 8)));
        Require(EqualityComparer<T>.Default.Equals(a, b));
    }

    internal static void Equal(string a, string b, OwnedRecoveryBudget budget)
    {
        Need(a); Need(b);
        Require(a.Length <= budget.Limits.CanonicalBytes && b.Length <= budget.Limits.CanonicalBytes);
        budget.Compare(checked(2L * (a.Length + (long)b.Length)));
        Require(string.Equals(a, b, StringComparison.Ordinal));
    }

    internal static T Need<T>(T? value) where T : class => value ?? throw new ArgumentException("missing-evidence");
    internal static void Require(bool value) { if (!value) throw new ArgumentException("inconsistent-evidence"); }
}
