using System.Collections.Immutable;
using TradeCore.Application.FinancialArithmetic.Reservations;
using TradeCore.Application.Precision;
using TradeCore.Exchange.Abstractions;

namespace TradeCore.Application.Accounts;

public enum InternalCommitmentKind { PendingOrder, FilledPosition, Protective, UnknownOrder }

/// <summary>Host-created, disjoint commitment facts in one owned coherent internal view.
/// FinancialHold is settlement-asset margin, independent of the four retained resource dimensions.
/// Quantity is remaining quantity for an order, active quantity for a position.
/// Shared backing must appear once; these facts are not accepted from an HTTP client.</summary>
public sealed record InternalAccountCommitment(Guid Id, InternalCommitmentKind Kind, string InstrumentId,
    PositionSide Side, string? ExternalId, decimal Quantity, decimal FinancialHold, ReservationAmounts Resources);
public sealed record InternalAccountCommitments(AccountBinding Binding, long Version, bool Complete,
    ImmutableArray<InternalAccountCommitment> Commitments);

/// <summary>Observation only. Even a usable availability estimate grants no financial capability.
/// All commitments are retained unchanged on success AND rejection; no partial plan is published.</summary>
public sealed record AccountReconciliationResult(bool HasUsableAvailability, string Code,
    decimal? AdditionalInternalHold, decimal? ObservedUncommittedAvailability,
    ImmutableArray<InternalAccountCommitment> RetainedCommitments,
    ReservationAmounts? ResourcesBefore, ReservationAmounts? ResourcesRetained)
{
    public bool AuthorizesNewExposure => false;
    public ReservationAmounts ResourcesReleased => ReservationAmounts.Zero;
}

public static class AccountReconciliation
{
    public static AccountReconciliationResult Reconcile(AccountBinding binding, AccountReadResult? read,
        InternalAccountCommitments? internalState, DateTimeOffset now, AccountSnapshotPolicy policy,
        AccountSnapshot? previous = null)
    {
        var retained = internalState?.Commitments ?? [];
        ReservationAmounts? total = null;
        AccountReconciliationResult Hold(string code) => new(false, code, null, null, retained, total, total);
        if (internalState is null || internalState.Binding != binding || internalState.Version < 0 ||
            !internalState.Complete || retained.IsDefault || policy is null || policy.MaximumRecords <= 0 ||
            retained.Length > policy.MaximumRecords) return Hold("invalid_internal_state");
        var ids = new HashSet<Guid>();
        var references = new HashSet<(InternalCommitmentKind, string)>();
        var resourceTotal = ReservationAmounts.Zero;
        foreach (var c in retained)
        {
            if (c is null || c.Id == Guid.Empty || !ids.Add(c.Id) || !Enum.IsDefined(c.Kind) ||
                !AccountSnapshotValidator.ValidId(c.InstrumentId) || c.Side is not (PositionSide.Long or PositionSide.Short) ||
                c.Quantity <= 0m || c.FinancialHold < 0m ||
                c.Resources is null || !c.Resources.IsNonnegative ||
                (c.ExternalId is not null && (!AccountSnapshotValidator.ValidId(c.ExternalId) ||
                    !references.Add((c.Kind, c.ExternalId))))) return Hold("invalid_commitment");
            resourceTotal += c.Resources;
        }
        total = resourceTotal;
        var validation = AccountSnapshotValidator.Validate(binding, read, now, policy, previous);
        if (!validation.IsUsableObservation) return Hold(validation.Code);
        var snapshot = read!.Snapshot!;
        if (snapshot.Balances.AvailableSemantics != AvailableBalanceSemantics.ExcludesPositionAndOpenOrderMargin)
            return Hold("unknown_available_semantics");
        var additional = 0m;
        try
        {
            foreach (var c in retained)
            {
                // UNKNOWN cannot be made final by a complete list, or by an apparently matching row.
                if (c.Kind == InternalCommitmentKind.UnknownOrder) return Hold("unknown_internal_order");
                var covered = 0m;
                if (c.Kind == InternalCommitmentKind.FilledPosition)
                {
                    var p = snapshot.Positions.SingleOrDefault(x => x.ExternalPositionId == c.ExternalId);
                    if (p is null || p.InstrumentId != c.InstrumentId || p.Side != c.Side || p.Quantity != c.Quantity)
                        return Hold("unresolved_position");
                    covered = Math.Min(c.FinancialHold, p.InitialMargin!.Value);
                }
                else if (c.Kind == InternalCommitmentKind.PendingOrder && c.ExternalId is not null)
                {
                    var o = snapshot.OpenOrders.SingleOrDefault(x => x.ExternalOrderId == c.ExternalId);
                    if (o is null || o.InstrumentId != c.InstrumentId || o.Side != c.Side || o.RemainingQuantity != c.Quantity)
                        return Hold("unresolved_order");
                    covered = Math.Min(c.FinancialHold, o.ReservedMargin!.Value);
                }
                // Unsubmitted commitments and separately held protective margin remain local holds.
                additional = DecimalPrecision.AddExact(additional, DecimalPrecision.AddExact(c.FinancialHold, -covered));
            }
            var available = DecimalPrecision.AddExact(snapshot.Balances.AvailableBalance!.Value, -additional);
            if (available < 0m) return Hold("insufficient_observed_availability");
            return new(true, validation.Status == SnapshotValidationStatus.Duplicate ? "duplicate_retained" : "observed",
                additional, available, retained, total, total);
        }
        catch (OverflowException) { return Hold("unsupported_decimal_precision"); }
    }
}
