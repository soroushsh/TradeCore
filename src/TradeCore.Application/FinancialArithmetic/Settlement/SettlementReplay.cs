using System.Numerics;
using TradeCore.Application.FinancialArithmetic.Capacity;

namespace TradeCore.Application.FinancialArithmetic.Settlement;

/// <summary>Immutable admission provenance of the ORIGINAL command, not the position's
/// current profile. Persist this with the receipt; never infer it from the latest profile.</summary>
public sealed record SettlementReplayProfile(string Id, int Version, string Hash);

/// <summary>Authenticated storage facts supplied exclusively by a trusted application-owned
/// replay source. The fingerprint detects substitution/corruption; an unkeyed hash by itself
/// does NOT prove commitment or authenticity. No persistent provider is implemented here.</summary>
public sealed record SettlementReplayRecord(int FormatVersion, string RequestGrammar,
    SettlementReplayProfile Profile, SettlementReceipt Receipt, string ReceiptFingerprint);

/// <summary>Read-only authority boundary. Resolve must return immutable, authenticated COMMITTED
/// receipt/provenance/fingerprint from one account-scoped snapshot, or null. It must not accept
/// client receipt data, recompute an expected fingerprint from untrusted returned data, or mutate
/// capacity. Enforce bounded lookup and caller ownership in a future provider. Do not register
/// a client-controlled implementation. This interface does not implement durable idempotency.</summary>
public interface ISettlementReplaySource
{
    SettlementReplayRecord? Resolve(Guid userId, Guid accountId, string idempotencyKey);
}

/// <summary>Bounded integrity encoding of a receipt, using an EXPLICIT verification budget.
/// This is neither authentication nor commit authorization. A future trusted provider must
/// retain the expected fingerprint atomically after complete write-set validation/commit.</summary>
public static class SettlementReplayIntegrity
{
    public const int FormatVersion = 1;
    public const string RequestGrammar = "exact-reduce-fill-v1";

    public static string Fingerprint(SettlementReceipt receipt, SettlementReplayProfile profile,
        CapacityOperationBudget verificationBudget)
    {
        ArgumentNullException.ThrowIfNull(receipt); ArgumentNullException.ThrowIfNull(profile);
        ArgumentNullException.ThrowIfNull(verificationBudget);
        var p = verificationBudget.Profile;
        if (profile.Id != p.Id || profile.Version != p.Version || profile.Hash != p.Hash)
            throw new ArgumentException("Historical verification profile required.");
        if (receipt.Identity is null || receipt.Fill?.Identity is null || receipt.Fill.Allocation is null ||
            receipt.Fill.Allocation.Before is null || receipt.Fill.Allocation.After is null ||
            receipt.Fill.Allocation.BeforeSettlement is null || receipt.Fill.Allocation.AfterSettlement is null ||
            receipt.Position is null || receipt.Order?.Before is null || receipt.Order.After is null || receipt.Balances is null)
            throw new ArgumentException("Incomplete retained receipt.");
        BoundedCanonical.RequireId(receipt.IdempotencyKey, p.Limits);
        if (!Digest(receipt.RequestHash)) throw new ArgumentException("Invalid retained request hash.");
        // Complete flat schema: fewer than 100 fields. Charge before formatting GUIDs,
        // BigIntegers, allocating the field array/encoding buffer or hashing.
        var bytes = checked(8192L + 100L * (BoundedCanonical.DecimalDigitsUpperBound(p.Limits.IntegerBits) + 2L)
            + 8L * p.Limits.IdentifierBytes);
        return BoundedCanonical.Encode(verificationBudget, bytes, p.Limits.IntegerBits, () => {
            var f = receipt.Fill; var a = f.Allocation; var i = receipt.Identity; var fi = f.Identity;
            var before = receipt.Order.Before; var after = receipt.Order.After;
            return ["settlement-receipt-evidence-v1", RequestGrammar, profile.Id, profile.Version, profile.Hash,
                i.UserId.ToString("D"), i.AccountId.ToString("D"), i.PositionId.ToString("D"), i.OrderId.ToString("D"), i.FillId.ToString("D"),
                receipt.IdempotencyKey, receipt.RequestHash,
                fi.UserId.ToString("D"), fi.AccountId.ToString("D"), fi.PositionId.ToString("D"), fi.OrderId.ToString("D"), fi.FillId.ToString("D"),
                f.Quantity.Value, f.EffectivePrice.Value, f.ExitNotional.Value, f.Fee.Value, f.ReleasedMargin.Value,
                a.Before.Remaining.Value, a.Before.Cost.Numerator, a.Before.Cost.Denominator, a.Before.Gross.Numerator, a.Before.Gross.Denominator,
                a.After.Remaining.Value, a.After.Cost.Numerator, a.After.Cost.Denominator, a.After.Gross.Numerator, a.After.Gross.Denominator,
                a.BeforeSettlement.Posted.Value, a.BeforeSettlement.Residual.Numerator, a.BeforeSettlement.Residual.Denominator,
                a.AfterSettlement.Posted.Value, a.AfterSettlement.Residual.Numerator, a.AfterSettlement.Residual.Denominator,
                a.EconomicChange.Numerator, a.EconomicChange.Denominator, a.PostedChange.Value, a.ResidualChange.Numerator, a.ResidualChange.Denominator,
                receipt.AccountVersion, receipt.Position.PreviousVersion, receipt.Position.NextVersion,
                receipt.Position.Before.Value, receipt.Position.After.Value, receipt.Position.IsOpen ? 1 : 0,
                before.Version, before.Quantity.Value, before.Filled.Value, (int)before.ClosingDirection, before.ReduceOnly ? 1 : 0,
                after.Version, after.Quantity.Value, after.Filled.Value, (int)after.ClosingDirection, after.ReduceOnly ? 1 : 0,
                receipt.Balances.Available.Value, receipt.Balances.PositionMargin.Value, receipt.Balances.Deficit.Value];
        }, hash: true).Hash;
    }

