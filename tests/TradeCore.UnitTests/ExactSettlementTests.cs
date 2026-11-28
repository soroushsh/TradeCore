using System.Collections.Immutable;
using System.Globalization;
using System.Numerics;
using System.Security.Claims;
using TradeCore.Application.FinancialArithmetic;
using TradeCore.Application.FinancialArithmetic.Capacity;
using TradeCore.Application.FinancialArithmetic.Settlement;

namespace TradeCore.UnitTests;

public sealed class ExactSettlementTests
{
    private static readonly BigInteger V = BigInteger.Pow(10, 28), U = BigInteger.Pow(10, 112);
    private sealed record Fixture(SettlementSnapshot State, SettlementMarket Market, SettlementRequest Request,
        ClaimsPrincipal Principal, CapacityProfileRegistry Registry, CapacityProfile Profile)
    {
        internal TestReplaySource Receipts { get; init; } = new();
        internal SettlementResult Run(SettlementReceipt? receipt = null, CapacityOperationBudget? budget = null,
            CapacityOperationBudget? verification = null)
            => ExactSettlementPlanner.Plan(Principal, State, Market, Request, Registry, budget ?? new(Profile), receipt,
                receipt is null ? null : Receipts, receipt is null ? null : verification ?? new(Receipts.ProfileFor(receipt) ?? Profile));
        internal void RetainForReplay(ExactSettlementPlan plan)
        {
            // Simulated trusted commit authority ONLY, not durable persistence. Validate
            // before retaining the original receipt/profile/fingerprint together.
            Assert.True(ExactSettlementValidator.Validate(Principal, State, Market, Request, plan, Registry, new(Profile)).Valid);
            Receipts.Retain(plan.Receipt, Profile);
        }
        internal ExactSettlementPlan Accepted()
        {
            var result = Run(); Assert.Equal(SettlementStatus.Planned, result.Status);
            Assert.NotNull(result.Plan); return result.Plan;
        }
    }

    private sealed class TestReplaySource : ISettlementReplaySource
    {
        private readonly Dictionary<(Guid User, Guid Account, string Key), (SettlementReplayRecord Record, CapacityProfile Profile)> records = new();
        internal SettlementReplayRecord? Record { get; private set; }
        internal Func<SettlementReplayRecord, SettlementReplayRecord>? CorruptReturn { get; set; }
        internal int Reads { get; private set; }
        internal void Retain(SettlementReceipt receipt, CapacityProfile profile)
        {
            var identity = new SettlementReplayProfile(profile.Id, profile.Version, profile.Hash);
            Record = new(1, SettlementReplayIntegrity.RequestGrammar, identity, receipt,
                SettlementReplayIntegrity.Fingerprint(receipt, identity, new(profile)));
            records.Add((receipt.Identity.UserId, receipt.Identity.AccountId, receipt.IdempotencyKey), (Record, profile));
        }
        internal CapacityProfile? ProfileFor(SettlementReceipt receipt) =>
            records.GetValueOrDefault((receipt.Identity.UserId, receipt.Identity.AccountId, receipt.IdempotencyKey)).Profile;
        public SettlementReplayRecord? Resolve(Guid userId, Guid accountId, string key)
        {
            Reads++;
            var value = records.GetValueOrDefault((userId, accountId, key)).Record;
            if (value is null) return null;
            return CorruptReturn is null ? value : CorruptReturn(value);
        }
    }

    private static Fixture Create(AllocationSide side = AllocationSide.Long, int price = 2, int quantity = 1,
        bool nominal = true, BigInteger? cost = null, BigInteger? wallet = null, BigInteger? rate = null, CapacityProfile? capacityProfile = null)
    {
        var p = capacityProfile ?? CapacityTestData.Profile(k:512);
        var scale = nominal ? V : BigInteger.One;
        var envelope = CapacityTestData.Envelope(side) with {
            Anchor = new(side, new(3 * scale), new Rational(cost ?? (nominal ? 5 * U : 5 * V * V)), default),
            QuantityStepUnits = scale, MaximumPriceUnits = 10 * V,
            MultiplierUnits = V, MaximumFeeRateUnits = V / 100,
            MarginUnits = nominal ? U : 7, WalletUnits = wallet ?? (nominal ? 10 * U : 100 * V * V),
            WalletFundingCapUnits = BigInteger.Pow(10, 140)
        };
        var admitted = CapacityTestData.Admit(p, envelope);
        var registry = new CapacityProfileRegistry([p]);
        var store = new DeterministicReservationJournal(new(8));
        Assert.True(new ReservationCoordinator(store, registry).Initialize(admitted.Certificate, envelope));
        var identity = new SettlementIdentity(Guid.Parse("00000000-0000-0000-0000-000000000001"),
            Guid.Parse("00000000-0000-0000-0000-000000000002"), Guid.Parse("00000000-0000-0000-0000-000000000003"),
            Guid.Parse("00000000-0000-0000-0000-000000000004"), Guid.Parse("00000000-0000-0000-0000-000000000005"));
        var state = new SettlementSnapshot(identity, "fixture-linear-usdt", 0, 0, new(3 * scale), true, false,
            new(0, new(3 * scale), default, side == AllocationSide.Long ? AllocationSide.Short : AllocationSide.Long, true),
            new(new(envelope.WalletUnits - envelope.MarginUnits), new(envelope.MarginUnits), default), envelope, store.Read(envelope.ScopeId));
        var market = new SettlementMarket(SettlementProduct.LinearUsdt, state.InstrumentId, "spec-v1", "frame-v1", "fee-v1", "slippage-v1",
            new(1), new(scale), V, rate ?? BigInteger.Zero);
        var request = new SettlementRequest(identity, "fill-1", 0, 0, 0, new(quantity * scale), new(price * (nominal ? V : 1)));
        var principal = new ClaimsPrincipal(new ClaimsIdentity([new(ClaimTypes.NameIdentifier, identity.UserId.ToString("D"))], "trusted-test"));
        return new(state, market, request, principal, registry, p);
    }

    private static Fixture Advance(Fixture f, ExactSettlementPlan plan, int units, string key)
    {
        var fillId = Guid.Parse("00000000-0000-0000-0000-" +
            (5 + (int)plan.Order.After.Version).ToString("D12", CultureInfo.InvariantCulture));
        var identity = f.State.Identity with { FillId = fillId };
        var state = f.State with {
            Identity = identity,
            AccountVersion = plan.Receipt.AccountVersion, PositionVersion = plan.Position.NextVersion,
            PositionQuantity = plan.Position.After, IsOpen = plan.Position.IsOpen, Order = plan.Order.After,
            Balances = plan.After, Reservation = new(plan.Capacity.Event.NextCertificate, plan.Capacity.Event.Receipt.Next)
        };
        return f with { State = state, Request = f.Request with { Identity = identity, IdempotencyKey = key,
            ExpectedAccountVersion = state.AccountVersion, ExpectedPositionVersion = state.PositionVersion,
            ExpectedOrderVersion = state.Order.Version, Quantity = new(units * f.Market.Step.Value) } };
    }

    private static void AssertConserved(Fixture f, ExactSettlementPlan p)
    {
        var a = p.Fill.Allocation;
        Assert.Equal(a.After.Gross, new Rational(a.AfterSettlement.Posted.Value) + a.AfterSettlement.Residual);
        Assert.Equal(a.EconomicChange, new Rational(a.PostedChange.Value) + a.ResidualChange);
        Assert.Equal(p.Before.PositionMargin.Value, p.After.PositionMargin.Value + p.Fill.ReleasedMargin.Value);
        var beforeNet = p.Before.Available.Value + p.Before.PositionMargin.Value - p.Before.Deficit.Value;
        var afterNet = p.After.Available.Value + p.After.PositionMargin.Value - p.After.Deficit.Value;
        Assert.Equal(a.PostedChange.Value - p.Fill.Fee.Value, afterNet - beforeNet);
        Assert.Equal(p.CashLines.Where(x => x.Side == SettlementPostingSide.Debit).Aggregate(BigInteger.Zero, (s,x) => s+x.Amount.Value),
            p.CashLines.Where(x => x.Side == SettlementPostingSide.Credit).Aggregate(BigInteger.Zero, (s,x) => s+x.Amount.Value));
        Assert.All(p.CashLines, x => Assert.True(x.Amount.Value.Sign > 0));
        BigInteger Delta(SettlementLedgerAccount account) => p.CashLines.Where(x=>x.Account==account)
            .Aggregate(BigInteger.Zero,(sum,x)=>sum+(x.Side==SettlementPostingSide.Debit?x.Amount.Value:-x.Amount.Value));
        Assert.Equal(p.After.Available.Value-p.Before.Available.Value,Delta(SettlementLedgerAccount.Available));
        Assert.Equal(p.After.PositionMargin.Value-p.Before.PositionMargin.Value,Delta(SettlementLedgerAccount.PositionMargin));
        Assert.Equal(p.After.Deficit.Value-p.Before.Deficit.Value,-Delta(SettlementLedgerAccount.DeficitLiability));
        Assert.Equal(p.Fill.Fee.Value,Delta(SettlementLedgerAccount.FeeExpense));
        Assert.Equal(-a.PostedChange.Value,Delta(SettlementLedgerAccount.PnlClearing));
        var debit = p.ResidualLines.Where(x => x.Side == SettlementPostingSide.Debit).Aggregate(default(Rational), (s,x) => s+x.Amount);
        var credit = p.ResidualLines.Where(x => x.Side == SettlementPostingSide.Credit).Aggregate(default(Rational), (s,x) => s+x.Amount);
        Assert.Equal(debit, credit);
        var budget = new CapacityOperationBudget(f.Profile);
        Assert.True(ExactSettlementValidator.Validate(f.Principal, f.State, f.Market, f.Request, p, f.Registry, budget).Valid);
        Assert.True(budget.Usage.EstimatedBytes > 0); Assert.True(budget.Usage.GcdSteps > 0);
    }

