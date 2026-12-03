using System.Collections.Immutable;
using TradeCore.Application.Accounts;
using TradeCore.Exchange.Abstractions;
using static TradeCore.UnitTests.AccountObservationFixture;

namespace TradeCore.UnitTests;

public sealed class AccountSnapshotValidationTests
{
    private static SnapshotValidation Check(AccountSnapshot s, AccountSnapshot? previous = null) =>
        AccountSnapshotValidator.Validate(Binding, AccountReadResult.Success(s), Now, Policy, previous);

    [Fact] public void CompleteExternalValuesArePreservedWithoutInventedBalanceEquation()
    {
        var s = Snapshot();
        Assert.NotEqual(s.Balances.TotalEquity - s.Balances.UsedMargin, s.Balances.AvailableBalance);
        Assert.Equal(SnapshotValidationStatus.Valid, Check(s).Status);
        Assert.False(Check(s).AuthorizesNewExposure);
        Assert.Null(s.Positions[0].LiquidationPrice); // Optional source field stays unavailable.
    }

    [Theory]
    [InlineData("wallet")] [InlineData("equity")] [InlineData("available")]
    [InlineData("used")] [InlineData("maintenance")] [InlineData("pnl")]
    public void MissingBalanceNeverBecomesZero(string field)
    {
        var s = Snapshot(); var b = s.Balances;
        b = field switch
        {
            "wallet" => b with { WalletBalance = null }, "equity" => b with { TotalEquity = null },
            "available" => b with { AvailableBalance = null }, "used" => b with { UsedMargin = null },
            "maintenance" => b with { MaintenanceMargin = null }, _ => b with { UnrealizedPnl = null }
        };
        Assert.Equal("missing_balance", Check(s with { Balances = b }).Code);
    }

    [Theory]
    [InlineData("user")] [InlineData("account")] [InlineData("venue")] [InlineData("external")] [InlineData("asset")]
    public void ForeignBindingsAreRejected(string field)
    {
        var s = Snapshot(); var b = s.Binding;
        b = field switch
        {
            "user" => b with { Owner = b.Owner with { UserId = Guid.Parse("aaaaaaaa-aaaa-aaaa-aaaa-aaaaaaaaaaaa") } },
            "account" => b with { Owner = b.Owner with { AccountId = Guid.Parse("aaaaaaaa-aaaa-aaaa-aaaa-aaaaaaaaaaaa") } },
            "venue" => b with { ExchangeId = "other" }, "external" => b with { ExternalAccountId = "other" },
            _ => b with { SettlementAsset = "other" }
        };
        Assert.Equal("account_identity", Check(s with { Binding = b }).Code);
    }

    [Theory] [InlineData(false)] [InlineData(true)]
    public void BothSourceAndReceiptFreshnessAreRequired(bool oldReceipt)
    {
        var s = Snapshot();
        var m = s.Metadata with { ExchangeTime = Now.AddMinutes(-1), ReceivedAt = oldReceipt ? Now.AddMinutes(-1) : Now };
        Assert.Equal("stale", Check(s with { Metadata = m }).Code);
    }

    [Theory] [InlineData(false)] [InlineData(true)]
    public void FutureSourceOrReceiptOutsideSkewIsRejected(bool receipt)
    {
        var s = Snapshot(); var m = s.Metadata;
        m = receipt ? m with { ReceivedAt = Now.AddSeconds(3) } : m with { ExchangeTime = Now.AddSeconds(3) };
        Assert.Equal("invalid_chronology", Check(s with { Metadata = m }).Code);
    }

    [Fact] public void FreshnessAndSkewInclusiveBoundariesAreExplicit()
    {
        var s = Snapshot();
        Assert.True(Check(s with { Metadata = s.Metadata with { ExchangeTime = Now - Policy.MaximumAge } }).IsUsableObservation);
        Assert.True(Check(s with { Metadata = s.Metadata with { ExchangeTime = Now + Policy.MaximumClockSkew } }).IsUsableObservation);
        Assert.Equal("missing_exchange_time", Check(s with { Metadata = s.Metadata with { ExchangeTime = null } }).Code);
    }

    [Theory]
    [InlineData(AccountDataCompleteness.None)] [InlineData(AccountDataCompleteness.Balances)]
    [InlineData(AccountDataCompleteness.Complete & ~AccountDataCompleteness.PaginationComplete)]
    [InlineData(AccountDataCompleteness.Complete & ~AccountDataCompleteness.Coherent)]
    public void PartialPaginationAndIncoherentResponsesAreRejected(AccountDataCompleteness completeness)
    {
        var s = Snapshot();
        Assert.Equal("incomplete", Check(s with { Metadata = s.Metadata with { Completeness = completeness } }).Code);
    }

    [Theory] [InlineData("available")] [InlineData("used")] [InlineData("maintenance")]
    public void ContradictoryNegativeMarginFieldsAreRejected(string field)
    {
        var s = Snapshot(); var b = s.Balances;
        b = field switch { "available" => b with { AvailableBalance = -1m }, "used" => b with { UsedMargin = -1m }, _ => b with { MaintenanceMargin = -1m } };
        Assert.Equal("contradictory_balance", Check(s with { Balances = b }).Code);
    }

    [Theory] [InlineData(MarginMode.Cross)] [InlineData(MarginMode.Isolated)]
    public void MarginModesRemainIndependentAndUnmodified(MarginMode mode)
    {
        var s = Snapshot(); s = s with { Positions = [s.Positions[0] with { MarginMode = mode }] };
        Assert.True(Check(s).IsUsableObservation); Assert.Equal(mode, s.Positions[0].MarginMode);
    }

