using System.Collections.Immutable;
using System.Numerics;
using System.Security.Claims;
using TradeCore.Application.FinancialArithmetic.Capacity;

namespace TradeCore.Application.FinancialArithmetic.Settlement;

/// <summary>Pure, offline linear-USDT reduction planner. Authentication is supplied by the
/// orchestration boundary, never inferred from an ActorId. Market/snapshot/receipt arguments
/// must be trusted backend facts. No IO, clock, random identity, commit or execution occurs.
/// Caller retains ONE shared close budget for planning and validation; limits are not reset here.
/// Historical replay requires a separately supplied bounded verification budget and trusted source.</summary>
public static class ExactSettlementPlanner
{
    /// <summary>A bare retained receipt is not authority. Only a trusted replay source with
    /// archived profile/integrity facts can resolve it. No persistent implementation is supplied.</summary>
    public static SettlementResult Plan(ClaimsPrincipal principal, SettlementSnapshot state,
        SettlementMarket market, SettlementRequest request, ICapacityProfileRegistry registry,
        CapacityOperationBudget budget, SettlementReceipt? retainedReceipt = null,
        ISettlementReplaySource? replaySource = null, CapacityOperationBudget? replayVerificationBudget = null)
    {
        try { return Build(principal, state, market, request, registry, budget, retainedReceipt, replaySource, replayVerificationBudget); }
        catch (CapacityExceededException e) { return new(SettlementStatus.Rejected, "capacity:" + e.Resource); }
        catch (OverflowException) { return new(SettlementStatus.Rejected, "unsupported-resource-range"); }
        catch (ArgumentException) { return new(SettlementStatus.Rejected, "invalid-settlement"); }
    }

