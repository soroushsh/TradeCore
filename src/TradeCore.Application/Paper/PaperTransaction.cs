using TradeCore.Application.Precision;

namespace TradeCore.Application.Paper;

// A transaction plan is internal backend data, not an authorization or a client DTO.
// The store must construct it from locked, trusted state and run all risk checks in the
// same transaction. Successful validation alone never permits an order to execute.
// RequestHash is computed by trusted backend code from a canonical request, never accepted from a client.
public sealed record PaperOperationIdentity(Guid UserId, Guid AccountId, string IdempotencyKey, string RequestHash);
public abstract record PaperOperation(PaperOperationIdentity Identity);
public sealed record PaperSubmitOrder(PaperOperationIdentity Identity, Guid RiskProfileId, string Symbol,
    string Side, string OrderType, decimal? RequestedQuantity, decimal? LimitPrice, decimal StopPrice) : PaperOperation(Identity);
public sealed record PaperMatchOrder(PaperOperationIdentity Identity, Guid OrderId, string MarketFrameId) : PaperOperation(Identity);
public sealed record PaperClosePosition(PaperOperationIdentity Identity, Guid PositionId, decimal Quantity, string MarketFrameId) : PaperOperation(Identity);
public sealed record PaperCancelOrder(PaperOperationIdentity Identity, Guid OrderId) : PaperOperation(Identity);
public sealed record PaperManageProtection(PaperOperationIdentity Identity, Guid PositionId, Guid ProtectionId,
    string Action, string Kind, decimal Quantity, decimal TriggerPrice) : PaperOperation(Identity);
public sealed record PaperMatchProtection(PaperOperationIdentity Identity, Guid PositionId, Guid ProtectionId,
    string MarketFrameId) : PaperOperation(Identity);
public sealed record PaperBalanceProjection(decimal Balance, decimal ReservedMargin);
public sealed record PaperOrderChange(Guid Id, decimal Quantity, decimal FilledBefore, decimal FilledAfter);
public sealed record PaperPositionChange(Guid Id, long ExpectedVersion, decimal QuantityBefore, decimal QuantityAfter);
public sealed record PaperFillChange(Guid Id, Guid OrderId, Guid PositionId, string FillKey, decimal Quantity,
    decimal PositionDelta, decimal Price, decimal Fee, decimal RealizedPnl);
public sealed record PaperPosting(Guid Id, string PostingKey, Guid? FillId, decimal BalanceChange, decimal MarginChange);
public sealed record PaperProtectionChange(Guid Id, Guid PositionId, decimal Quantity, string State);
public sealed record PaperOutboxEvent(Guid Id, string EventKey, string PayloadJson);
public sealed record PaperTransactionPlan(PaperOperationIdentity Identity, long ExpectedAccountVersion,
    PaperBalanceProjection Before, PaperBalanceProjection After,
    IReadOnlyList<PaperOrderChange> Orders, IReadOnlyList<PaperPositionChange> Positions,
    IReadOnlyList<PaperFillChange> Fills, IReadOnlyList<PaperPosting> Postings,
    IReadOnlyList<PaperProtectionChange> Protections, IReadOnlyList<PaperOutboxEvent> Events,
    string ReceiptJson);

/// <summary>
/// A single operation must lock the owned account and all affected positions, load
/// and reconcile authoritative state, validate entry or position risk, create and
/// validate a plan, and persist every plan component and receipt in one transaction.
/// Idempotency lookup and creation belong to that same transaction. Implementations
/// must never expose a plan or stale risk preview as authority to place an order.
/// </summary>
public interface IPaperTransactionStore
{
    Task<PaperTransactionResult> ExecuteAsync(PaperOperation operation, CancellationToken cancellationToken);
}
public sealed record PaperTransactionResult(bool Committed, bool Replayed, string Code, string? ReceiptJson);

/// <summary>Checks the internal arithmetic of a transaction plan; it does not authorize execution.</summary>
public static class PaperTransactionGuard
{
    // Existing callers retain the draft storage boundary; future stores must supply
    // their reviewed column policies and still validate every actual EF/SQL write.
    public static string? Validate(PaperTransactionPlan plan) => ValidateCore(plan, PaperDecimal.IsSupported);
    public static string? Validate(PaperTransactionPlan plan, NumericStoragePolicy storagePolicy) =>
        ValidateCore(plan, storagePolicy.CanStoreExactly);