    private static Fixture RebaseAfter(Fixture f, ExactSettlementPlan first)
    {
        var store = new DeterministicReservationJournal(new(8));
        var p2 = CapacityTestData.Profile(f.Profile.Version + 1, k: 512);
        var registry = new CapacityProfileRegistry([f.Profile, p2]);
        var coordinator = new ReservationCoordinator(store, registry);
        var e = f.State.TrustedEnvelope;
        Assert.True(coordinator.Initialize(f.State.Reservation.Certificate, e));
        Assert.Equal(ConsumptionStatus.Committed, coordinator.Consume(e.ScopeId,
            new(f.Request.IdempotencyKey, 0, ReservationAction.Reduce, f.Profile.Id, f.Profile.Version,
                f.Request.Quantity.Value, f.Request.EffectivePrice.Value, f.Market.FeeRateUnits, 0, 0)).Status);
        Assert.Equal(first.Capacity.Event.Receipt.Next, store.Read(e.ScopeId).Checkpoint);
        Assert.Equal(ConsumptionStatus.Committed, coordinator.Consume(e.ScopeId,
            new("upgrade", 1, ReservationAction.Rebase, p2.Id, p2.Version, V, 0, 0, 4 * U, U)).Status);
        var current = store.Read(e.ScopeId);
        return f with { Profile = p2, Registry = registry, State = f.State with {
            AccountVersion = 2, PositionVersion = 2, PositionQuantity = current.Certificate.Envelope.Anchor.Quantity,
            Order = first.Order.After, TrustedEnvelope = current.Certificate.Envelope, Reservation = current,
            Balances = new(new(current.Checkpoint.Wallet - U), new(U), new(current.Checkpoint.Deficit)) } };
    }

    [Theory]
    [InlineData(AllocationSide.Long, false)] [InlineData(AllocationSide.Short, false)]
    [InlineData(AllocationSide.Long, true)] [InlineData(AllocationSide.Short, true)]
    public void OriginalCommandReplaysAfterSuccessfulProfileRebase(AllocationSide side, bool historicalBudget)
    {
        var original = Create(side);
        var first = original.Accepted();
        original.RetainForReplay(first);
        var rebased = RebaseAfter(original, first);
        var state = rebased.State.Reservation;
        var budget = new CapacityOperationBudget(historicalBudget ? original.Profile : rebased.Profile);
        var usage = budget.Usage;
        var replay = rebased.Run(first.Receipt, budget);
        Assert.Equal(SettlementStatus.Replay, replay.Status);
        Assert.Same(first.Receipt, replay.Receipt);
        Assert.Null(replay.Plan);
        Assert.Same(state, rebased.State.Reservation);
        Assert.Equal(usage, budget.Usage);
    }

    [Theory]
    [InlineData(AllocationSide.Long, 2, 1, 1)]
    [InlineData(AllocationSide.Long, 1, 1, -2)]
    [InlineData(AllocationSide.Long, 2, 3, 1)]
    [InlineData(AllocationSide.Long, 1, 3, -2)]
    [InlineData(AllocationSide.Short, 1, 1, 2)]
    [InlineData(AllocationSide.Short, 2, 1, -1)]
    [InlineData(AllocationSide.Short, 1, 3, 2)]
    [InlineData(AllocationSide.Short, 2, 3, -1)]
    public void LongShortProfitableLosingPartialFull(AllocationSide side, int price, int quantity, int pnlAtFlat)
    {
        var f = Create(side, price, quantity); var p = f.Accepted();
        Assert.Equal(new Rational(pnlAtFlat * U * quantity, 3), p.Fill.Allocation.EconomicChange);
        Assert.Equal((3 - quantity) * V, p.Position.After.Value);
        Assert.Equal(quantity != 3, p.Position.IsOpen);
        if (quantity == 3) { Assert.Equal(default, p.Fill.Allocation.AfterSettlement.Residual); Assert.Equal(BigInteger.Zero, p.After.PositionMargin.Value); }
        AssertConserved(f, p);
    }

    [Theory]
    [InlineData(AllocationSide.Long)]
    [InlineData(AllocationSide.Short)]
    public void ThreePartialFillsPreserveRepeatingResidualAndFinalNoDust(AllocationSide side)
    {
        var f = Create(side); BigInteger cash = 0, released = 0; Rational residual = default;
        for (var n=1; n<=3; n++)
        {
            var p = f.Accepted(); AssertConserved(f, p);
            cash += p.Fill.Allocation.PostedChange.Value; residual += p.Fill.Allocation.ResidualChange;
            released += p.Fill.ReleasedMargin.Value;
            if (n < 3) Assert.Equal(2, p.ResidualLines.Length);
            else { Assert.Equal(default, residual); Assert.False(p.Position.IsOpen); Assert.Equal(default, p.Fill.Allocation.AfterSettlement.Residual); }
            f = Advance(f, p, 1, "fill-" + (n+1));
        }
        Assert.Equal((int)side * U, cash); Assert.Equal(U, released);
        Assert.Equal(f.State.TrustedEnvelope.WalletUnits + cash, f.State.Reservation.Checkpoint.Wallet);
    }

    [Fact]
    public void SingleBookUnitAndSubQuantumClaimRemainExact()
    {
        // Quantity=3*10^-28, price=10^-28, multiplier=1, cost=5*10^56 book units.
        var f = Create(price:1, nominal:false); var p=f.Accepted();
        Assert.Equal(new Rational(-2 * V * V, 3), p.Fill.Allocation.EconomicChange);
        Assert.True(p.Fill.Allocation.AfterSettlement.Residual > default(Rational));
        Assert.True(p.Fill.Allocation.AfterSettlement.Residual < new Rational(1));
        AssertConserved(f,p);
    }

    [Theory]
    [InlineData(AllocationSide.Long,2)]
    [InlineData(AllocationSide.Long,3)]
    [InlineData(AllocationSide.Short,2)]
    [InlineData(AllocationSide.Short,3)]
    public void HalfAndThirdOfBookUnitAreReversedExactlyAtFlat(AllocationSide side,int parts)
    {
        var f=Create(side,nominal:false,price:1);
        var e=f.State.TrustedEnvelope with { Anchor=new(side,new(parts),new Rational(1),default) };
        var admitted=CapacityTestData.Admit(f.Profile,e); var store=new DeterministicReservationJournal(new(8));
        Assert.True(new ReservationCoordinator(store,f.Registry).Initialize(admitted.Certificate,e));
        f=f with { State=f.State with { TrustedEnvelope=e, Reservation=store.Read(e.ScopeId),
            PositionQuantity=new(parts), Order=f.State.Order with { Quantity=new(parts) } } };
        var first=f.Accepted();
        var expected=new Rational((int)side*(parts*V*V-1),parts);
        Assert.Equal(expected,first.Fill.Allocation.EconomicChange);
        Assert.Equal(expected-new Rational(expected.Floor()),first.Fill.Allocation.AfterSettlement.Residual);
        AssertConserved(f,first);
        f=Advance(f,first,parts-1,"last"); var last=f.Accepted(); AssertConserved(f,last);
        Assert.Equal(default,last.Fill.Allocation.AfterSettlement.Residual);
        Assert.Equal((int)side*(parts*V*V-1),first.Fill.Allocation.PostedChange.Value+last.Fill.Allocation.PostedChange.Value);
        Assert.Equal(BigInteger.Zero,last.After.PositionMargin.Value);
    }

