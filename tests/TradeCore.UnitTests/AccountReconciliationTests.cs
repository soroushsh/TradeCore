using TradeCore.Application.Accounts;
using TradeCore.Application.FinancialArithmetic.Reservations;
using TradeCore.Exchange.Abstractions;
using static TradeCore.UnitTests.AccountObservationFixture;

namespace TradeCore.UnitTests;

public sealed class AccountReconciliationTests
{
    private static AccountReconciliationResult Run(InternalAccountCommitments state, AccountReadResult? read = null) =>
        AccountReconciliation.Reconcile(Binding, read ?? AccountReadResult.Success(Snapshot()), state, Now, Policy);
    private static void Retained(AccountReconciliationResult result, InternalAccountCommitments state)
    {
        Assert.Equal(state.Commitments, result.RetainedCommitments);
        Assert.Equal(result.ResourcesBefore, result.ResourcesRetained);
        Assert.Equal(ReservationAmounts.Zero, result.ResourcesReleased);
        Assert.False(result.AuthorizesNewExposure);
    }

    [Fact] public void ExternalOpenOrderMarginIsNotReservedTwice()
    {
        var state = Internal(Commitment()); var r = Run(state);
        Assert.True(r.HasUsableAvailability); Assert.Equal(0m, r.AdditionalInternalHold);
        Assert.Equal(60m, r.ObservedUncommittedAvailability); Retained(r, state);
    }

    [Fact] public void FilledPositionMarginRemainsProtectedAndIsNotDeductedTwice()
    {
        var state = Internal(Commitment(InternalCommitmentKind.FilledPosition, "position-1", 4m, 25m)); var r = Run(state);
        Assert.True(r.HasUsableAvailability); Assert.Equal(60m, r.ObservedUncommittedAvailability); Retained(r, state);
    }

    [Fact] public void OnlyUncoveredLocalMarginIsDeducted()
    {
        var pending = Commitment(hold: 20m);
        var local = Commitment(externalId: null, hold: 7m) with { Id = Guid.Parse("44444444-4444-4444-4444-444444444444") };
        var state = Internal(pending, local); var r = Run(state);
        Assert.Equal(12m, r.AdditionalInternalHold); Assert.Equal(48m, r.ObservedUncommittedAvailability); Retained(r, state);
    }

    [Fact] public void ProtectiveResourcesAndSeparateProtectiveMarginAreRetained()
    {
        var state = Internal(Commitment(InternalCommitmentKind.Protective, null, hold: 5m)); var r = Run(state);
        Assert.Equal(55m, r.ObservedUncommittedAvailability); Retained(r, state);
    }

    [Theory] [InlineData(false)] [InlineData(true)]
    public void UnknownInternalOrderRetainsEverythingEvenWhenExternalRowExists(bool missingRow)
    {
        var state = Internal(Commitment(InternalCommitmentKind.UnknownOrder));
        var s = Snapshot(); if (missingRow) s = s with { OpenOrders = [] };
        var r = Run(state, AccountReadResult.Success(s));
        Assert.False(r.HasUsableAvailability); Assert.Equal("unknown_internal_order", r.Code); Retained(r, state);
    }

    [Theory] [InlineData(InternalCommitmentKind.PendingOrder)] [InlineData(InternalCommitmentKind.FilledPosition)]
    public void MissingExternalRowsCannotReleaseCommitments(InternalCommitmentKind kind)
    {
        var state = Internal(kind == InternalCommitmentKind.PendingOrder ? Commitment() : Commitment(kind, "position-1", 4m, 25m));
        var s = Snapshot() with { Positions = [], OpenOrders = [] }; var r = Run(state, AccountReadResult.Success(s));
        Assert.False(r.HasUsableAvailability); Retained(r, state);
    }

    [Theory] [InlineData(AccountReadError.Timeout)] [InlineData(AccountReadError.AuthenticationFailed)]
    [InlineData(AccountReadError.RateLimited)] [InlineData(AccountReadError.Disconnected)] [InlineData(AccountReadError.InvalidResponse)]
    public void ApiFailureDoesNotFallbackOrRelease(AccountReadError error)
    {
        var state = Internal(Commitment()); var r = Run(state, AccountReadResult.Failure(error));
        Assert.False(r.HasUsableAvailability); Assert.Null(r.ObservedUncommittedAvailability); Retained(r, state);
    }

    [Fact] public void MissingResponseKeepsAllCommitments()
    {
        var state = Internal(Commitment());
        var r = AccountReconciliation.Reconcile(Binding, null, state, Now, Policy);
        Assert.False(r.HasUsableAvailability); Retained(r, state);
    }

