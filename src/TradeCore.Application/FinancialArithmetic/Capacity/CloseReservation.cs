using System.Numerics;

namespace TradeCore.Application.FinancialArithmetic.Capacity;

/// <summary>Pure reduction result. ResidualChange may be negative; it is NOT another cash payment.</summary>
public sealed record ReductionSimulation(CloseReservation Next, MoneyUnits Fee, MoneyUnits ReleasedMargin,
    MoneyUnits PostedGrossChange, Rational ResidualChange, MeteredAllocation Allocation,
    MeteredResidual Settlement, IReadOnlyList<ArithmeticTraceEntry> Trace, ResourceRequirements Usage);
public sealed record RebaseAdmission(CloseReservation? Reservation, string Result)
{
    public bool Accepted => Reservation is not null;
}

/// <summary>Immutable offline reservation for one position. No mutable shared budget can
/// drain its protected close allowance. No dependency on the latest profile is consulted
/// when reducing. State transitions here simulate mathematics, never commit an order.</summary>
public sealed class CloseReservation
{
    public CapacityCertificate Certificate { get; }
    public CapacityProfile Profile { get; }
    public QuantityUnits ClosedQuantity { get; }
    public MoneyUnits ExitNotional { get; }
    public MoneyUnits Fees { get; }
    public MoneyUnits Wallet { get; }
    public MoneyUnits Deficit { get; }
    public MoneyUnits GrossCredits { get; }
    public MoneyUnits GrossDebits { get; }
    public long OperationsUsed { get; }
    public BigInteger RemainingSteps => (Certificate.Envelope.Anchor.Quantity.Value - ClosedQuantity.Value)
        / Certificate.Envelope.QuantityStepUnits;
    public BigInteger RemainingProtectedWork => RemainingSteps * Certificate.CloseRequirements.WorkUnits;
    public bool IsFlat => ClosedQuantity == Certificate.Envelope.Anchor.Quantity;

    private CloseReservation(CapacityCertificate certificate, CapacityProfile profile,
        QuantityUnits closed, MoneyUnits exits, MoneyUnits fees, long operationsUsed,
        MoneyUnits wallet, MoneyUnits deficit, MoneyUnits credits, MoneyUnits debits)
    {
        Certificate = certificate; Profile = profile; ClosedQuantity = closed; ExitNotional = exits;
        Fees = fees; OperationsUsed = operationsUsed;
        Wallet = wallet; Deficit = deficit; GrossCredits = credits; GrossDebits = debits;
    }
    public static CloseReservation RestoreInitial(CapacityCertificate certificate,
        AdmissionEnvelope expected, ICapacityProfileRegistry registry)
        => RestoreInitial(certificate, expected, registry, null);
    internal static CloseReservation RestoreInitial(CapacityCertificate certificate,
        AdmissionEnvelope expected, ICapacityProfileRegistry registry, CapacityOperationBudget? budget)
    {
        var verification = new CapacityCertificateVerifier(registry).Verify(certificate, expected, budget);
        if (!verification.Valid) throw new ArgumentException("Unverified capacity certificate: " + verification.Result);
        return new(certificate, verification.VerifiedProfile!, default, default, default, 0,
            new(expected.WalletUnits), new(expected.ExistingLiabilityUnits), default, default);
    }