    [Theory]
    [InlineData(AllocationSide.Long)]
    [InlineData(AllocationSide.Short)]
    public void RebasedAnchorPreservesPriorResidualAndSettlesWithoutSecondDustPayment(AllocationSide side)
    {
        var f=Create(side); var store=new DeterministicReservationJournal(new(8));
        var p2=CapacityTestData.Profile(2,k:512); var registry=new CapacityProfileRegistry([f.Profile,p2]);
        var coordinator=new ReservationCoordinator(store,registry); var e=f.State.TrustedEnvelope;
        Assert.True(coordinator.Initialize(f.State.Reservation.Certificate,e));
        Assert.Equal(ConsumptionStatus.Committed,coordinator.Consume(e.ScopeId,new("partial",0,ReservationAction.Reduce,
            f.Profile.Id,f.Profile.Version,V,2*V,0,0,0)).Status);
        Assert.Equal(ConsumptionStatus.Committed,coordinator.Consume(e.ScopeId,new("rebase",1,ReservationAction.Rebase,
            p2.Id,p2.Version,V,0,0,4*U,U)).Status);
        var current=store.Read(e.ScopeId); var nextEnvelope=current.Certificate.Envelope;
        f=f with { Profile=p2,Registry=registry,State=f.State with { TrustedEnvelope=nextEnvelope,Reservation=current,
            AccountVersion=2,PositionVersion=2,PositionQuantity=nextEnvelope.Anchor.Quantity,
            Balances=new(new(current.Checkpoint.Wallet-U),new(U),new(current.Checkpoint.Deficit)) },
            Request=f.Request with { ExpectedAccountVersion=2,ExpectedPositionVersion=2,Quantity=new(3*V) } };
        var p=f.Accepted(); AssertConserved(f,p);
        Assert.Equal(default,p.Fill.Allocation.AfterSettlement.Residual);
        Assert.Equal(new Rational(-(int)side*U),p.Fill.Allocation.After.Gross);
        Assert.Equal(p.Fill.Allocation.PostedChange.Value,p.CashLines.Where(x=>x.Account==SettlementLedgerAccount.PnlClearing)
            .Aggregate(BigInteger.Zero,(sum,x)=>sum+(x.Side==SettlementPostingSide.Credit?x.Amount.Value:-x.Amount.Value)));
    }

    [Theory]
    [InlineData("0.002")]
    [InlineData("0.00001")]
    [InlineData("0.00000035")]
    [InlineData("0.0000000000000000000000000001")]
    public void TinyEffectivePricesAndFeesNeverPassThroughDecimal(string price)
    {
        var f=Create(rate:1); var exact=PriceUnits.ParseNominal(price,new(1000,1000));
        f=f with { Request=f.Request with { EffectivePrice=exact } };
        var p=f.Accepted();
        Assert.Equal(exact.Value * V * V, p.Fill.Fee.Value);
        Assert.Equal(exact.Value, p.Fill.EffectivePrice.Value); AssertConserved(f,p);
    }

    [Fact]
    public void FeeOfOneBookUnitIsNotRoundedAway()
    {
        var f=Create(nominal:false,price:1,rate:1);
        // A multiplier of 10^-28 makes p*q*k*r exactly one money unit.
        var e=f.State.TrustedEnvelope with { MultiplierUnits=1 };
        var admitted=CapacityTestData.Admit(f.Profile,e); var store=new DeterministicReservationJournal(new(8));
        Assert.True(new ReservationCoordinator(store,f.Registry).Initialize(admitted.Certificate,e));
        f=f with { State=f.State with { TrustedEnvelope=e, Reservation=store.Read(e.ScopeId) }, Market=f.Market with { MultiplierUnits=1 } };
        var p=f.Accepted(); Assert.Equal(BigInteger.One,p.Fill.Fee.Value);
        Assert.Single(p.CashLines,x=>x.Component==SettlementComponent.ExitFee && x.Account==SettlementLedgerAccount.FeeExpense);
        AssertConserved(f,p);
    }

    [Fact]
    public void ValuesBeyondClrDecimalArePreserved()
    {
        var huge=BigInteger.Pow(10,145); var f=Create(quantity:3,cost:huge); var p=f.Accepted();
        Assert.True(p.After.Deficit.Value > BigInteger.Pow(10,144)); AssertConserved(f,p);
    }

    [Theory]
    [InlineData(AllocationSide.Long,1)]
    [InlineData(AllocationSide.Short,3)]
    public void ValidCloseCreatesDeficitAndFeeIsChargedOnce(AllocationSide side,int price)
    {
        var f=Create(side,price,3,wallet:U,rate:V/100); var p=f.Accepted();
        Assert.Equal(BigInteger.Zero,p.After.Available.Value); Assert.True(p.After.Deficit.Value>0);
        Assert.Equal(p.Fill.Fee.Value,p.CashLines.Where(x=>x.Component==SettlementComponent.ExitFee && x.Side==SettlementPostingSide.Debit).Single().Amount.Value);
        AssertConserved(f,p);
    }

    [Fact]
    public void ExistingDeficitDoesNotPreventNextReductionOrGetAutomaticallyRepaid()
    {
        var f=Create(price:1,wallet:U,rate:V/100); var first=f.Accepted();
        Assert.True(first.After.Deficit.Value>0);
        f=Advance(f,first,1,"next"); f=f with { Request=f.Request with { EffectivePrice=new(3*V) } };
        var next=f.Accepted(); Assert.Equal(first.After.Deficit,next.After.Deficit); Assert.True(next.After.Available.Value>0);
        AssertConserved(f,next);
    }

    [Fact]
    public void RetainedReceiptReplaysBeforeStaleStateChecksWithoutAnotherTransition()
    {
        var f=Create(); var p=f.Accepted(); f.RetainForReplay(p); var advanced=Advance(f,p,1,"unused");
        advanced=advanced with { Request=f.Request, State=advanced.State with { Identity=f.Request.Identity } };
        var replay=advanced.Run(p.Receipt); Assert.Equal(SettlementStatus.Replay,replay.Status);
        Assert.Same(p.Receipt,replay.Receipt); Assert.Null(replay.Plan);
        Assert.Equal(1,advanced.State.Reservation.Checkpoint.TotalOperations);
    }

    [Theory]
    [InlineData("quantity")]
    [InlineData("price")]
    [InlineData("frame")]
    [InlineData("fees")]
    [InlineData("fill")]
    public void ChangedPayloadWithSameKeyConflicts(string change)
    {
        var f=Create(); var p=f.Accepted(); f.RetainForReplay(p);
        f=change switch {
            "quantity"=>f with { Request=f.Request with { Quantity=new(2*V) } },
            "price"=>f with { Request=f.Request with { EffectivePrice=new(3*V) } },
            "frame"=>f with { Market=f.Market with { FrameId="frame-v2" } },
            "fees"=>f with { Market=f.Market with { FeeRateUnits=1 } },
            _=>f with { State=f.State with { Identity=f.State.Identity with { FillId=Guid.Parse("00000000-0000-0000-0000-000000000006") } },
                Request=f.Request with { Identity=f.Request.Identity with { FillId=Guid.Parse("00000000-0000-0000-0000-000000000006") } } }
        };
        Assert.Equal(SettlementStatus.IdempotencyConflict,f.Run(p.Receipt).Status);
    }

    [Theory]
    [InlineData("user")][InlineData("account")][InlineData("position")][InlineData("unauthenticated")][InlineData("ambiguous")]
    [InlineData("zero")][InlineData("negative")][InlineData("overclose")][InlineData("price")]
    [InlineData("stale-position")][InlineData("stale-account")][InlineData("stale-order")]
    [InlineData("direction")][InlineData("reduce-only")][InlineData("overfill")][InlineData("closed")]
    [InlineData("protections")][InlineData("instrument")][InlineData("tick")][InlineData("step")]
    [InlineData("multiplier")][InlineData("negative-fee")][InlineData("excess-fee")]
    [InlineData("margin")][InlineData("available")][InlineData("deficit")][InlineData("quantity-state")]
    [InlineData("checkpoint")][InlineData("certificate")][InlineData("key")][InlineData("counter")]
    public void InvalidFactsFailWithoutChangingReservation(string mutation)
    {
        var f=Create(); var before=f.State.Reservation;
        f=mutation switch {
            "user"=>f with { Principal=new(new ClaimsIdentity([new(ClaimTypes.NameIdentifier,Guid.Empty.ToString("D"))],"trusted")) },
            "account"=>f with { Request=f.Request with { Identity=f.Request.Identity with { AccountId=Guid.Empty } } },
            "position"=>f with { Request=f.Request with { Identity=f.Request.Identity with { PositionId=Guid.Empty } } },
            "unauthenticated"=>f with { Principal=new(new ClaimsIdentity([new(ClaimTypes.NameIdentifier,f.State.Identity.UserId.ToString("D"))])) },
            "ambiguous"=>f with { Principal=new(new ClaimsIdentity([new(ClaimTypes.NameIdentifier,f.State.Identity.UserId.ToString("D")),new(ClaimTypes.NameIdentifier,f.State.Identity.UserId.ToString("D"))],"trusted")) },
            "zero"=>f with { Request=f.Request with { Quantity=default } },
            "negative"=>f with { Request=f.Request with { Quantity=new(-1) } },
            "overclose"=>f with { Request=f.Request with { Quantity=new(4*V) }, State=f.State with { Order=f.State.Order with { Quantity=new(5*V) } } },
            "price"=>f with { Request=f.Request with { EffectivePrice=default } },
            "stale-position"=>f with { Request=f.Request with { ExpectedPositionVersion=1 } },
            "stale-account"=>f with { Request=f.Request with { ExpectedAccountVersion=1 } },
            "stale-order"=>f with { Request=f.Request with { ExpectedOrderVersion=1 } },
            "direction"=>f with { State=f.State with { Order=f.State.Order with { ClosingDirection=AllocationSide.Long } } },
            "reduce-only"=>f with { State=f.State with { Order=f.State.Order with { ReduceOnly=false } } },
            "overfill"=>f with { State=f.State with { Order=f.State.Order with { Filled=new(3*V) } } },
            "closed"=>f with { State=f.State with { IsOpen=false } },
            "protections"=>f with { State=f.State with { HasActiveProtections=true } },
            "instrument"=>f with { Market=f.Market with { InstrumentId="other" } },
            "tick"=>f with { Market=f.Market with { Tick=new(2) } },
            "step"=>f with { Market=f.Market with { Step=new(2) } },
            "multiplier"=>f with { Market=f.Market with { MultiplierUnits=2 } },
            "negative-fee"=>f with { Market=f.Market with { FeeRateUnits=-1 } },
            "excess-fee"=>f with { Market=f.Market with { FeeRateUnits=V } },
            "margin"=>f with { State=f.State with { Balances=f.State.Balances with { PositionMargin=default } } },
            "available"=>f with { State=f.State with { Balances=f.State.Balances with { Available=new(-1) } } },
            "deficit"=>f with { State=f.State with { Balances=f.State.Balances with { Deficit=new(1) } } },
            "quantity-state"=>f with { State=f.State with { PositionQuantity=new(2*V) } },
            "checkpoint"=>f with { State=f.State with { Reservation=f.State.Reservation with { Checkpoint=f.State.Reservation.Checkpoint with { Digest="tampered" } } } },
            "certificate"=>f with { State=f.State with { Reservation=f.State.Reservation with { Certificate=f.State.Reservation.Certificate with { Digest="tampered" } } } },
            "key"=>f with { Request=f.Request with { IdempotencyKey="bad\ud800" } },
            _=>f with { State=f.State with { AccountVersion=f.State.TrustedEnvelope.CounterLimit }, Request=f.Request with { ExpectedAccountVersion=f.State.TrustedEnvelope.CounterLimit } }
        };
        Assert.Equal(SettlementStatus.Rejected,f.Run().Status);
        Assert.Equal(BigInteger.Zero,before.Checkpoint.ClosedQuantity); Assert.Equal(0,before.Checkpoint.TotalOperations);
    }