    [Fact] public void UnknownAvailableSemanticsCannotBeUsedForReconciliation()
    {
        var state = Internal(Commitment()); var s = Snapshot();
        var r = Run(state, AccountReadResult.Success(s with { Balances = s.Balances with { AvailableSemantics = AvailableBalanceSemantics.Unknown } }));
        Assert.Equal("unknown_available_semantics", r.Code); Retained(r, state);
    }

    [Theory] [InlineData(false)] [InlineData(true)]
    public void InternalQuantityOrInstrumentMismatchHolds(bool instrument)
    {
        var c = Commitment(); c = instrument ? c with { InstrumentId = "other" } : c with { Quantity = 5m };
        var state = Internal(c); var r = Run(state);
        Assert.Equal("unresolved_order", r.Code); Retained(r, state);
    }

    [Theory] [InlineData(InternalCommitmentKind.PendingOrder)] [InlineData(InternalCommitmentKind.FilledPosition)]
    public void OpposingInternalSideCannotClaimExternalMarginCoverage(InternalCommitmentKind kind)
    {
        var c = kind == InternalCommitmentKind.PendingOrder ? Commitment() : Commitment(kind, "position-1", 4m, 25m);
        var state = Internal(c with { Side = PositionSide.Short }); var r = Run(state);
        Assert.False(r.HasUsableAvailability); Retained(r, state);
    }

    [Fact] public void LateInvalidCommitmentRejectsAtomicallyWithoutPublishingPartialAvailability()
    {
        var first = Commitment(externalId: null, hold: 7m);
        var bad = Commitment() with { Id = Guid.Parse("44444444-4444-4444-4444-444444444444"), Quantity = 5m };
        var state = Internal(first, bad); var original = state.Commitments;
        var r = Run(state);
        Assert.Equal("unresolved_order", r.Code); Assert.Null(r.AdditionalInternalHold);
        Assert.Null(r.ObservedUncommittedAvailability); Assert.Equal(original, state.Commitments); Retained(r, state);
    }

    [Fact] public void DuplicateInternalBackingOrNegativeResourcesCannotProduceAPlan()
    {
        var c = Commitment();
        Assert.Equal("invalid_commitment", Run(Internal(c, c)).Code);
        Assert.Equal("invalid_commitment", Run(Internal(c, c with { Id = Guid.Parse("44444444-4444-4444-4444-444444444444") })).Code);
        Assert.Equal("invalid_commitment", Run(Internal(c with { Resources = Resources() with { Logical = -1 } })).Code);
    }

    [Fact] public void ForeignOrIncompleteInternalStateCannotBeReconciled()
    {
        var state = Internal(Commitment());
        Assert.Equal("invalid_internal_state", Run(state with { Complete = false }).Code);
        Assert.Equal("invalid_internal_state", Run(state with { Binding = Binding with { ExternalAccountId = "foreign" } }).Code);
    }

    [Fact] public void ExactS3ResourcesAreRetainedWithoutProportionalRelease()
    {
        // Monetary scenario 1000 initial / 400 filled / 600 remaining is not a resource release formula.
        var filled = Commitment(InternalCommitmentKind.FilledPosition, "position-1", 4m, 25m) with { Resources = Resources(400) };
        var pending = Commitment() with { Id = Guid.Parse("44444444-4444-4444-4444-444444444444"), Resources = Resources(600) };
        var protection = Commitment(InternalCommitmentKind.Protective, null, hold: 0m) with { Id = Guid.Parse("55555555-5555-5555-5555-555555555555"), Resources = Resources(17) };
        var state = Internal(filled, pending, protection); var r = Run(state);
        Assert.True(r.HasUsableAvailability); Assert.Equal(Resources(1017), r.ResourcesRetained); Retained(r, state);
        var failure = Run(state, AccountReadResult.Failure(AccountReadError.Timeout));
        Assert.Equal(Resources(1017), failure.ResourcesRetained); Retained(failure, state);
    }

    [Fact] public void DuplicateSnapshotIsIdempotentAndDoesNotMutateInternalState()
    {
        var state = Internal(Commitment()); var read = AccountReadResult.Success(Snapshot());
        var first = Run(state); var replay = AccountReconciliation.Reconcile(Binding, read, state, Now, Policy, read.Snapshot);
        Assert.Equal("duplicate_retained", replay.Code); Assert.Equal(first.ObservedUncommittedAvailability, replay.ObservedUncommittedAvailability);
        Retained(replay, state);
    }

    [Theory] [InlineData(false)] [InlineData(true)]
    public void InsufficientOrUnrepresentableAvailabilityIsNotClamped(bool precision)
    {
        var state = Internal(Commitment(externalId: null, hold: precision ? 0.0000000000000000000000000001m : 61m));
        var s = Snapshot(); if (precision) s = s with { Balances = s.Balances with { AvailableBalance = decimal.MaxValue } };
        var r = Run(state, AccountReadResult.Success(s)); Assert.False(r.HasUsableAvailability); Retained(r, state);
    }
}