    private static string? ValidateCore(PaperTransactionPlan plan, Func<decimal, bool> Supported)
    {
        decimal Add(decimal left, decimal right)
        {
            var value = DecimalPrecision.AddExact(left, right);
            if (!Supported(value)) throw new OverflowException();
            return value;
        }
        decimal Sum(IEnumerable<decimal> values)
        {
            var total=0m; foreach (var value in values) total=Add(total,value); return total;
        }
        try
        {
            if (plan is null || plan.Identity is null || plan.Identity.UserId == Guid.Empty || plan.Identity.AccountId == Guid.Empty ||
                string.IsNullOrWhiteSpace(plan.Identity.IdempotencyKey) || plan.Identity.IdempotencyKey.Length > 128 ||
                string.IsNullOrWhiteSpace(plan.Identity.RequestHash) || plan.Identity.RequestHash.Length > 64 ||
                plan.ExpectedAccountVersion < 0 || plan.ExpectedAccountVersion == long.MaxValue || plan.Before is null || plan.After is null ||
                plan.Orders is null || plan.Positions is null || plan.Fills is null || plan.Postings is null || plan.Protections is null || plan.Events is null ||
                string.IsNullOrWhiteSpace(plan.ReceiptJson)) return "invalid_plan";
            if (!Supported(plan.Before.Balance) || !Supported(plan.Before.ReservedMargin) || !Supported(plan.After.Balance) || !Supported(plan.After.ReservedMargin) ||
                plan.Before.Balance < 0m || plan.Before.ReservedMargin < 0m || plan.Before.ReservedMargin > plan.Before.Balance ||
                plan.After.Balance < 0m || plan.After.ReservedMargin < 0m || plan.After.ReservedMargin > plan.After.Balance) return "invalid_balance";
            if (plan.Orders.Any(x=>x is null || x.Id == Guid.Empty || !Supported(x.Quantity) || !Supported(x.FilledBefore) || !Supported(x.FilledAfter) || x.Quantity <= 0m || x.FilledBefore < 0m || x.FilledAfter < x.FilledBefore || x.FilledAfter > x.Quantity) ||
                plan.Orders.Select(x=>x.Id).Distinct().Count()!=plan.Orders.Count) return "invalid_order";
            if (plan.Positions.Any(x=>x is null || x.Id == Guid.Empty || x.ExpectedVersion < 0 || x.ExpectedVersion == long.MaxValue || !Supported(x.QuantityBefore) || !Supported(x.QuantityAfter) || x.QuantityBefore < 0m || x.QuantityAfter < 0m) ||
                plan.Positions.Select(x=>x.Id).Distinct().Count()!=plan.Positions.Count) return "invalid_position";
            if (plan.Fills.Any(x=>x is null || x.Id == Guid.Empty || x.OrderId == Guid.Empty || x.PositionId == Guid.Empty || string.IsNullOrWhiteSpace(x.FillKey) || x.FillKey.Length > 128 ||
                !Supported(x.Quantity) || !Supported(x.PositionDelta) || !Supported(x.Price) || !Supported(x.Fee) || !Supported(x.RealizedPnl) || x.Quantity <= 0m || x.Price <= 0m || x.Fee < 0m || Math.Abs(x.PositionDelta)!=x.Quantity) ||
                plan.Fills.Select(x=>x.Id).Distinct().Count()!=plan.Fills.Count || plan.Fills.Select(x=>(x.OrderId,x.FillKey)).Distinct().Count()!=plan.Fills.Count) return "invalid_fill";
            if (plan.Postings.Any(x=>x is null || x.Id == Guid.Empty || string.IsNullOrWhiteSpace(x.PostingKey) || x.PostingKey.Length > 128 || !Supported(x.BalanceChange) || !Supported(x.MarginChange)) ||
                plan.Postings.Select(x=>x.Id).Distinct().Count()!=plan.Postings.Count || plan.Postings.Select(x=>x.PostingKey).Distinct(StringComparer.Ordinal).Count()!=plan.Postings.Count) return "invalid_posting";
            foreach (var fill in plan.Fills)
            {
                var postings = plan.Postings.Where(x=>x.FillId==fill.Id).ToArray();
                if (postings.Length != 1 || postings[0].BalanceChange != Add(fill.RealizedPnl,-fill.Fee)) return "fill_posting_mismatch";
                if (!plan.Orders.Any(x=>x.Id==fill.OrderId) || !plan.Positions.Any(x=>x.Id==fill.PositionId)) return "fill_reference_mismatch";
            }
            if (plan.Postings.Any(x=>x.FillId.HasValue && !plan.Fills.Any(f=>f.Id==x.FillId))) return "fill_posting_mismatch";
            foreach (var order in plan.Orders)
                if (Add(order.FilledAfter,-order.FilledBefore) != Sum(plan.Fills.Where(x=>x.OrderId==order.Id).Select(x=>x.Quantity))) return "order_fill_mismatch";
            foreach (var position in plan.Positions)
                if (Add(position.QuantityAfter,-position.QuantityBefore) != Sum(plan.Fills.Where(x=>x.PositionId==position.Id).Select(x=>x.PositionDelta))) return "position_fill_mismatch";
            if (Add(plan.Before.Balance,Sum(plan.Postings.Select(x=>x.BalanceChange))) != plan.After.Balance ||
                Add(plan.Before.ReservedMargin,Sum(plan.Postings.Select(x=>x.MarginChange))) != plan.After.ReservedMargin) return "projection_mismatch";
            if (plan.Protections.Any(x=>x is null || x.Id==Guid.Empty || x.PositionId==Guid.Empty || !Supported(x.Quantity) || x.Quantity<0m || string.IsNullOrWhiteSpace(x.State)) ||
                plan.Protections.Select(x=>x.Id).Distinct().Count()!=plan.Protections.Count ||
                plan.Protections.Any(x=>!plan.Positions.Any(p=>p.Id==x.PositionId))) return "invalid_protection";
            if (plan.Events.Any(x=>x is null || x.Id==Guid.Empty || string.IsNullOrWhiteSpace(x.EventKey) || string.IsNullOrWhiteSpace(x.PayloadJson)) ||
                plan.Events.Select(x=>x.Id).Distinct().Count()!=plan.Events.Count || plan.Events.Select(x=>x.EventKey).Distinct(StringComparer.Ordinal).Count()!=plan.Events.Count) return "invalid_event";
            using var receipt = System.Text.Json.JsonDocument.Parse(plan.ReceiptJson);
            foreach (var item in plan.Events) using (System.Text.Json.JsonDocument.Parse(item.PayloadJson)) { }
            return null;
        }
        catch (OverflowException) { return "arithmetic_overflow"; }
        catch (System.Text.Json.JsonException) { return "invalid_json"; }
    }
}