    [Theory]
    [InlineData("identity")][InlineData("market")][InlineData("before")][InlineData("after")]
    [InlineData("fill")][InlineData("position")][InlineData("order")][InlineData("cash")]
    [InlineData("residual")][InlineData("capacity")][InlineData("receipt")][InlineData("outbox")]
    [InlineData("fee")][InlineData("balance")][InlineData("claim")][InlineData("duplicate-fee")]
    [InlineData("unbalanced")][InlineData("wrong-account")][InlineData("account-version")][InlineData("account-transition")]
    [InlineData("missing-cash-array")][InlineData("missing-residual-array")]
    public void IncompleteOrTamperedWriteSetCannotValidate(string missing)
    {
        var f=Create(rate:1); var p=f.Accepted();
        var bad=missing switch {
            "identity"=>p with { Identity=null! }, "market"=>p with { Market=null! },
            "before"=>p with { Before=null! }, "after"=>p with { After=null! },
            "fill"=>p with { Fill=null! }, "position"=>p with { Position=null! }, "order"=>p with { Order=null! },
            "cash"=>p with { CashLines=[] }, "residual"=>p with { ResidualLines=[] },
            "capacity"=>p with { Capacity=null! }, "receipt"=>p with { Receipt=null! }, "outbox"=>p with { Outbox=null! },
            "fee"=>p with { Fill=p.Fill with { Fee=default } },
            "balance"=>p with { After=p.After with { Available=new(1) } },
            "claim"=>p with { ResidualLines=[p.ResidualLines[0] with { Amount=new Rational(1) },p.ResidualLines[1]] },
            "unbalanced"=>p with { CashLines=p.CashLines.SetItem(0,p.CashLines[0] with { Amount=new(1) }) },
            "wrong-account"=>p with { CashLines=p.CashLines.SetItem(0,p.CashLines[0] with { Account=SettlementLedgerAccount.FeeExpense }) },
            "account-version"=>p with { Account=p.Account with { PreviousVersion=1 } },
            "account-transition"=>p with { Account=null! },
            "missing-cash-array"=>p with { CashLines=default },
            "missing-residual-array"=>p with { ResidualLines=default },
            _=>p with { CashLines=p.CashLines.Add(p.CashLines.Single(x=>x.Account==SettlementLedgerAccount.FeeExpense)) }
        };
        Assert.False(ExactSettlementValidator.Validate(f.Principal,f.State,f.Market,f.Request,bad,f.Registry,new(f.Profile)).Valid);
    }

    [Fact]
    public void ExhaustionAndOversizedInputsLeavePriorStateAndSharedMeterIntact()
    {
        var f=Create(); var original=f.State.Reservation; var budget=new CapacityOperationBudget(f.Profile);
        budget.ChargeInfrastructure(f.Profile.Limits.EstimatedBytes,0); var usage=budget.Usage;
        Assert.Equal(SettlementStatus.Rejected,f.Run(budget:budget).Status); Assert.Equal(usage,budget.Usage);
        f=f with { Request=f.Request with { Quantity=new(BigInteger.One << (f.Profile.Limits.IntegerBits+1)) } };
        Assert.Equal(SettlementStatus.Rejected,f.Run().Status); Assert.Same(original,f.State.Reservation);
    }

    [Fact]
    public void PlanningAndValidationUseOnePinnedCumulativeBudget()
    {
        var f=Create(); var budget=new CapacityOperationBudget(f.Profile); var result=f.Run(budget:budget);
        Assert.NotNull(result.Plan); var prior=budget.Usage;
        Assert.True(ExactSettlementValidator.Validate(f.Principal,f.State,f.Market,f.Request,result.Plan,f.Registry,budget).Valid);
        Assert.True(budget.Usage.Operations>prior.Operations); Assert.True(budget.Usage.EstimatedBytes>prior.EstimatedBytes);
        Assert.Equal(SettlementStatus.Rejected,f.Run(budget:new(CapacityTestData.Profile(2))).Status);
        Assert.Equal(BigInteger.Zero,f.State.Reservation.Checkpoint.ClosedQuantity);
    }

    [Fact]
    public void CanonicalIntentAndPlanAreCultureIndependent()
    {
        var old=CultureInfo.CurrentCulture; var ui=CultureInfo.CurrentUICulture;
        try {
            var f=Create(); CultureInfo.CurrentCulture=CultureInfo.GetCultureInfo("en-US"); var first=f.Accepted();
            CultureInfo.CurrentCulture=CultureInfo.GetCultureInfo("fa-IR"); CultureInfo.CurrentUICulture=CultureInfo.CurrentCulture;
            var second=f.Accepted(); Assert.Equal(first.Receipt,second.Receipt);
            Assert.Equal(first.Capacity,second.Capacity); Assert.Equal(first.CashLines.ToArray(),second.CashLines.ToArray());
        } finally { CultureInfo.CurrentCulture=old; CultureInfo.CurrentUICulture=ui; }
    }

    [Theory]
    [InlineData("product")][InlineData("step-alignment")][InlineData("tick-alignment")]
    [InlineData("negative-order")][InlineData("negative-margin")][InlineData("zero-id")]
    [InlineData("empty-schedule")][InlineData("missing-balance")][InlineData("missing-order")]
    public void UnsupportedAndMissingFactsFailClosed(string mutation)
    {
        var f=Create();
        if(mutation=="tick-alignment")
        {
            var e=f.State.TrustedEnvelope with { TickUnits=3 };
            var a=CapacityTestData.Admit(f.Profile,e); var store=new DeterministicReservationJournal(new(8));
            Assert.True(new ReservationCoordinator(store,f.Registry).Initialize(a.Certificate,e));
            f=f with { State=f.State with { TrustedEnvelope=e,Reservation=store.Read(e.ScopeId) },Market=f.Market with { Tick=new(3) } };
        }
        else f=mutation switch {
            "product"=>f with { Market=f.Market with { Product=(SettlementProduct)2 } },
            "step-alignment"=>f with { Request=f.Request with { Quantity=new(V+1) } },
            "negative-order"=>f with { State=f.State with { Order=f.State.Order with { Filled=new(-1) } } },
            "negative-margin"=>f with { State=f.State with { Balances=f.State.Balances with { PositionMargin=new(-1) } } },
            "zero-id"=>f with { State=f.State with { Identity=f.State.Identity with { FillId=Guid.Empty } },Request=f.Request with { Identity=f.Request.Identity with { FillId=Guid.Empty } } },
            "empty-schedule"=>f with { Market=f.Market with { FeeScheduleVersion="" } },
            "missing-balance"=>f with { State=f.State with { Balances=null! } },
            _=>f with { State=f.State with { Order=null! } }
        };
        Assert.Equal(SettlementStatus.Rejected,f.Run().Status);
    }

    [Fact]
    public void ZeroEconomicChangeProducesNoFabricatedFeeOrPnlLines()
    {
        var f=Create(price:2,quantity:3,cost:6*U); var p=f.Accepted();
        Assert.Equal(BigInteger.Zero,p.Fill.Fee.Value); Assert.Equal(default,p.Fill.Allocation.EconomicChange);
        Assert.All(p.CashLines,x=>Assert.Equal(SettlementComponent.MarginRelease,x.Component));
        Assert.Empty(p.ResidualLines); AssertConserved(f,p);
    }