    private static SettlementResult Build(ClaimsPrincipal principal, SettlementSnapshot s,
        SettlementMarket market, SettlementRequest r, ICapacityProfileRegistry registry,
        CapacityOperationBudget budget, SettlementReceipt? retained,
        ISettlementReplaySource? replaySource, CapacityOperationBudget? replayVerificationBudget)
    {
        ArgumentNullException.ThrowIfNull(budget);
        if (principal is null || s?.Identity is null || r?.Identity is null || market is null || registry is null ||
            s.Order is null || s.Balances is null || s.TrustedEnvelope?.Anchor is null ||
            s.Reservation?.Certificate is null || s.Reservation.Checkpoint is null)
            throw new ArgumentException("Missing owned facts.");
        // Inspect authenticated identities only. Ambiguous or missing ownership claims fail closed.
        Guid? user = null;
        foreach (var identity in principal.Identities)
            if (identity.IsAuthenticated)
                foreach (var claim in identity.FindAll(ClaimTypes.NameIdentifier))
                {
                    if (user is not null || claim.Value.Length != 36 || !Guid.TryParseExact(claim.Value, "D", out var id))
                        throw new ArgumentException("Ambiguous authenticated ownership.");
                    user = id;
                }
        var i = r.Identity;
        if (user is null || user == Guid.Empty || user != i.UserId || s.Identity != i ||
            i.AccountId == Guid.Empty || i.PositionId == Guid.Empty || i.OrderId == Guid.Empty || i.FillId == Guid.Empty)
            throw new ArgumentException("Unowned operation.");
        if (replaySource is not null)
        {
            ArgumentNullException.ThrowIfNull(replayVerificationBudget);
            if (ReferenceEquals(budget, replayVerificationBudget)) throw new ArgumentException("Separate replay verification budget required.");
            BoundedCanonical.RequireId(r.IdempotencyKey, replayVerificationBudget.Profile.Limits);
            var record = replaySource.Resolve(i.UserId, i.AccountId, r.IdempotencyKey);
            if (record is not null)
                return SettlementReplayIntegrity.Resolve(record, retained, market, r, registry, budget, replayVerificationBudget);
        }
        // A public receipt DTO or self-computed checksum is never replay authority.
        if (retained is not null) throw new ArgumentException("Authenticated retained provenance required.");
        // New plans still use the current pinned admission policy and cumulative close budget.
        budget.ChargeInfrastructure(checked(32768L * budget.Profile.Limits.AllocationSafetyFactor),
            checked(4096L * budget.Profile.Limits.WorkSafetyFactor));
        var p = budget.Profile;
        var c = s.Reservation.Certificate;
        if (registry.Find(p.Id, p.Version)?.Hash != p.Hash || c.ProfileId != p.Id ||
            c.ProfileVersion != p.Version || c.ProfileHash != p.Hash)
            throw new ArgumentException("Pinned profile required.");
        BoundedCanonical.RequireId(s.InstrumentId, p.Limits);
        var m = new BoundedArithmetic(p, budget);
        if (market.Product != SettlementProduct.LinearUsdt || market.InstrumentId != s.InstrumentId || r.Quantity.Value.Sign <= 0 || r.EffectivePrice.Value.Sign <= 0 ||
            r.ExpectedAccountVersion.Sign < 0 || r.ExpectedPositionVersion.Sign < 0 || r.ExpectedOrderVersion.Sign < 0)
            throw new ArgumentException("Invalid request.");
        var hash = HashRequest(market, r, p, budget);
        var e = s.TrustedEnvelope;
        if (!new CapacityCertificateVerifier(registry).Verify(c, e, budget).Valid)
            throw new ArgumentException("Invalid capacity certificate.");
        var old = s.Reservation.Checkpoint;
        foreach (var n in new[] { s.AccountVersion, s.PositionVersion, s.Order.Version, s.Order.Quantity.Value,
            s.Order.Filled.Value, s.PositionQuantity.Value, s.Balances.Available.Value,
            s.Balances.PositionMargin.Value, s.Balances.Deficit.Value }) m.Add(n, 0);
        if (!s.IsOpen || s.HasActiveProtections || s.AccountVersion != r.ExpectedAccountVersion ||
            s.PositionVersion != r.ExpectedPositionVersion || s.Order.Version != r.ExpectedOrderVersion ||
            !s.Order.ReduceOnly || s.Order.ClosingDirection != (e.Anchor.Side == AllocationSide.Long ? AllocationSide.Short : AllocationSide.Long) ||
            s.Order.Quantity.Value.Sign <= 0 || s.Order.Filled.Value.Sign < 0 ||
            s.Order.Filled.Value >= s.Order.Quantity.Value ||
            market.Tick.Value != e.TickUnits || market.Step.Value != e.QuantityStepUnits ||
            market.MultiplierUnits != e.MultiplierUnits || market.FeeRateUnits.Sign < 0 || market.FeeRateUnits > e.MaximumFeeRateUnits)
            throw new ArgumentException("Unsupported state or instrument.");
        var accountVersion = m.Add(s.AccountVersion, 1);
        var positionVersion = m.Add(s.PositionVersion, 1);
        var orderVersion = m.Add(s.Order.Version, 1);
        if (accountVersion > e.CounterLimit || positionVersion > e.CounterLimit || orderVersion > e.CounterLimit)
            throw new ArgumentException("Counter capacity exhausted.");
        var before = m.Evaluate(e.Anchor, new(old.ClosedQuantity), new(old.ExitNotional));
        var oldMargin = m.Subtract(e.MarginUnits, m.Prefix(e.MarginUnits, old.ClosedQuantity, e.Anchor.Quantity.Value));
        if (s.PositionQuantity != before.Remaining || s.Balances.PositionMargin.Value != oldMargin ||
            s.Balances.Available.Value != m.Subtract(old.Wallet, oldMargin) || s.Balances.Deficit.Value != old.Deficit ||
            s.Balances.Available.Value.Sign < 0 || s.Balances.Deficit.Value.Sign < 0 ||
            !m.Divide(s.Order.Quantity.Value, e.QuantityStepUnits).Remainder.IsZero ||
            !m.Divide(s.Order.Filled.Value, e.QuantityStepUnits).Remainder.IsZero)
            throw new ArgumentException("Projection mismatch.");
        var filled = m.Add(s.Order.Filled.Value, r.Quantity.Value);
        if (filled > s.Order.Quantity.Value) throw new ArgumentException("Order overfill.");
        var command = new ReservationCommand(r.IdempotencyKey, old.Version, ReservationAction.Reduce,
            p.Id, p.Version, r.Quantity.Value, r.EffectivePrice.Value, market.FeeRateUnits, 0, 0);
        var (proof, evidence) = ResourceProof.Complete(p, e);
        var commandHash = ReservationCoordinator.HashRequest(e.ScopeId, command, p, proof, evidence, budget);
        // Reuses checkpoint validation, exact reductions, prefix margin, deficit allocation,
        // metered sealing and canonical evidence. Prepare has no provider or side effects.
        var entry = ReservationCoordinator.Prepare(s.Reservation, e.ScopeId, command, p, commandHash, registry, budget).Event;
        var next = entry.Receipt.Next;
        var after = m.Evaluate(e.Anchor, new(next.ClosedQuantity), new(next.ExitNotional));
        var allocation = new SettlementAllocation(before, after, m.Decompose(before.Gross), m.Decompose(after.Gross),
            m.Subtract(after.Gross, before.Gross), new(entry.Receipt.PostedGross), entry.Receipt.ResidualChange);
        var release = entry.Receipt.ReleasedMargin;
        var cash = ImmutableArray.CreateBuilder<SettlementCashLine>(8);
        void Line(SettlementComponent component, SettlementLedgerAccount account, SettlementPostingSide side, BigInteger amount)
        {
            if (amount.Sign < 0) throw new ArgumentException("Negative posting.");
            if (!amount.IsZero) cash.Add(new(component, account, side, new(amount)));
        }
        Line(SettlementComponent.MarginRelease, SettlementLedgerAccount.Available, SettlementPostingSide.Debit, release);
        Line(SettlementComponent.MarginRelease, SettlementLedgerAccount.PositionMargin, SettlementPostingSide.Credit, release);
        var available = m.Add(s.Balances.Available.Value, release);
        var deficit = s.Balances.Deficit.Value;
        var pnl = entry.Receipt.PostedGross;
        if (pnl.Sign >= 0)
        {
            Line(SettlementComponent.RealizedPnl, SettlementLedgerAccount.Available, SettlementPostingSide.Debit, pnl);
            Line(SettlementComponent.RealizedPnl, SettlementLedgerAccount.PnlClearing, SettlementPostingSide.Credit, pnl);
            available = m.Add(available, pnl);
        }
        else
        {
            var loss = m.Subtract(0, pnl); var paid = BigInteger.Min(available, loss); var shortfall = m.Subtract(loss, paid);
            Line(SettlementComponent.RealizedPnl, SettlementLedgerAccount.PnlClearing, SettlementPostingSide.Debit, loss);
            Line(SettlementComponent.RealizedPnl, SettlementLedgerAccount.Available, SettlementPostingSide.Credit, paid);
            Line(SettlementComponent.RealizedPnl, SettlementLedgerAccount.DeficitLiability, SettlementPostingSide.Credit, shortfall);
            available = m.Subtract(available, paid); deficit = m.Add(deficit, shortfall);
        }
        var fee = entry.Receipt.Fee; var paidFee = BigInteger.Min(available, fee); var deficitFee = m.Subtract(fee, paidFee);
        Line(SettlementComponent.ExitFee, SettlementLedgerAccount.FeeExpense, SettlementPostingSide.Debit, fee);
        Line(SettlementComponent.ExitFee, SettlementLedgerAccount.Available, SettlementPostingSide.Credit, paidFee);
        Line(SettlementComponent.ExitFee, SettlementLedgerAccount.DeficitLiability, SettlementPostingSide.Credit, deficitFee);
        available = m.Subtract(available, paidFee); deficit = m.Add(deficit, deficitFee);
        var margin = m.Subtract(oldMargin, release);
        if (next.Wallet != m.Add(available, margin) || next.Deficit != deficit || margin.Sign < 0 ||
            (after.Remaining.Value.IsZero && (!margin.IsZero || allocation.AfterSettlement.Residual != default)))
            throw new ArgumentException("Settlement conservation failed.");
        var residual = entry.Receipt.ResidualChange;
        var subsidiary = ImmutableArray<SettlementResidualLine>.Empty;
        if (!residual.Numerator.IsZero)
        {
            var positive = residual.Numerator.Sign > 0;
            var magnitude = positive ? residual : m.Subtract(default(Rational), residual);
            subsidiary = [new(SettlementResidualAccount.FractionalPnlReceivable,
                positive ? SettlementPostingSide.Debit : SettlementPostingSide.Credit, magnitude),
                new(SettlementResidualAccount.SimulationFractionalPnlPayable,
                positive ? SettlementPostingSide.Credit : SettlementPostingSide.Debit, magnitude)];
        }
        var balances = new SettlementBalances(new(available), new(margin), new(deficit));
        var position = new SettlementPositionTransition(s.PositionVersion, positionVersion,
            before.Remaining, after.Remaining, !after.Remaining.Value.IsZero);
        var order = new SettlementOrderTransition(s.Order, s.Order with { Version = orderVersion, Filled = new(filled) });
        var fill = new SettlementFill(i, r.Quantity, r.EffectivePrice,
            new(m.Subtract(next.ExitNotional, old.ExitNotional)), new(fee), new(release), allocation);
        var receipt = new SettlementReceipt(i, r.IdempotencyKey, hash, fill, accountVersion, position, order, balances);
        var plan = new ExactSettlementPlan(i, market, new(s.AccountVersion, accountVersion), s.Balances, balances, fill, position, order,
            cash.ToImmutable(), subsidiary, new(s.Reservation, entry), receipt, new("ReduceFillSettled.v1", receipt));
        return new(SettlementStatus.Planned, "planned-offline", plan, receipt);
    }

