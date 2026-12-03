using System.Collections.Immutable;
using TradeCore.Application.Accounts;
using TradeCore.Application.FinancialArithmetic;
using TradeCore.Application.FinancialArithmetic.Reservations;
using TradeCore.Exchange.Abstractions;

namespace TradeCore.UnitTests;

internal static class AccountObservationFixture
{
    internal static readonly DateTimeOffset Now = new(2026, 12, 3, 10, 0, 0, TimeSpan.Zero);
    internal static readonly AccountSnapshotPolicy Policy = new(TimeSpan.FromSeconds(30), TimeSpan.FromSeconds(2), 128);
    internal static readonly AccountBinding Binding = new(new(
        Guid.Parse("11111111-1111-1111-1111-111111111111"), Guid.Parse("22222222-2222-2222-2222-222222222222")),
        "synthetic-venue", "synthetic-account", "USDT");
    internal static AccountSnapshot Snapshot() => new(Binding,
        // Available intentionally differs from equity minus used margin: no invented venue equation.
        new(100m, 102m, 60m, 25m, 3m, 2m,
            AvailableBalanceSemantics.ExcludesPositionAndOpenOrderMargin, "synthetic-semantics-v1"),
        [new("position-1", "synthetic-linear-1", PositionSide.Long, 4m, 10m, 10.5m, null, 25m, 3m, 2m, MarginMode.Cross)],
        [new("order-1", "synthetic-linear-1", PositionSide.Long, ObservedOrderStatus.PartiallyFilled,
            10m, 4m, 6m, 15m, "position-1")],
        new("observation-7", Now.AddSeconds(-1), Now, AccountDataCompleteness.Complete, 7, "stream-1", "version-7"));
    internal static ReservationAmounts Resources(int n = 1) => new(new MoneyUnits(n * 100), new MoneyUnits(n * 200), n * 300, n * 400);
    internal static InternalAccountCommitment Commitment(InternalCommitmentKind kind = InternalCommitmentKind.PendingOrder,
        string? externalId = "order-1", decimal quantity = 6m, decimal hold = 15m) =>
        new(Guid.Parse("33333333-3333-3333-3333-333333333333"), kind, "synthetic-linear-1", PositionSide.Long, externalId, quantity, hold, Resources());
    internal static InternalAccountCommitments Internal(params InternalAccountCommitment[] items) => new(Binding, 1, true, [.. items]);
}

internal enum MockAccountScenario
{
    Valid, Isolated, MissingBalance, Stale, Partial, UnknownOrder, InconsistentPositionOrder,
    Timeout, AuthenticationFailure, RateLimited, Disconnected
}

/// <summary>TEST ONLY: fixed synthetic facts, no clock, IO, credentials, matching or execution state.</summary>
internal sealed class DeterministicAccountProvider(MockAccountScenario scenario) : IReadOnlyAccountProvider
{
    public Task<AccountReadResult> ReadSnapshotAsync(AccountBinding binding, CancellationToken cancellationToken)
    {
        cancellationToken.ThrowIfCancellationRequested();
        if (binding != AccountObservationFixture.Binding)
            return Task.FromResult(AccountReadResult.Failure(AccountReadError.AuthenticationFailed));
        var s = AccountObservationFixture.Snapshot();
        var result = scenario switch
        {
            MockAccountScenario.Valid => AccountReadResult.Success(s),
            MockAccountScenario.Isolated => AccountReadResult.Success(s with { Positions = [s.Positions[0] with { MarginMode = MarginMode.Isolated }] }),
            MockAccountScenario.MissingBalance => AccountReadResult.Success(s with { Balances = s.Balances with { WalletBalance = null } }),
            MockAccountScenario.Stale => AccountReadResult.Success(s with { Metadata = s.Metadata with { ExchangeTime = AccountObservationFixture.Now.AddMinutes(-1) } }),
            MockAccountScenario.Partial => AccountReadResult.Success(s with { Metadata = s.Metadata with { Completeness = AccountDataCompleteness.Balances } }),
            MockAccountScenario.UnknownOrder => AccountReadResult.Success(s with { OpenOrders = [s.OpenOrders[0] with { Status = ObservedOrderStatus.Unknown }] }),
            MockAccountScenario.InconsistentPositionOrder => AccountReadResult.Success(s with { Positions = [] }),
            MockAccountScenario.Timeout => AccountReadResult.Failure(AccountReadError.Timeout),
            MockAccountScenario.AuthenticationFailure => AccountReadResult.Failure(AccountReadError.AuthenticationFailed),
            MockAccountScenario.RateLimited => AccountReadResult.Failure(AccountReadError.RateLimited),
            MockAccountScenario.Disconnected => AccountReadResult.Failure(AccountReadError.Disconnected),
            _ => AccountReadResult.Failure(AccountReadError.InvalidResponse)
        };
        return Task.FromResult(result);
    }
}