    [Fact]
    public void ValidationFailureCannotPublishOrConsumeCapacity()
    {
        var f=Create(); var p=f.Accepted(); var old=f.State.Reservation;
        var bad=p with { Capacity=p.Capacity with { Event=p.Capacity.Event with {
            Receipt=p.Capacity.Event.Receipt with { PostedGross=1 } } } };
        Assert.False(ExactSettlementValidator.Validate(f.Principal,f.State,f.Market,f.Request,bad,f.Registry,new(f.Profile)).Valid);
        Assert.Same(old,f.State.Reservation); Assert.Equal(BigInteger.Zero,old.Checkpoint.Version);
        Assert.Equal(p.Receipt,f.Accepted().Receipt);
    }

    public static IEnumerable<object[]> MixedCloseCases()
    {
        foreach (var side in new[] { AllocationSide.Long, AllocationSide.Short })
        foreach (var partition in new[] { 0, 1, 2, 3 })
        foreach (var lowFunds in new[] { false, true })
        foreach (var fee in new[] { false, true })
            yield return [side, partition, lowFunds, fee];
    }

    [Theory]
    [MemberData(nameof(MixedCloseCases))]
    public void MixedPricePartitionsMatchIndependentIntegerBookkeeping(
        AllocationSide side, int partition, bool lowFunds, bool chargeFee)
    {
        var parts = partition switch { 0 => new[] { 1, 1, 1 }, 1 => [2, 1], 2 => [1, 2], _ => [3] };
        var prices = new[] { 1, 3, 2 };
        var rate = chargeFee ? V / 100 : BigInteger.Zero;
        var f = Create(side, wallet: lowFunds ? U : 10 * U, rate: rate);
        BigInteger closed = 0, exits = 0, fees = 0, posted = 0, released = 0;
        BigInteger available = f.State.Balances.Available.Value, deficit = 0;
        Rational residual = default;
        for (var n = 0; n < parts.Length; n++)
        {
            f = f with { Request = f.Request with { Quantity = new(parts[n] * V), EffectivePrice = new(prices[n] * V) } };
            var plan = f.Accepted();
            var quantity = parts[n] * V;
            closed += quantity;
            exits += prices[n] * V * quantity * V * V;
            var fee = prices[n] * V * quantity * V * rate;
            fees += fee;
            // Independent integer quotient/remainder oracle, not the production
            // allocation/floor/prefix helpers. Negative gross requires signed floor.
            var numerator = (int)side * (exits * (3 * V) - 5 * U * closed);
            var nextPosted = BigInteger.DivRem(numerator, 3 * V, out var remainder);
            if (remainder.Sign < 0) nextPosted--;
            var nextReleased = U * closed / (3 * V);
            var release = nextReleased - released;
            var pnl = nextPosted - posted;
            available += release;
            if (pnl.Sign >= 0) available += pnl;
            else
            {
                var paid = BigInteger.Min(available, -pnl);
                available -= paid;
                deficit += -pnl - paid;
            }
            var paidFee = BigInteger.Min(available, fee);
            available -= paidFee;
            deficit += fee - paidFee;
            var nextResidual = new Rational(numerator - nextPosted * (3 * V), 3 * V);
            Assert.Equal(pnl, plan.Fill.Allocation.PostedChange.Value);
            Assert.Equal(nextResidual - residual, plan.Fill.Allocation.ResidualChange);
            Assert.Equal(fee, plan.Fill.Fee.Value);
            Assert.Equal(release, plan.Fill.ReleasedMargin.Value);
            Assert.Equal(available, plan.After.Available.Value);
            Assert.Equal(deficit, plan.After.Deficit.Value);
            Assert.Equal(U - nextReleased, plan.After.PositionMargin.Value);
            Assert.Equal(fees, plan.Capacity.Event.Receipt.Next.Fees);
            Assert.Equal(exits, plan.Capacity.Event.Receipt.Next.ExitNotional);
            Assert.Equal(n + 1, plan.Account.NextVersion);
            Assert.Equal(n + 1, plan.Position.NextVersion);
            Assert.Equal(n + 1, plan.Order.After.Version);
            Assert.Equal(n + 1, plan.Capacity.Event.Receipt.Next.Version);
            AssertConserved(f, plan);
            posted = nextPosted; released = nextReleased; residual = nextResidual;
            f = Advance(f, plan, 1, "mixed-" + (n + 1));
        }
        Assert.Equal(3 * V, closed);
        Assert.Equal(U, released);
        Assert.Equal(default, residual);
        Assert.False(f.State.IsOpen);
        Assert.Equal(BigInteger.Zero, f.State.Balances.PositionMargin.Value);
    }

    [Theory]
    [InlineData("balanced-extra-fee")]
    [InlineData("balanced-residual")]
    [InlineData("component-substitution")]
    public void BalancedButForgedWriteSetsFailExactTemplateValidation(string mutation)
    {
        var f = Create(rate: 1);
        var plan = f.Accepted();
        var bad = mutation switch
        {
            "balanced-extra-fee" => plan with { CashLines = plan.CashLines
                .Add(new(SettlementComponent.ExitFee, SettlementLedgerAccount.FeeExpense, SettlementPostingSide.Debit, new(1)))
                .Add(new(SettlementComponent.ExitFee, SettlementLedgerAccount.Available, SettlementPostingSide.Credit, new(1))) },
            "balanced-residual" => plan with { ResidualLines = [
                plan.ResidualLines[0] with { Amount = new Rational(1) },
                plan.ResidualLines[1] with { Amount = new Rational(1) }] },
            _ => plan with { CashLines = plan.CashLines.Select(x => x.Component == SettlementComponent.MarginRelease
                ? x with { Component = SettlementComponent.RealizedPnl } : x).ToImmutableArray() }
        };
        Assert.Equal(bad.CashLines.Where(x => x.Side == SettlementPostingSide.Debit).Aggregate(BigInteger.Zero, (a, x) => a + x.Amount.Value),
            bad.CashLines.Where(x => x.Side == SettlementPostingSide.Credit).Aggregate(BigInteger.Zero, (a, x) => a + x.Amount.Value));
        Assert.Equal(bad.ResidualLines[0].Amount, bad.ResidualLines[1].Amount);
        var result = ExactSettlementValidator.Validate(f.Principal, f.State, f.Market, f.Request,
            bad, f.Registry, new(f.Profile));
        Assert.False(result.Valid);
        Assert.Equal("write-set-mismatch", result.Code);
        Assert.Equal(BigInteger.Zero, f.State.Reservation.Checkpoint.Version);
    }

    [Theory]
    [InlineData(AllocationSide.Long, "before")] [InlineData(AllocationSide.Short, "before")]
    [InlineData(AllocationSide.Long, "partial")] [InlineData(AllocationSide.Short, "partial")]
    [InlineData(AllocationSide.Long, "rebase")] [InlineData(AllocationSide.Short, "rebase")]
    [InlineData(AllocationSide.Long, "later-fill")] [InlineData(AllocationSide.Short, "later-fill")]
    public void HistoricalReplaySurvivesLaterStateAndNeverSpendsCloseCapacity(AllocationSide side, string stage)
    {
        var original = Create(side); var first = original.Accepted(); original.RetainForReplay(first);
        var current = stage == "before" ? original : stage == "partial" ? Advance(original, first, 1, "later") : RebaseAfter(original, first);
        if (stage == "later-fill")
        {
            var identity = current.State.Identity with { FillId = Guid.Parse("00000000-0000-0000-0000-000000000006") };
            current = current with { State = current.State with { Identity = identity }, Request = current.Request with {
                Identity = identity, IdempotencyKey = "later", ExpectedAccountVersion = current.State.AccountVersion,
                ExpectedPositionVersion = current.State.PositionVersion, ExpectedOrderVersion = current.State.Order.Version } };
            var later = current.Accepted(); current.RetainForReplay(later);
            current = Advance(current, later, 1, "next");
        }
        current = current with { Request = original.Request, State = current.State with { Identity = original.Request.Identity } };
        var state = current.State;
        var close = new CapacityOperationBudget(current.Profile);
        close.ChargeInfrastructure(current.Profile.Limits.EstimatedBytes, 0); // Even a fully spent close meter is untouched.
        var usage = close.Usage;
        var verification = new CapacityOperationBudget(original.Profile);
        var record = original.Receipts.Record;
        for (var n = 0; n < 4; n++)
        {
            var priorVerification = verification.Usage;
            var replay = current.Run(first.Receipt, close, verification);
            Assert.Equal(SettlementStatus.Replay, replay.Status); Assert.Same(first.Receipt, replay.Receipt);
            Assert.Null(replay.Plan); // No new cash, outbox or capacity intents.
            Assert.Equal(usage, close.Usage); Assert.Same(state, current.State);
            Assert.Same(record, current.Receipts.Record);
            Assert.True(verification.Usage.EstimatedBytes > priorVerification.EstimatedBytes);
            Assert.True(verification.Usage.WorkUnits > priorVerification.WorkUnits);
        }
    }

