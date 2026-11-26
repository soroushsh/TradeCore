namespace TradeCore.Application.Risk;

public enum ClosingSide { Unknown, Buy, Sell }
public enum ProtectionKind { Unknown, StopLoss, TakeProfit }
public enum ProtectionStatus { Active, Filled, Cancelled }
public enum PositionActionKind { Unknown, Close, AddProtection, UpdateProtection, CancelProtection, ExecuteProtection }

public sealed record Protection(Guid Id, ProtectionKind Kind, ClosingSide Side, decimal TriggerPrice, decimal Quantity, ProtectionStatus Status);
public sealed record PositionActionState(Guid UserId, Guid PositionId, long Version, TradeDirection Direction,
    bool IsOpen, decimal Quantity, decimal QuantityStep, decimal PriceTick, IReadOnlyList<Protection> Protections);
public sealed record PositionActionRequest(Guid UserId, Guid PositionId, long ExpectedVersion, string IdempotencyKey,
    PositionActionKind Kind, ClosingSide Side = ClosingSide.Unknown, decimal Quantity = 0m,
    Guid? ProtectionId = null, ProtectionKind ProtectionKind = ProtectionKind.Unknown,
    decimal TriggerPrice = 0m, decimal MarketPrice = 0m);
public sealed record PositionActionDecision(bool Accepted, string Reason, PositionActionState? NextState);

/// <summary>
/// Validates a position action against a trusted snapshot. An accepted decision is not
/// an execution authorization until its version and idempotency key are atomically
/// committed with the fill, position and protections by the caller's durable store.
/// Close and ExecuteProtection quantities represent actual fills, not requested or
/// reserved quantities; unfilled quantities must never reduce position state.
/// </summary>
public interface IPositionActionValidator
{
    PositionActionDecision Validate(PositionActionState state, PositionActionRequest request);
}