    public ReductionSimulation Reduce(QuantityUnits quantity, PriceUnits price, BigInteger feeRateUnits)
        => Reduce(quantity, price, feeRateUnits, new(Profile));
    internal ReductionSimulation Reduce(QuantityUnits quantity, PriceUnits price, BigInteger feeRateUnits, CapacityOperationBudget budget)
    {
        var e = Certificate.Envelope;
        budget.PrepareWholeOperation(Certificate.CloseRequirements);
        var m = new BoundedArithmetic(Profile, budget);
        // All caller-controlled operands pass the metered bit guard before comparison/modulo.
        m.Add(quantity.Value, 0); m.Add(price.Value, 0); m.Add(feeRateUnits, 0);
        if (IsFlat || quantity.Value.Sign <= 0 || price.Value.Sign <= 0 ||
            quantity.Value > e.Anchor.Quantity.Value - ClosedQuantity.Value ||
            price.Value > e.MaximumPriceUnits || feeRateUnits.Sign < 0 || feeRateUnits > e.MaximumFeeRateUnits ||
            !m.Divide(quantity.Value, e.QuantityStepUnits).Remainder.IsZero ||
            !m.Divide(price.Value, e.TickUnits).Remainder.IsZero)
            throw new ArgumentException("Reduction is outside its pinned envelope.");
        var closed = new QuantityUnits(m.Add(ClosedQuantity.Value, quantity.Value));
        var notional = m.Notional(price.Value, quantity.Value, e.MultiplierUnits);
        var fee = m.Fee(price.Value, quantity.Value, e.MultiplierUnits, feeRateUnits);
        var exits = new MoneyUnits(m.Add(ExitNotional.Value, notional.Value));
        var fees = new MoneyUnits(m.Add(Fees.Value, fee.Value));
        var before = m.Evaluate(e.Anchor, ClosedQuantity, ExitNotional);
        var after = m.Evaluate(e.Anchor, closed, exits);
        var previousSettlement = m.Decompose(before.Gross);
        var settlement = m.Decompose(after.Gross);
        var postedChange = new MoneyUnits(m.Subtract(settlement.Posted.Value, previousSettlement.Posted.Value));
        var residualChange = m.Subtract(settlement.Residual, previousSettlement.Residual);
        var released = new MoneyUnits(m.Subtract(m.Prefix(e.MarginUnits, closed.Value, e.Anchor.Quantity.Value),
            m.Prefix(e.MarginUnits, ClosedQuantity.Value, e.Anchor.Quantity.Value)));
        var marginRemaining = m.Subtract(e.MarginUnits, m.Prefix(e.MarginUnits, closed.Value, e.Anchor.Quantity.Value));
        var wallet = Wallet.Value; var deficit = Deficit.Value;
        var credits = GrossCredits.Value; var debits = GrossDebits.Value;
        if (postedChange.Value.Sign >= 0)
        {
            wallet = m.Add(wallet, postedChange.Value); credits = m.Add(credits, postedChange.Value);
        }
        else
        {
            var loss = m.Subtract(0, postedChange.Value);
            var paid = BigInteger.Min(m.Subtract(wallet, marginRemaining), loss);
            wallet = m.Subtract(wallet, paid); deficit = m.Add(deficit, m.Subtract(loss, paid));
            debits = m.Add(debits, loss);
        }
        var paidFee = BigInteger.Min(m.Subtract(wallet, marginRemaining), fee.Value);
        wallet = m.Subtract(wallet, paidFee); deficit = m.Add(deficit, m.Subtract(fee.Value, paidFee));
        debits = m.Add(debits, fee.Value);
        if (closed == e.Anchor.Quantity) m.MarkFinalClose();
        if (exits.Value > Certificate.Economic.ExitNotional || fees.Value > Certificate.Economic.Fees ||
            wallet > Certificate.Economic.Wallet || deficit > Certificate.Economic.Deficit ||
            credits > Certificate.Economic.PositiveGross || debits > Certificate.Economic.NegativeGrossAndFees ||
            (after.Remaining.Value.IsZero && settlement.Residual != default))
            throw new InvalidOperationException("Capacity proof invariant failed.");
        // This is a proof-drift alarm, never an alternative caller-selected close budget.
        var usage = m.Usage; var proof = Certificate.CloseRequirements;
        if (usage.Operations > proof.Operations || usage.GcdSteps > proof.GcdSteps ||
            usage.EstimatedBytes > proof.EstimatedBytes || usage.WorkUnits > proof.WorkUnits ||
            usage.IntermediateBits > proof.IntermediateBits || usage.StateBits > proof.StateBits)
            throw new InvalidOperationException("Implementation exceeded its certified graph.");
        var next = new CloseReservation(Certificate, Profile, closed, exits, fees, checked(OperationsUsed + 1),
            new(wallet), new(deficit), new(credits), new(debits));
        return new(next, fee, released, postedChange, residualChange, after, settlement, m.Trace, usage);
    }