    [Theory]
    [InlineData("quantity")] [InlineData("price")] [InlineData("fee")] [InlineData("fill")]
    [InlineData("position")] [InlineData("order")] [InlineData("instrument")] [InlineData("product")]
    [InlineData("tick")] [InlineData("step")] [InlineData("multiplier")] [InlineData("spec")]
    [InlineData("frame")] [InlineData("fee-schedule")] [InlineData("slippage-schedule")]
    [InlineData("account-version")] [InlineData("position-version")] [InlineData("order-version")]
    public void ChangedOriginalFactsConflictAfterRebaseWithoutNewIntents(string change)
    {
        var original = Create(); var first = original.Accepted(); original.RetainForReplay(first);
        var f = RebaseAfter(original, first);
        f = change switch {
            "quantity" => f with { Request = f.Request with { Quantity = new(2 * V) } },
            "price" => f with { Request = f.Request with { EffectivePrice = new(3 * V) } },
            "fee" => f with { Market = f.Market with { FeeRateUnits = 1 } },
            "fill" => f with { Request = f.Request with { Identity = f.Request.Identity with { FillId = Guid.Parse("00000000-0000-0000-0000-000000000009") } } },
            "position" => f with { Request = f.Request with { Identity = f.Request.Identity with { PositionId = Guid.Parse("00000000-0000-0000-0000-000000000009") } } },
            "order" => f with { Request = f.Request with { Identity = f.Request.Identity with { OrderId = Guid.Parse("00000000-0000-0000-0000-000000000009") } } },
            "instrument" => f with { Market = f.Market with { InstrumentId = "other" } },
            "product" => f with { Market = f.Market with { Product = (SettlementProduct)2 } },
            "tick" => f with { Market = f.Market with { Tick = new(2) } },
            "step" => f with { Market = f.Market with { Step = new(2) } },
            "multiplier" => f with { Market = f.Market with { MultiplierUnits = 1 } },
            "spec" => f with { Market = f.Market with { SpecificationVersion = "spec-2" } },
            "frame" => f with { Market = f.Market with { FrameId = "frame-2" } },
            "fee-schedule" => f with { Market = f.Market with { FeeScheduleVersion = "fee-2" } },
            "slippage-schedule" => f with { Market = f.Market with { SlippageScheduleVersion = "slip-2" } },
            "account-version" => f with { Request = f.Request with { ExpectedAccountVersion = 2 } },
            "position-version" => f with { Request = f.Request with { ExpectedPositionVersion = 2 } },
            _ => f with { Request = f.Request with { ExpectedOrderVersion = 2 } }
        };
        f = f with { State = f.State with { Identity = f.Request.Identity } };
        var close = new CapacityOperationBudget(f.Profile); var state = f.State.Reservation;
        var result = f.Run(first.Receipt, close, new(original.Profile));
        Assert.Equal(SettlementStatus.IdempotencyConflict, result.Status);
        Assert.Null(result.Plan); Assert.Null(result.Receipt);
        Assert.Same(state, f.State.Reservation); Assert.Equal(0, close.Usage.Operations);
    }

    [Theory]
    [InlineData("fingerprint")] [InlineData("format")] [InlineData("grammar")]
    [InlineData("profile-hash")] [InlineData("profile-version")] [InlineData("missing-profile")]
    [InlineData("identity")] [InlineData("fill")] [InlineData("fee")] [InlineData("balance")]
    [InlineData("allocation")] [InlineData("order")] [InlineData("position")] [InlineData("hash")]
    [InlineData("missing-fill")] [InlineData("oversized")]
    public void CorruptAuthenticatedReadIsRejectedWithoutSpendingCloseBudget(string mutation)
    {
        var f = Create(); var plan = f.Accepted(); f.RetainForReplay(plan);
        f.Receipts.CorruptReturn = record => mutation switch {
            "fingerprint" => record with { ReceiptFingerprint = new string('A', 64) },
            "format" => record with { FormatVersion = 2 },
            "grammar" => record with { RequestGrammar = "future-financial-policy" },
            "profile-hash" => record with { Profile = record.Profile with { Hash = new string('A', 64) } },
            "profile-version" => record with { Profile = record.Profile with { Version = 2 } },
            "missing-profile" => record with { Profile = null! },
            "identity" => record with { Receipt = record.Receipt with { Identity = record.Receipt.Identity with { AccountId = Guid.Empty } } },
            "fill" => record with { Receipt = record.Receipt with { Fill = record.Receipt.Fill with { Identity = record.Receipt.Identity with { FillId = Guid.Empty } } } },
            "fee" => record with { Receipt = record.Receipt with { Fill = record.Receipt.Fill with { Fee = new(1) } } },
            "balance" => record with { Receipt = record.Receipt with { Balances = record.Receipt.Balances with { Available = new(1) } } },
            "allocation" => record with { Receipt = record.Receipt with { Fill = record.Receipt.Fill with { Allocation = record.Receipt.Fill.Allocation with { EconomicChange = new Rational(1) } } } },
            "order" => record with { Receipt = record.Receipt with { Order = record.Receipt.Order with { After = record.Receipt.Order.After with { Filled = new(2 * V) } } } },
            "position" => record with { Receipt = record.Receipt with { Position = record.Receipt.Position with { After = new(1) } } },
            "hash" => record with { Receipt = record.Receipt with { RequestHash = new string('A', 64) } },
            "missing-fill" => record with { Receipt = record.Receipt with { Fill = null! } },
            _ => record with { Receipt = record.Receipt with { Fill = record.Receipt.Fill with { Fee = new(BigInteger.One << (f.Profile.Limits.IntegerBits + 1)) } } }
        };
        var close = new CapacityOperationBudget(f.Profile);
        Assert.Equal(SettlementStatus.Rejected, f.Run(plan.Receipt, close).Status);
        Assert.Equal(0, close.Usage.Operations); Assert.Equal(BigInteger.Zero, f.State.Reservation.Checkpoint.Version);
    }

    [Theory] [InlineData(false)] [InlineData(true)]
    public void BareOrForgedReceiptCannotSupplyItsOwnAuthority(bool forged)
    {
        var f = Create(); var plan = f.Accepted(); f.RetainForReplay(plan);
        var candidate = forged ? plan.Receipt with { Balances = plan.After with { Available = new(123) } } : plan.Receipt;
        // Even recomputing a self-consistent unkeyed checksum does not change the trusted source's expected value.
        var profile = f.Receipts.Record!.Profile;
        _ = SettlementReplayIntegrity.Fingerprint(candidate, profile, new(f.Profile));
        var close = new CapacityOperationBudget(f.Profile);
        var noAuthority = ExactSettlementPlanner.Plan(f.Principal, f.State, f.Market, f.Request, f.Registry, close, candidate);
        Assert.Equal(SettlementStatus.Rejected, noAuthority.Status);
        if (forged) Assert.Equal(SettlementStatus.Rejected, f.Run(candidate, close).Status);
        Assert.Equal(0, close.Usage.Operations);
    }

    [Theory] [InlineData("user")] [InlineData("account")]
    public void CrossScopeReceiptReplayIsRejected(string scope)
    {
        var f = Create(); var plan = f.Accepted(); f.RetainForReplay(plan);
        var id = f.Request.Identity;
        id = scope == "user" ? id with { UserId = Guid.Parse("00000000-0000-0000-0000-000000000009") }
            : id with { AccountId = Guid.Parse("00000000-0000-0000-0000-000000000009") };
        f = f with { State = f.State with { Identity = id }, Request = f.Request with { Identity = id },
            Principal = new(new ClaimsIdentity([new(ClaimTypes.NameIdentifier, id.UserId.ToString("D"))], "trusted-test")) };
        var result = f.Run(plan.Receipt);
        Assert.Equal(SettlementStatus.Rejected, result.Status); Assert.Null(result.Plan); Assert.Null(result.Receipt);
    }

    [Theory] [InlineData("old-profile")] [InlineData("unregistered")] [InlineData("bad-certificate")]
    public void HistoricalReplayDoesNotRelaxAdmissionForNewPlans(string mutation)
    {
        var original = Create(); var first = original.Accepted(); var f = RebaseAfter(original, first);
        var identity = f.Request.Identity with { FillId = Guid.Parse("00000000-0000-0000-0000-000000000006") };
        f = f with { State = f.State with { Identity = identity }, Request = f.Request with { Identity = identity, IdempotencyKey = "new-fill",
            ExpectedAccountVersion = f.State.AccountVersion, ExpectedPositionVersion = f.State.PositionVersion, ExpectedOrderVersion = f.State.Order.Version } };
        Assert.Equal(SettlementStatus.Planned, f.Run().Status);
        if (mutation == "unregistered") f = f with { Registry = original.Registry };
        if (mutation == "bad-certificate") f = f with { State = f.State with { Reservation = f.State.Reservation with {
            Certificate = f.State.Reservation.Certificate with { ProfileHash = new string('A', 64) } } } };
        Assert.Equal(SettlementStatus.Rejected, f.Run(budget: new(mutation == "old-profile" ? original.Profile : f.Profile)).Status);
    }

