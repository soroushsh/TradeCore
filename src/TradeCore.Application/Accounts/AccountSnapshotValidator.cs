using TradeCore.Application.Precision;
using TradeCore.Exchange.Abstractions;

namespace TradeCore.Application.Accounts;

/// <summary>Explicit fixture/caller policy; no approved production freshness defaults.</summary>
public sealed record AccountSnapshotPolicy(TimeSpan MaximumAge, TimeSpan MaximumClockSkew, int MaximumRecords);
public enum SnapshotValidationStatus { Rejected, Valid, Duplicate }
public sealed record SnapshotValidation(SnapshotValidationStatus Status, string Code)
{
    public bool IsUsableObservation => Status is SnapshotValidationStatus.Valid or SnapshotValidationStatus.Duplicate;
    public bool AuthorizesNewExposure => false;
}

public static class AccountSnapshotValidator
{
    public static SnapshotValidation Validate(AccountBinding expected, AccountReadResult? read,
        DateTimeOffset now, AccountSnapshotPolicy policy, AccountSnapshot? previous = null)
    {
        static SnapshotValidation Reject(string code) => new(SnapshotValidationStatus.Rejected, code);
        if (policy is null || policy.MaximumAge <= TimeSpan.Zero || policy.MaximumClockSkew < TimeSpan.Zero ||
            policy.MaximumClockSkew > policy.MaximumAge || policy.MaximumRecords <= 0)
            return Reject("invalid_policy");
        if (!ValidBinding(expected)) return Reject("invalid_binding");
        if (read is null || !Enum.IsDefined(read.Error)) return Reject("invalid_response");
        if (read.Error != AccountReadError.None)
            return Reject(read.Snapshot is null ? "provider_" + read.Error : "contradictory_response");
        if (read.Snapshot is not { } s || s.Binding != expected) return Reject("account_identity");
        if (s.Metadata is not { } m || !ValidId(m.ObservationId) || s.Balances is not { } b ||
            s.Positions.IsDefault || s.OpenOrders.IsDefault || s.Positions.Length > policy.MaximumRecords ||
            s.OpenOrders.Length > policy.MaximumRecords) return Reject("invalid_envelope");
        if (m.Completeness != AccountDataCompleteness.Complete) return Reject("incomplete");
        if (m.ExchangeTime is not { } sourceTime) return Reject("missing_exchange_time");
        if (m.ReceivedAt == default || sourceTime == default ||
            m.ReceivedAt - now > policy.MaximumClockSkew || sourceTime - m.ReceivedAt > policy.MaximumClockSkew ||
            sourceTime - now > policy.MaximumClockSkew) return Reject("invalid_chronology");
        if (now - sourceTime > policy.MaximumAge || now - m.ReceivedAt > policy.MaximumAge)
            return Reject("stale");
        if (m.Sequence is < 0 || (m.Sequence.HasValue != (m.SequenceEpoch is not null)) ||
            (m.SequenceEpoch is not null && !ValidId(m.SequenceEpoch)) ||
            (m.SourceVersion is not null && !ValidId(m.SourceVersion))) return Reject("invalid_sequence");
        if (b.WalletBalance is null || b.TotalEquity is null || b.AvailableBalance is null ||
            b.UsedMargin is null || b.MaintenanceMargin is null || b.UnrealizedPnl is null)
            return Reject("missing_balance");
        // Wallet/equity/PnL may be negative. Never derive available from equity minus margin.
        if (b.AvailableBalance < 0m || b.UsedMargin < 0m || b.MaintenanceMargin < 0m)
            return Reject("contradictory_balance");
        if (!Enum.IsDefined(b.AvailableSemantics) || (b.SemanticsVersion is not null && !ValidId(b.SemanticsVersion)) ||
            (b.AvailableSemantics != AvailableBalanceSemantics.Unknown && !ValidId(b.SemanticsVersion)))
            return Reject("invalid_balance_semantics");
        var positions = new Dictionary<string, AccountPosition>(StringComparer.Ordinal);
        foreach (var p in s.Positions)
        {
            if (p is null || !ValidId(p.ExternalPositionId) || !ValidId(p.InstrumentId) ||
                p.Side is not (PositionSide.Long or PositionSide.Short) || p.Quantity is null or <= 0m ||
                p.EntryPrice is null or <= 0m || p.MarkPrice is null or <= 0m || p.LiquidationPrice is <= 0m ||
                p.InitialMargin is null or < 0m || p.MaintenanceMargin is null or < 0m || p.UnrealizedPnl is null ||
                p.MarginMode is not (MarginMode.Cross or MarginMode.Isolated) || !positions.TryAdd(p.ExternalPositionId, p))
                return Reject("invalid_position");
        }
        var orders = new HashSet<string>(StringComparer.Ordinal);
        foreach (var o in s.OpenOrders)
        {
            if (o is null || !ValidId(o.ExternalOrderId) || !ValidId(o.InstrumentId) ||
                o.Side is not (PositionSide.Long or PositionSide.Short) ||
                o.Status is not (ObservedOrderStatus.Open or ObservedOrderStatus.PartiallyFilled) ||
                o.Quantity is null or <= 0m || o.FilledQuantity is null or < 0m || o.RemainingQuantity is null or <= 0m ||
                o.FilledQuantity >= o.Quantity || o.ReservedMargin is null or < 0m || !orders.Add(o.ExternalOrderId))
                return Reject("invalid_order");
            try
            {
                if (DecimalPrecision.AddExact(o.FilledQuantity.Value, o.RemainingQuantity.Value) != o.Quantity ||
                    (o.Status == ObservedOrderStatus.Open && o.FilledQuantity != 0m) ||
                    (o.Status == ObservedOrderStatus.PartiallyFilled && o.FilledQuantity <= 0m))
                    return Reject("contradictory_order");
            }
            catch (OverflowException) { return Reject("contradictory_order"); }
            if (o.ExternalPositionId is not null && (!positions.TryGetValue(o.ExternalPositionId, out var p) ||
                p.InstrumentId != o.InstrumentId)) return Reject("inconsistent_position_order");
        }
        if (previous is null) return new(SnapshotValidationStatus.Valid, "valid");
        if (previous.Metadata is null || !Validate(expected, AccountReadResult.Success(previous),
            previous.Metadata.ReceivedAt, policy).IsUsableObservation) return Reject("invalid_previous");
        var before = previous.Metadata;
        if (m.ReceivedAt < before.ReceivedAt || sourceTime < before.ExchangeTime) return Reject("regressed_time");
        // A reset/wrap/change of sequence stream needs explicit future reconciliation, never automatic acceptance.
        if (m.Sequence.HasValue != before.Sequence.HasValue || m.SequenceEpoch != before.SequenceEpoch ||
            m.Sequence < before.Sequence) return Reject("regressed_sequence");
        var samePayload = SameSourcePayload(s, previous);
        var sameIdentity = m.ObservationId == before.ObservationId ||
            (m.Sequence is not null && m.Sequence == before.Sequence) ||
            (m.SourceVersion is not null && m.SourceVersion == before.SourceVersion);
        if (sameIdentity) return samePayload ? new(SnapshotValidationStatus.Duplicate, "duplicate") : Reject("conflicting_duplicate");
        return new(SnapshotValidationStatus.Valid, "valid");
    }

    internal static bool ValidId(string? value) => !string.IsNullOrWhiteSpace(value) && value.Length <= 256 &&
        !value.Any(char.IsControl);
    internal static bool ValidBinding(AccountBinding? b) => b?.Owner is { } o && o.UserId != Guid.Empty &&
        o.AccountId != Guid.Empty && ValidId(b.ExchangeId) && ValidId(b.ExternalAccountId) && ValidId(b.SettlementAsset);

    private static bool SameSourcePayload(AccountSnapshot a, AccountSnapshot b) =>
        a.Binding == b.Binding && a.Balances == b.Balances &&
        // Receipt time may change on retransmission. All source metadata remains bound.
        a.Metadata with { ReceivedAt = b.Metadata.ReceivedAt } == b.Metadata &&
        a.Positions.OrderBy(x => x.ExternalPositionId, StringComparer.Ordinal).SequenceEqual(
            b.Positions.OrderBy(x => x.ExternalPositionId, StringComparer.Ordinal)) &&
        a.OpenOrders.OrderBy(x => x.ExternalOrderId, StringComparer.Ordinal).SequenceEqual(
            b.OpenOrders.OrderBy(x => x.ExternalOrderId, StringComparer.Ordinal));
}