    internal static bool Digest(string? value) => value is { Length: 64 } &&
        value.All(c => c is >= '0' and <= '9' or >= 'A' and <= 'F');

    internal static SettlementResult Resolve(SettlementReplayRecord record, SettlementReceipt? candidate,
        SettlementMarket market, SettlementRequest request, ICapacityProfileRegistry registry,
        CapacityOperationBudget closeBudget, CapacityOperationBudget verificationBudget)
    {
        if (ReferenceEquals(closeBudget, verificationBudget)) throw new ArgumentException("Replay requires a separate verification budget.");
        if (record.FormatVersion != FormatVersion || record.RequestGrammar != RequestGrammar || record.Profile is null || record.Receipt?.Identity is null)
            throw new ArgumentException("Unsupported retained provenance.");
        var historical = registry.Find(record.Profile.Id, record.Profile.Version);
        if (historical is null || historical.Hash != record.Profile.Hash || verificationBudget.Profile.Hash != historical.Hash)
            throw new ArgumentException("Historical profile unavailable or changed.");
        var receipt = record.Receipt;
        if (receipt.Identity.UserId != request.Identity.UserId || receipt.Identity.AccountId != request.Identity.AccountId ||
            receipt.IdempotencyKey != request.IdempotencyKey || !Digest(record.ReceiptFingerprint))
            throw new ArgumentException("Retained receipt scope mismatch.");
        var fingerprint = Fingerprint(receipt, record.Profile, verificationBudget);
        if (fingerprint != record.ReceiptFingerprint)
            throw new ArgumentException("Retained receipt integrity mismatch.");
        if (candidate is not null && !ReferenceEquals(candidate, receipt) &&
            (Fingerprint(candidate, record.Profile, verificationBudget) != fingerprint || candidate != receipt))
            throw new ArgumentException("Untrusted receipt substitution.");
        // Keep the ORIGINAL v1 command grammar/profile. Current position policy is irrelevant
        // to replay; no financial formula, new plan, outbox or reservation event is evaluated.
        var hash = ExactSettlementPlanner.HashRequest(market, request, historical, verificationBudget);
        return hash == receipt.RequestHash
            ? new(SettlementStatus.Replay, "replay-intent", Receipt: receipt)
            : new(SettlementStatus.IdempotencyConflict, "idempotency-conflict");
    }
}