    [Theory] [InlineData("missing-budget")] [InlineData("same-budget")] [InlineData("wrong-budget")]
    [InlineData("exhausted")] [InlineData("missing-history")]
    public void ReplayVerificationRemainsExplicitPinnedAndBounded(string mode)
    {
        var f = Create(); var plan = f.Accepted(); f.RetainForReplay(plan);
        var close = new CapacityOperationBudget(f.Profile);
        var verify = mode == "same-budget" ? close : new CapacityOperationBudget(mode == "wrong-budget" ? CapacityTestData.Profile(2) : f.Profile);
        if (mode == "exhausted") verify.ChargeInfrastructure(f.Profile.Limits.EstimatedBytes, 0);
        var before = verify.Usage;
        var registry = mode == "missing-history" ? new CapacityProfileRegistry([]) : f.Registry;
        var result = ExactSettlementPlanner.Plan(f.Principal, f.State, f.Market, f.Request, registry, close, plan.Receipt,
            f.Receipts, mode == "missing-budget" ? null : verify);
        Assert.Equal(SettlementStatus.Rejected, result.Status); Assert.Null(result.Plan);
        Assert.Equal(0, close.Usage.Operations);
        Assert.Equal(before, verify.Usage);
    }

    [Theory] [InlineData(AllocationSide.Long)] [InlineData(AllocationSide.Short)]
    public void DistinctFillsHaveDistinctDeterministicIdsWhileRetriesRetainIdentity(AllocationSide side)
    {
        var f = Create(side); var ids = new HashSet<Guid>();
        for (var n = 0; n < 3; n++)
        {
            var request = f.Request; var plan = f.Accepted(); f.RetainForReplay(plan);
            Assert.True(ids.Add(plan.Fill.Identity.FillId));
            Assert.Equal(request.Identity, plan.Fill.Identity);
            var retry = f.Run(plan.Receipt);
            Assert.Equal(SettlementStatus.Replay, retry.Status); Assert.Same(plan.Receipt, retry.Receipt);
            f = Advance(f, plan, 1, "next-" + n);
        }
        Assert.Equal(3, ids.Count);
    }

    [Theory] [InlineData(AllocationSide.Long)] [InlineData(AllocationSide.Short)]
    public void OriginalV1RequestHashRemainsByteCompatible(AllocationSide side)
    {
        var f = Create(side); var i = f.Request.Identity; var r = f.Request; var m = f.Market; var p = f.Profile;
        // Independent encoding of the pre-remediation v1 field sequence. No production
        // hashing/formatting helper is used by this compatibility oracle.
        object[] fields = ["exact-reduce-fill-v1", i.UserId.ToString("D"), i.AccountId.ToString("D"),
            i.PositionId.ToString("D"), i.OrderId.ToString("D"), i.FillId.ToString("D"), r.IdempotencyKey,
            r.ExpectedAccountVersion, r.ExpectedPositionVersion, r.ExpectedOrderVersion, r.Quantity.Value, r.EffectivePrice.Value,
            (int)m.Product, m.InstrumentId, m.SpecificationVersion, m.FrameId, m.FeeScheduleVersion, m.SlippageScheduleVersion,
            m.Tick.Value, m.Step.Value, m.MultiplierUnits, m.FeeRateUnits, p.Id, p.Version, p.Hash];
        var encoding = new System.Text.UTF8Encoding(false, true);
        var text = string.Concat(fields.Select(value => {
            var field = value is IFormattable formattable ? formattable.ToString(null, CultureInfo.InvariantCulture) : (string)value;
            return encoding.GetByteCount(field).ToString(CultureInfo.InvariantCulture) + ":" + field;
        }));
        var expected = Convert.ToHexString(System.Security.Cryptography.SHA256.HashData(encoding.GetBytes(text)));
        Assert.Equal(expected, f.Accepted().Receipt.RequestHash);
    }

    [Fact]
    public void TrustedLookupReplaysWithoutCallerReceiptAndAcceptsAnIdenticalDeserializedCopy()
    {
        var f = Create(); var plan = f.Accepted(); f.RetainForReplay(plan);
        var close = new CapacityOperationBudget(f.Profile);
        var verification = new CapacityOperationBudget(f.Profile);
        var result = ExactSettlementPlanner.Plan(f.Principal, f.State, f.Market, f.Request, f.Registry, close,
            replaySource: f.Receipts, replayVerificationBudget: verification);
        Assert.Equal(SettlementStatus.Replay, result.Status); Assert.Same(plan.Receipt, result.Receipt); Assert.Null(result.Plan);
        var copy = plan.Receipt with { Fill = plan.Fill with { Allocation = plan.Fill.Allocation with { } } };
        Assert.NotSame(plan.Receipt, copy); Assert.Equal(plan.Receipt, copy);
        Assert.Equal(SettlementStatus.Replay, f.Run(copy, close, verification).Status);
        Assert.Equal(0, close.Usage.Operations);
    }

    [Theory] [InlineData(AllocationSide.Long)] [InlineData(AllocationSide.Short)]
    public void FullCloseReceiptRemainsReplayableWithoutReopeningThePosition(AllocationSide side)
    {
        var f = Create(side, quantity: 3); var plan = f.Accepted(); f.RetainForReplay(plan);
        var closed = Advance(f, plan, 1, "unused");
        closed = closed with { State = closed.State with { Identity = f.Request.Identity }, Request = f.Request };
        Assert.False(closed.State.IsOpen);
        var state = closed.State; var close = new CapacityOperationBudget(f.Profile);
        var result = closed.Run(plan.Receipt, close);
        Assert.Equal(SettlementStatus.Replay, result.Status); Assert.Null(result.Plan);
        Assert.Same(state, closed.State); Assert.False(closed.State.IsOpen); Assert.Equal(0, close.Usage.Operations);
    }

    // Supplemental offline contracts. No financial store, authentication provider or durable commit is simulated here.
    private sealed class SupplementalReplaySource(Func<Guid, Guid, string, SettlementReplayRecord?> resolve) : ISettlementReplaySource
    {
        internal int Reads { get; private set; }
        public SettlementReplayRecord? Resolve(Guid userId, Guid accountId, string idempotencyKey)
        {
            Reads++;
            return resolve(userId, accountId, idempotencyKey);
        }
    }

    [Theory]
    [InlineData(AllocationSide.Long, "historical")] [InlineData(AllocationSide.Short, "historical")]
    [InlineData(AllocationSide.Long, "current")] [InlineData(AllocationSide.Short, "current")]
    [InlineData(AllocationSide.Long, "unrelated")] [InlineData(AllocationSide.Short, "unrelated")]
    public void SupplementalReplayAcrossSuccessiveRebases(AllocationSide side, string closeProfile)
    {
        var f = Create(side); var first = f.Accepted(); f.RetainForReplay(first);
        var profiles = Enumerable.Range(1, 4).Select(version => version == 1 ? f.Profile : CapacityTestData.Profile(version, k: 512)).ToArray();
        var registry = new CapacityProfileRegistry(profiles);
        var store = new DeterministicReservationJournal(new(8));
        var coordinator = new ReservationCoordinator(store, registry);
        var envelope = f.State.TrustedEnvelope;
        Assert.True(coordinator.Initialize(f.State.Reservation.Certificate, envelope));
        Assert.Equal(ConsumptionStatus.Committed, coordinator.Consume(envelope.ScopeId,
            new(f.Request.IdempotencyKey, 0, ReservationAction.Reduce, f.Profile.Id, f.Profile.Version,
                f.Request.Quantity.Value, f.Request.EffectivePrice.Value, f.Market.FeeRateUnits, 0, 0)).Status);
        Assert.Equal(first.Capacity.Event.Receipt.Next, store.Read(envelope.ScopeId).Checkpoint);
        var verification = new CapacityOperationBudget(f.Profile);
        for (var version = 2; version <= 4; version++)
        {
            var previous = store.Read(envelope.ScopeId);
            Assert.Equal(ConsumptionStatus.Committed, coordinator.Consume(envelope.ScopeId,
                new("upgrade-" + version, previous.Checkpoint.Version, ReservationAction.Rebase,
                    profiles[version - 1].Id, version, V, 0, 0, 4 * U, U)).Status);
            var current = store.Read(envelope.ScopeId);
            var snapshot = f.State with { AccountVersion = version, PositionVersion = version,
                PositionQuantity = current.Certificate.Envelope.Anchor.Quantity, Order = first.Order.After,
                TrustedEnvelope = current.Certificate.Envelope, Reservation = current,
                Balances = new(new(current.Checkpoint.Wallet - U), new(U), new(current.Checkpoint.Deficit)) };
            var selected = closeProfile == "historical" ? f.Profile : closeProfile == "current" ? profiles[version - 1] : CapacityTestData.Profile(99, k: 512);
            var close = new CapacityOperationBudget(selected);
            close.ChargeInfrastructure(selected.Limits.EstimatedBytes, 0);
            var usage = close.Usage;
            for (var retry = 0; retry < 3; retry++)
            {
                var beforeVerification = verification.Usage;
                var result = ExactSettlementPlanner.Plan(f.Principal, snapshot, f.Market, f.Request,
                    registry, close, first.Receipt, f.Receipts, verification);
                Assert.Equal(SettlementStatus.Replay, result.Status); Assert.Same(first.Receipt, result.Receipt);
                Assert.Null(result.Plan); // No capacity, cash, residual, fill or outbox write-set is produced.
                Assert.Equal(usage, close.Usage); Assert.Same(selected, close.Profile);
                Assert.Same(current, snapshot.Reservation); Assert.Same(current, store.Read(envelope.ScopeId));
                Assert.Equal(version, current.Checkpoint.Version);
                Assert.True(verification.Usage.EstimatedBytes > beforeVerification.EstimatedBytes);
            }
        }
    }