    /// <summary>Prospective growth has a separate context and certificate. Failure leaves this
    /// reservation intact. An actual future integrator must atomically replace under lock.</summary>
    public RebaseAdmission TryRebase(CapacityProfile proposedProfile, QuantityUnits added,
        MoneyUnits addedEntryNotional, MoneyUnits newMargin, BigInteger newCounterHighWater)
        => TryRebase(proposedProfile, added, addedEntryNotional, newMargin, newCounterHighWater,
            Certificate.Envelope.RetainedEvidenceBytes, Certificate.Envelope.RetainedWorkUnits,
            Certificate.Envelope.RetainedOperations, new(proposedProfile));
    internal RebaseAdmission TryRebase(CapacityProfile proposedProfile, QuantityUnits added,
        MoneyUnits addedEntryNotional, MoneyUnits newMargin, BigInteger newCounterHighWater,
        BigInteger retainedEvidence, BigInteger retainedWork, long retainedOperations, CapacityOperationBudget budget)
    {
        if (IsFlat) return new(null, "flat-epoch");
        try
        {
            var m = new BoundedArithmetic(proposedProfile, budget);
            m.Add(newCounterHighWater, 0);
            if (newCounterHighWater < Certificate.Envelope.CounterHighWater + OperationsUsed + 1)
                return new(null, "counter-watermark-regression");
            var a = m.Rebase(Certificate.Envelope.Anchor, ClosedQuantity, ExitNotional, added, addedEntryNotional);
            var e = Certificate.Envelope with { Anchor = a, MarginUnits = newMargin.Value,
                HistoricalFeeUnits = m.Add(Certificate.Envelope.HistoricalFeeUnits, Fees.Value),
                HistoricalCreditUnits = m.Add(Certificate.Envelope.HistoricalCreditUnits, GrossCredits.Value),
                HistoricalDebitUnits = m.Add(Certificate.Envelope.HistoricalDebitUnits, GrossDebits.Value),
                WalletUnits = Wallet.Value, ExistingLiabilityUnits = Deficit.Value,
                CounterHighWater = newCounterHighWater, RetainedEvidenceBytes = retainedEvidence,
                RetainedWorkUnits = retainedWork, RetainedOperations = retainedOperations };
            var result = new CapacityAdmissionEvaluator().Evaluate(proposedProfile, e, budget);
            if (result.Certificate is null) return new(null, result.Result);
            var registry = new CapacityProfileRegistry([proposedProfile]);
            return new(RestoreInitial(result.Certificate, e, registry, budget), "growth-recertified-offline-v2");
        }
        catch (CapacityExceededException ex) { return new(null, "capacity:" + ex.Resource); }
        catch (OverflowException) { return new(null, "unsupported-cost-model-range"); }
        catch (ArgumentException) { return new(null, "invalid-growth-envelope"); }
    }

    /// <summary>Restores exact consumed state from a provider-authenticated/replay-validated
    /// checkpoint. A digest alone is not authentication; use ReservationRecovery for journal images.</summary>
    internal static CloseReservation FromValidatedCheckpoint(CapacityCertificate certificate, CapacityProfile profile,
        ReservationCheckpoint checkpoint) => new(certificate, profile, new(checkpoint.ClosedQuantity),
            new(checkpoint.ExitNotional), new(checkpoint.Fees), checkpoint.EpochOperations,
            new(checkpoint.Wallet), new(checkpoint.Deficit), new(checkpoint.GrossCredits), new(checkpoint.GrossDebits));
}