    [Theory] [InlineData("quantity")] [InlineData("mark")] [InlineData("margin")] [InlineData("mode")]
    public void IncompletePositionsAreRejected(string field)
    {
        var s = Snapshot(); var p = s.Positions[0];
        p = field switch { "quantity" => p with { Quantity = null }, "mark" => p with { MarkPrice = null }, "margin" => p with { InitialMargin = null }, _ => p with { MarginMode = MarginMode.Unknown } };
        Assert.Equal("invalid_position", Check(s with { Positions = [p] }).Code);
    }

    [Theory] [InlineData("unknown")] [InlineData("missing")] [InlineData("sum")] [InlineData("status")] [InlineData("position")]
    public void InvalidOpenOrdersAndRelationshipsAreRejected(string field)
    {
        var s = Snapshot(); var o = s.OpenOrders[0];
        o = field switch { "unknown" => o with { Status = ObservedOrderStatus.Unknown }, "missing" => o with { RemainingQuantity = null },
            "sum" => o with { RemainingQuantity = 7m }, "status" => o with { Status = ObservedOrderStatus.Open },
            _ => o with { ExternalPositionId = "missing-position" } };
        Assert.False(Check(s with { OpenOrders = [o] }).IsUsableObservation);
    }

    [Fact] public void DuplicatePositionAndOrderIdentitiesAreRejected()
    {
        var s = Snapshot();
        Assert.Equal("invalid_position", Check(s with { Positions = [s.Positions[0], s.Positions[0]] }).Code);
        Assert.Equal("invalid_order", Check(s with { OpenOrders = [s.OpenOrders[0], s.OpenOrders[0]] }).Code);
    }

    [Fact] public void DuplicateDoesNotRenewExchangeFreshnessOrGrantAuthority()
    {
        var before = Snapshot(); var next = before with { Metadata = before.Metadata with { ReceivedAt = Now.AddSeconds(1) } };
        var result = AccountSnapshotValidator.Validate(Binding, AccountReadResult.Success(next), Now.AddSeconds(1), Policy, before);
        Assert.Equal(SnapshotValidationStatus.Duplicate, result.Status); Assert.False(result.AuthorizesNewExposure);
        Assert.Equal("stale", AccountSnapshotValidator.Validate(Binding, AccountReadResult.Success(next), Now.AddMinutes(1), Policy, before).Code);
    }

    [Fact] public void ConflictingSameIdentityPayloadIsRejected()
    {
        var s = Snapshot();
        Assert.Equal("conflicting_duplicate", Check(s with { Balances = s.Balances with { TotalEquity = 103m } }, s).Code);
    }

    [Theory] [InlineData("regression")] [InlineData("reset")] [InlineData("missing")] [InlineData("negative")] [InlineData("missing_epoch")]
    public void SequenceFailuresCannotRenewTrust(string kind)
    {
        var s = Snapshot(); var m = s.Metadata with { ObservationId = "next", SourceVersion = "next" };
        m = kind switch { "regression" => m with { Sequence = 6 }, "reset" => m with { SequenceEpoch = "new-stream" },
            "missing" => m with { Sequence = null, SequenceEpoch = null }, "negative" => m with { Sequence = -1 }, _ => m with { SequenceEpoch = null } };
        Assert.False(Check(s with { Metadata = m }, s).IsUsableObservation);
    }

    [Fact] public void IncreasingSequenceAndOptionalAbsentSequenceAreSupported()
    {
        var s = Snapshot();
        Assert.True(Check(s with { Metadata = s.Metadata with { ObservationId = "next", SourceVersion = "next", Sequence = 8 } }, s).IsUsableObservation);
        Assert.True(Check(s with { Metadata = s.Metadata with { Sequence = null, SequenceEpoch = null, SourceVersion = null } }).IsUsableObservation);
    }

    [Fact] public void OlderSourceCannotReplaceNewerSnapshot()
    {
        var s = Snapshot();
        Assert.Equal("regressed_time", Check(s with { Metadata = s.Metadata with { ExchangeTime = Now.AddSeconds(-2) } }, s).Code);
    }

    [Fact] public void MalformedResponsesPoliciesAndCollectionBoundsFailClosed()
    {
        var s = Snapshot();
        Assert.False(AccountSnapshotValidator.Validate(Binding, null, Now, Policy).IsUsableObservation);
        Assert.False(Check(s with { Positions = default }).IsUsableObservation);
        Assert.False(Check(s with { OpenOrders = default }).IsUsableObservation);
        Assert.False(AccountSnapshotValidator.Validate(Binding, AccountReadResult.Success(s), Now, Policy with { MaximumAge = TimeSpan.Zero }).IsUsableObservation);
        Assert.False(AccountSnapshotValidator.Validate(Binding, AccountReadResult.Success(s with { Positions = [s.Positions[0], s.Positions[0]] }), Now, Policy with { MaximumRecords = 1 }).IsUsableObservation);
        Assert.Equal("contradictory_response", AccountSnapshotValidator.Validate(Binding, new(s, AccountReadError.Timeout), Now, Policy).Code);
    }

    [Fact] public void InvalidPreviousSnapshotIsNeverTrusted()
    {
        var s = Snapshot();
        Assert.Equal("invalid_previous", Check(s, s with { Binding = Binding with { ExternalAccountId = "foreign" } }).Code);
    }
}