    [Theory]
    [InlineData(false, false, false)] [InlineData(false, false, true)]
    [InlineData(false, true, false)] [InlineData(false, true, true)]
    [InlineData(true, false, false)] [InlineData(true, false, true)]
    [InlineData(true, true, false)] [InlineData(true, true, true)]
    public void SupplementalSourceMissUsesNormalAdmission(bool candidate, bool changedKey, bool staleState)
    {
        var f = Create(); var first = f.Accepted();
        // First is only a proposed plan, not a retained receipt. A miss is authoritative only
        // inside this explicit test source; future committed uniqueness/CAS is a separate gate.
        var request = f.Request with { IdempotencyKey = changedKey ? "different-operation" : f.Request.IdempotencyKey };
        var state = staleState ? Advance(f, first, 1, "unused").State with { Identity = request.Identity } : f.State;
        var source = new SupplementalReplaySource((user, account, key) => {
            Assert.Equal(request.Identity.UserId, user); Assert.Equal(request.Identity.AccountId, account);
            Assert.Equal(request.IdempotencyKey, key); return null;
        });
        var close = new CapacityOperationBudget(f.Profile); var verification = new CapacityOperationBudget(f.Profile);
        var beforeVerification = verification.Usage;
        var result = ExactSettlementPlanner.Plan(f.Principal, state, f.Market, request, f.Registry, close,
            candidate ? first.Receipt : null, source, verification);
        Assert.Equal(1, source.Reads); Assert.Equal(beforeVerification, verification.Usage);
        Assert.Same(staleState ? state.Reservation : f.State.Reservation, state.Reservation);
        if (candidate || staleState)
        {
            Assert.Equal(SettlementStatus.Rejected, result.Status); Assert.Null(result.Plan); Assert.Null(result.Receipt);
            if (candidate) Assert.Equal(0, close.Usage.Operations);
        }
        else
        {
            Assert.Equal(SettlementStatus.Planned, result.Status); Assert.NotNull(result.Plan);
            Assert.Equal(request.Identity, result.Plan.Identity);
            Assert.Equal(first.After, result.Plan.After); Assert.Equal(first.Fill, result.Plan.Fill);
            Assert.Equal(!changedKey, first.Receipt.RequestHash == result.Receipt!.RequestHash);
            Assert.True(close.Usage.Operations > 0); // A genuinely new proposal uses ordinary admission.
        }
        Assert.Equal(staleState ? BigInteger.One : BigInteger.Zero, state.Reservation.Checkpoint.Version);
    }

    [Theory] [InlineData(false)] [InlineData(true)]
    public void SupplementalChangedKeyCannotBorrowAnOriginalReceipt(bool candidate)
    {
        var f = Create(); var first = f.Accepted(); f.RetainForReplay(first);
        var request = f.Request with { IdempotencyKey = "different-operation" };
        var source = new SupplementalReplaySource((_, _, _) => f.Receipts.Record);
        var close = new CapacityOperationBudget(f.Profile); var verification = new CapacityOperationBudget(f.Profile);
        var beforeClose = close.Usage; var beforeVerification = verification.Usage;
        var result = ExactSettlementPlanner.Plan(f.Principal, f.State, f.Market, request, f.Registry,
            close, candidate ? first.Receipt : null, source, verification);
        Assert.Equal(SettlementStatus.Rejected, result.Status); Assert.Null(result.Plan); Assert.Null(result.Receipt);
        Assert.Equal(beforeClose, close.Usage); Assert.Equal(beforeVerification, verification.Usage);
        Assert.Equal(1, source.Reads); Assert.Equal(BigInteger.Zero, f.State.Reservation.Checkpoint.Version);
    }

    [Theory]
    [InlineData("argument")] [InlineData("overflow")] [InlineData("capacity")]
    [InlineData("invalid-operation")] [InlineData("io")] [InlineData("cancellation")]
    public void SupplementalThrowingSourceCannotFallThroughToAdmission(string kind)
    {
        var f = Create();
        Exception failure = kind switch {
            "argument" => new ArgumentException("test source failure"),
            "overflow" => new OverflowException("test source failure"),
            "capacity" => new CapacityExceededException("supplemental-source"),
            "invalid-operation" => new InvalidOperationException("test source failure"),
            "io" => new IOException("test source failure"),
            _ => new OperationCanceledException("test source failure")
        };
        var source = new SupplementalReplaySource((_, _, _) => throw failure);
        var close = new CapacityOperationBudget(f.Profile); var verification = new CapacityOperationBudget(f.Profile);
        var state = f.State.Reservation; var beforeClose = close.Usage; var beforeVerification = verification.Usage;
        SettlementResult Run() => ExactSettlementPlanner.Plan(f.Principal, f.State, f.Market, f.Request,
            f.Registry, close, replaySource: source, replayVerificationBudget: verification);
        if (kind is "argument" or "overflow" or "capacity")
        {
            var result = Run(); Assert.Equal(SettlementStatus.Rejected, result.Status);
            Assert.Null(result.Plan); Assert.Null(result.Receipt);
            Assert.Equal(kind == "argument" ? "invalid-settlement" : kind == "overflow" ? "unsupported-resource-range" : "capacity:supplemental-source", result.Code);
        }
        else Assert.Same(failure, Record.Exception(() => { _ = Run(); }));
        Assert.Equal(1, source.Reads); Assert.Equal(beforeClose, close.Usage); Assert.Equal(beforeVerification, verification.Usage);
        Assert.Same(state, f.State.Reservation); Assert.Equal(BigInteger.Zero, state.Checkpoint.Version);
    }

    [Theory]
    [InlineData("bytes", 0, false)] [InlineData("bytes", -1, false)]
    [InlineData("work", 0, false)] [InlineData("work", -1, false)]
    [InlineData("bytes", 0, true)] [InlineData("bytes", -1, true)]
    [InlineData("work", 0, true)] [InlineData("work", -1, true)]
    public void SupplementalReplayVerificationBudgetExactBoundaries(string resource, int adjustment, bool copy)
    {
        // An explicit finite work limit separates quota rejection from Int64 counter overflow.
        var profile = CapacityTestData.Profile(k: 512, limits: CapacityTestData.Limits with { WorkUnits = 1_000_000_000_000_000 });
        var f = Create(capacityProfile: profile); var first = f.Accepted(); f.RetainForReplay(first);
        var candidate = copy ? first.Receipt with { Fill = first.Fill with { Allocation = first.Fill.Allocation with { } } } : first.Receipt;
        var measured = new CapacityOperationBudget(f.Profile); var close = new CapacityOperationBudget(f.Profile);
        var baseline = ExactSettlementPlanner.Plan(f.Principal, f.State, f.Market, f.Request, f.Registry,
            close, candidate, f.Receipts, measured);
        Assert.Equal(SettlementStatus.Replay, baseline.Status); Assert.Null(baseline.Plan);
        var required = resource == "bytes" ? measured.Usage.EstimatedBytes : measured.Usage.WorkUnits;
        var limit = resource == "bytes" ? f.Profile.Limits.EstimatedBytes : f.Profile.Limits.WorkUnits;
        Assert.True(required > 0 && required < limit);
        var verification = new CapacityOperationBudget(f.Profile);
        var precharged = checked(limit - required - adjustment);
        verification.ChargeInfrastructure(resource == "bytes" ? precharged : 0, resource == "work" ? precharged : 0);
        var beforeVerification = verification.Usage;
        close.ChargeInfrastructure(f.Profile.Limits.EstimatedBytes, 0);
        var beforeClose = close.Usage; var state = f.State.Reservation;
        var result = ExactSettlementPlanner.Plan(f.Principal, f.State, f.Market, f.Request, f.Registry,
            close, candidate, f.Receipts, verification);
        Assert.Equal(beforeClose, close.Usage); Assert.Same(state, f.State.Reservation);
        Assert.Null(result.Plan); Assert.Same(f.Profile, verification.Profile);
        if (adjustment == 0)
        {
            Assert.Equal(SettlementStatus.Replay, result.Status); Assert.Same(first.Receipt, result.Receipt);
            Assert.Equal(limit, resource == "bytes" ? verification.Usage.EstimatedBytes : verification.Usage.WorkUnits);
            Assert.Equal(measured.Usage.Operations, verification.Usage.Operations - beforeVerification.Operations);
        }
        else
        {
            Assert.Equal(SettlementStatus.Rejected, result.Status); Assert.Null(result.Receipt);
            Assert.Equal(resource == "bytes" ? "capacity:estimated-bytes" : "capacity:work-units", result.Code);
            Assert.True(verification.Usage.EstimatedBytes <= f.Profile.Limits.EstimatedBytes);
            Assert.True(verification.Usage.WorkUnits <= f.Profile.Limits.WorkUnits);
        }
        Assert.Equal(BigInteger.Zero, state.Checkpoint.Version);
    }
}