public sealed class PositionActionValidator : IPositionActionValidator
{
    // Match the existing numeric(28,10) persistence bounds; arithmetic stays exact.
    private const decimal MaximumQuantity = 999999999999999999m;
    private static bool ValidQuantity(decimal value) => value >= 0m && value <= MaximumQuantity && decimal.Round(value, 10) == value;
    public PositionActionDecision Validate(PositionActionState state, PositionActionRequest request)
    {
        static PositionActionDecision Reject(string reason) => new(false, reason, null);
        try
        {
            if (state is null || request is null || request.UserId == Guid.Empty || request.PositionId == Guid.Empty ||
                state.UserId != request.UserId || state.PositionId != request.PositionId) return Reject("not_found");
            if (string.IsNullOrWhiteSpace(request.IdempotencyKey) || request.IdempotencyKey.Length > 128) return Reject("invalid_idempotency_key");
            if (state.Version < 0 || request.ExpectedVersion != state.Version || state.Version == long.MaxValue) return Reject("version_conflict");
            if (!state.IsOpen || state.Quantity <= 0m) return Reject("position_closed");
            if (state.Direction is not (TradeDirection.Long or TradeDirection.Short) || !ValidQuantity(state.Quantity) || !ValidQuantity(state.QuantityStep) || state.QuantityStep <= 0m ||
                state.PriceTick <= 0m || state.Quantity % state.QuantityStep != 0m || state.Protections is null)
                return Reject("invalid_position");
            var side = state.Direction == TradeDirection.Long ? ClosingSide.Sell : ClosingSide.Buy;
            var orders = state.Protections.ToArray();
            if (orders.Any(x => x is null || x.Id == Guid.Empty || x.Kind is not (ProtectionKind.StopLoss or ProtectionKind.TakeProfit) ||
                    !Enum.IsDefined(x.Status) || x.Side != side || x.TriggerPrice <= 0m || x.TriggerPrice % state.PriceTick != 0m ||
                    !ValidQuantity(x.Quantity) || x.Quantity % state.QuantityStep != 0m || (x.Status == ProtectionStatus.Active && x.Quantity <= 0m)) ||
                orders.Select(x => x.Id).Distinct().Count() != orders.Length ||
                orders.Count(x => x.Status == ProtectionStatus.Active && x.Kind == ProtectionKind.StopLoss) > 1 ||
                orders.Any(x => x.Status == ProtectionStatus.Active && x.Kind == ProtectionKind.StopLoss && x.Quantity > state.Quantity) ||
                orders.Where(x => x.Status == ProtectionStatus.Active && x.Kind == ProtectionKind.TakeProfit).Sum(x => x.Quantity) > state.Quantity)
                return Reject("invalid_position");

            if (request.Kind is not (PositionActionKind.Close or PositionActionKind.AddProtection or PositionActionKind.UpdateProtection or PositionActionKind.CancelProtection or PositionActionKind.ExecuteProtection)) return Reject("invalid_action");
            var index = request.ProtectionId is Guid id ? Array.FindIndex(orders, x => x.Id == id) : -1;
            if (request.Kind is PositionActionKind.UpdateProtection or PositionActionKind.CancelProtection or PositionActionKind.ExecuteProtection)
                if (index < 0 || orders[index].Status != ProtectionStatus.Active) return Reject("protection_not_found");

            if (request.Kind == PositionActionKind.CancelProtection)
                orders[index] = orders[index] with { Status = ProtectionStatus.Cancelled, Quantity = 0m };
            else
            {
                if (request.Side != side) return Reject("invalid_closing_side");
                if (!ValidQuantity(request.Quantity) || request.Quantity <= 0m || request.Quantity % state.QuantityStep != 0m || request.Quantity > state.Quantity) return Reject("invalid_close_quantity");
                if (request.Kind is PositionActionKind.AddProtection or PositionActionKind.UpdateProtection)
                {
                    var kind = request.Kind == PositionActionKind.AddProtection ? request.ProtectionKind : orders[index].Kind;
                    if (kind is not (ProtectionKind.StopLoss or ProtectionKind.TakeProfit) || request.ProtectionId is null || request.ProtectionId == Guid.Empty ||
                        request.MarketPrice <= 0m || request.MarketPrice % state.PriceTick != 0m || request.TriggerPrice <= 0m || request.TriggerPrice % state.PriceTick != 0m)
                        return Reject("invalid_protection");
                    var below = (state.Direction == TradeDirection.Long) == (kind == ProtectionKind.StopLoss);
                    if (below ? request.TriggerPrice >= request.MarketPrice : request.TriggerPrice <= request.MarketPrice) return Reject("invalid_trigger");
                    if (request.Kind == PositionActionKind.AddProtection && index >= 0) return Reject("duplicate_protection");
                    if (orders.Where((x, i) => i != index && x.Status == ProtectionStatus.Active).Any(x => x.Kind == kind && (kind == ProtectionKind.StopLoss || x.TriggerPrice == request.TriggerPrice))) return Reject("duplicate_protection");
                    if (kind == ProtectionKind.TakeProfit && orders.Where((x, i) => i != index && x.Status == ProtectionStatus.Active && x.Kind == kind).Sum(x => x.Quantity) + request.Quantity > state.Quantity) return Reject("protection_exceeds_position");
                    var protection = new Protection(request.ProtectionId.Value, kind, side, request.TriggerPrice, request.Quantity, ProtectionStatus.Active);
                    if (index < 0) orders = [.. orders, protection]; else orders[index] = protection;
                }
                else
                {
                    if (request.Kind == PositionActionKind.ExecuteProtection)
                    {
                        var protection = orders[index];
                        if (request.Quantity > protection.Quantity || request.MarketPrice <= 0m || request.MarketPrice % state.PriceTick != 0m) return Reject("invalid_protection_fill");
                        var triggersBelow = (state.Direction == TradeDirection.Long) == (protection.Kind == ProtectionKind.StopLoss);
                        if (triggersBelow ? request.MarketPrice > protection.TriggerPrice : request.MarketPrice < protection.TriggerPrice) return Reject("not_triggered");
                        var left = protection.Quantity - request.Quantity;
                        orders[index] = protection with { Quantity = left, Status = left == 0m ? ProtectionStatus.Filled : ProtectionStatus.Active };
                    }
                    var remaining = state.Quantity - request.Quantity;
                    // OCO-equivalent: shrink/cancel the stop and targets atomically on every reduction.
                    var takeCapacity = remaining;
                    for (var i = 0; i < orders.Length; i++)
                    {
                        var order = orders[i]; if (order.Status != ProtectionStatus.Active) continue;
                        var allowed = order.Kind == ProtectionKind.StopLoss ? remaining : takeCapacity;
                        var keep = Math.Min(order.Quantity, allowed);
                        orders[i] = order with { Quantity = keep, Status = keep == 0m ? ProtectionStatus.Cancelled : ProtectionStatus.Active };
                        if (order.Kind == ProtectionKind.TakeProfit) takeCapacity -= keep;
                    }
                    return new(true, "", state with { Version = state.Version + 1, Quantity = remaining, IsOpen = remaining > 0m, Protections = Array.AsReadOnly(orders) });
                }
            }
            return new(true, "", state with { Version = state.Version + 1, Protections = Array.AsReadOnly(orders) });
        }
        catch (OverflowException) { return Reject("arithmetic_overflow"); }
    }
}
