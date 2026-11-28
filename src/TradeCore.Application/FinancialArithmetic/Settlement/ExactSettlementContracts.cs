using System.Collections.Immutable;
using System.Numerics;
using TradeCore.Application.FinancialArithmetic.Capacity;

namespace TradeCore.Application.FinancialArithmetic.Settlement;

/// <summary>Owned attribution for one already-proposed reduce-only fill. These are backend
/// facts, not authenticated authority or client-supplied ledger instructions.</summary>
public sealed record SettlementIdentity(Guid UserId, Guid AccountId, Guid PositionId, Guid OrderId, Guid FillId);

public enum SettlementProduct { LinearUsdt = 1 }
/// <summary>Trusted, versioned linear-USDT instrument and effective fill facts. The price
/// already includes the approved slippage; settlement must not charge slippage again.</summary>
public sealed record SettlementMarket(SettlementProduct Product, string InstrumentId, string SpecificationVersion, string FrameId,
    string FeeScheduleVersion, string SlippageScheduleVersion, PriceUnits Tick, QuantityUnits Step,
    BigInteger MultiplierUnits, BigInteger FeeRateUnits);

public sealed record SettlementRequest(SettlementIdentity Identity, string IdempotencyKey,
    BigInteger ExpectedAccountVersion, BigInteger ExpectedPositionVersion, BigInteger ExpectedOrderVersion,
    QuantityUnits Quantity, PriceUnits EffectivePrice);

/// <summary>Only this position's segregated wallet/margin is modeled. No pooled Cross Margin,
/// other order reservations, funding or automatic deficit repayment is implied.</summary>
public sealed record SettlementBalances(MoneyUnits Available, MoneyUnits PositionMargin, MoneyUnits Deficit);
public sealed record SettlementOrder(BigInteger Version, QuantityUnits Quantity, QuantityUnits Filled,
    AllocationSide ClosingDirection, bool ReduceOnly);

/// <summary>Must be obtained from owned locked state (and authenticated reservation recovery)
/// by a future orchestrator. A caller-created record/checksum is not proof of authority.
/// This isolated slice supports no active protections; their atomic OCO changes are deferred.</summary>
public sealed record SettlementSnapshot(SettlementIdentity Identity, string InstrumentId,
    BigInteger AccountVersion, BigInteger PositionVersion, QuantityUnits PositionQuantity, bool IsOpen,
    bool HasActiveProtections, SettlementOrder Order, SettlementBalances Balances,
    AdmissionEnvelope TrustedEnvelope, ReservationState Reservation);

public enum SettlementLedgerAccount { Available, PositionMargin, PnlClearing, FeeExpense, DeficitLiability }
public enum SettlementComponent { MarginRelease, RealizedPnl, ExitFee }
public enum SettlementPostingSide { Debit, Credit }
public sealed record SettlementCashLine(SettlementComponent Component, SettlementLedgerAccount Account,
    SettlementPostingSide Side, MoneyUnits Amount);
public enum SettlementResidualAccount { FractionalPnlReceivable, SimulationFractionalPnlPayable }
public sealed record SettlementResidualLine(SettlementResidualAccount Account, SettlementPostingSide Side, Rational Amount);

public sealed record SettlementPositionTransition(BigInteger PreviousVersion, BigInteger NextVersion,
    QuantityUnits Before, QuantityUnits After, bool IsOpen);
public sealed record SettlementOrderTransition(SettlementOrder Before, SettlementOrder After);
public sealed record SettlementAccountTransition(BigInteger PreviousVersion, BigInteger NextVersion);
public sealed record SettlementAllocation(MeteredAllocation Before, MeteredAllocation After,
    MeteredResidual BeforeSettlement, MeteredResidual AfterSettlement, Rational EconomicChange,
    MoneyUnits PostedChange, Rational ResidualChange);
public sealed record SettlementFill(SettlementIdentity Identity, QuantityUnits Quantity, PriceUnits EffectivePrice,
    MoneyUnits ExitNotional, MoneyUnits Fee, MoneyUnits ReleasedMargin, SettlementAllocation Allocation);

/// <summary>Prepared capacity event only: no journal TryCommit or consumption occurs here.
/// A future store must commit this event with every other settlement component.</summary>
public sealed record SettlementCapacityIntent(ReservationState Before, ReservationEvent Event);
public sealed record SettlementReceipt(SettlementIdentity Identity, string IdempotencyKey, string RequestHash,
    SettlementFill Fill, BigInteger AccountVersion, SettlementPositionTransition Position,
    SettlementOrderTransition Order, SettlementBalances Balances);
/// <summary>Typed immutable event payload; not a Phase 4 notification or externally sent message.</summary>
public sealed record SettlementOutbox(string Kind, SettlementReceipt Result);

/// <summary>Complete immutable write-set for this limited settlement grammar, never execution
/// authorization. All attribution is rooted in Identity; arbitrary journal lines are not input
/// to the planner. Validator independently derives and compares every component.</summary>
public sealed record ExactSettlementPlan(SettlementIdentity Identity, SettlementMarket Market,
    SettlementAccountTransition Account, SettlementBalances Before, SettlementBalances After, SettlementFill Fill,
    SettlementPositionTransition Position, SettlementOrderTransition Order,
    ImmutableArray<SettlementCashLine> CashLines, ImmutableArray<SettlementResidualLine> ResidualLines,
    SettlementCapacityIntent Capacity, SettlementReceipt Receipt, SettlementOutbox Outbox);

public enum SettlementStatus { Planned, Replay, IdempotencyConflict, Rejected }
public sealed record SettlementResult(SettlementStatus Status, string Code, ExactSettlementPlan? Plan = null,
    SettlementReceipt? Receipt = null);
public sealed record SettlementValidation(bool Valid, string Code);