    // Frozen v1 financial identity. The original admission profile is part of this grammar;
    // replay must supply its historical provenance, never substitute the current profile.
    internal static string HashRequest(SettlementMarket market, SettlementRequest r, CapacityProfile p,
        CapacityOperationBudget budget)
    {
        BoundedCanonical.RequireId(r.IdempotencyKey, p.Limits);
        foreach (var id in new[] { market.InstrumentId, market.SpecificationVersion, market.FrameId,
            market.FeeScheduleVersion, market.SlippageScheduleVersion }) BoundedCanonical.RequireId(id, p.Limits);
        var m = new BoundedArithmetic(p, budget);
        foreach (var n in new[] { r.ExpectedAccountVersion, r.ExpectedPositionVersion, r.ExpectedOrderVersion,
            r.Quantity.Value, r.EffectivePrice.Value, market.Tick.Value, market.Step.Value,
            market.MultiplierUnits, market.FeeRateUnits }) m.Add(n, 0);
        var i = r.Identity;
        var bytes = checked(4096L + 32L * (BoundedCanonical.DecimalDigitsUpperBound(p.Limits.IntegerBits) + 2L)
            + 8L * p.Limits.IdentifierBytes);
        return BoundedCanonical.Encode(budget, bytes, p.Limits.IntegerBits,
            () => [SettlementReplayIntegrity.RequestGrammar, i.UserId.ToString("D"), i.AccountId.ToString("D"),
                i.PositionId.ToString("D"), i.OrderId.ToString("D"), i.FillId.ToString("D"), r.IdempotencyKey,
                r.ExpectedAccountVersion, r.ExpectedPositionVersion, r.ExpectedOrderVersion,
                r.Quantity.Value, r.EffectivePrice.Value, (int)market.Product, market.InstrumentId, market.SpecificationVersion,
                market.FrameId, market.FeeScheduleVersion, market.SlippageScheduleVersion,
                market.Tick.Value, market.Step.Value, market.MultiplierUnits, market.FeeRateUnits,
                p.Id, p.Version, p.Hash], hash: true).Hash;
    }
}

/// <summary>Derives the complete expected write-set from trusted prior facts. Validating a
/// supplied plan alone cannot authenticate ownership or authorize a commit/execution.</summary>
public static class ExactSettlementValidator
{
    public static SettlementValidation Validate(ClaimsPrincipal principal, SettlementSnapshot state,
        SettlementMarket market, SettlementRequest request, ExactSettlementPlan plan,
        ICapacityProfileRegistry registry, CapacityOperationBudget budget)
    {
        if (plan is null || plan.CashLines.IsDefault || plan.CashLines.Length > 8 ||
            plan.ResidualLines.IsDefault || plan.ResidualLines.Length > 2)
            return new(false, "incomplete-write-set");
        var result = ExactSettlementPlanner.Plan(principal, state, market, request, registry, budget);
        if (result.Plan is not { } expected) return new(false, result.Code);
        var equal = plan.CashLines.SequenceEqual(expected.CashLines) && plan.ResidualLines.SequenceEqual(expected.ResidualLines) &&
            plan with { CashLines = expected.CashLines, ResidualLines = expected.ResidualLines } == expected;
        return new(equal, equal ? "valid-offline" : "write-set-mismatch");
    }
}
