using TradeCore.Application.Accounts;
using TradeCore.Exchange.Abstractions;
using static TradeCore.UnitTests.AccountObservationFixture;

namespace TradeCore.UnitTests;

public sealed class AccountProviderContractTests
{
    [Theory]
    [InlineData(0, true)] [InlineData(1, true)] [InlineData(2, false)] [InlineData(3, false)]
    [InlineData(4, false)] [InlineData(5, false)] [InlineData(6, false)] [InlineData(7, false)]
    [InlineData(8, false)] [InlineData(9, false)] [InlineData(10, false)]
    public async Task DeterministicMockScenariosConformToReadOnlyPort(int scenario, bool usable)
    {
        IReadOnlyAccountProvider provider = new DeterministicAccountProvider((MockAccountScenario)scenario);
        var a = await provider.ReadSnapshotAsync(Binding, default); var b = await provider.ReadSnapshotAsync(Binding, default);
        Assert.Equal(a.Error, b.Error);
        if (a.Snapshot is { } snapshot)
        {
            Assert.Equal(snapshot.Binding, b.Snapshot!.Binding); Assert.Equal(snapshot.Balances, b.Snapshot.Balances);
            Assert.Equal(snapshot.Positions.ToArray(), b.Snapshot.Positions.ToArray());
            Assert.Equal(snapshot.OpenOrders.ToArray(), b.Snapshot.OpenOrders.ToArray()); Assert.Equal(snapshot.Metadata, b.Snapshot.Metadata);
        }
        Assert.Equal(usable, AccountSnapshotValidator.Validate(Binding, a, Now, Policy).IsUsableObservation);
        var result = AccountReconciliation.Reconcile(Binding, a, Internal(Commitment()), Now, Policy);
        Assert.False(result.AuthorizesNewExposure); Assert.Equal(Internal(Commitment()).Commitments.ToArray(), result.RetainedCommitments.ToArray());
    }

    [Fact] public async Task MockRejectsForeignBindingAndHonorsCancellation()
    {
        IReadOnlyAccountProvider provider = new DeterministicAccountProvider(MockAccountScenario.Valid);
        var r = await provider.ReadSnapshotAsync(Binding with { ExternalAccountId = "foreign" }, default);
        Assert.Equal(AccountReadError.AuthenticationFailed, r.Error); Assert.Null(r.Snapshot);
        using var cts = new CancellationTokenSource(); cts.Cancel();
        await Assert.ThrowsAnyAsync<OperationCanceledException>(() => provider.ReadSnapshotAsync(Binding, cts.Token));
    }

    private sealed class AlternateFixtureProvider(AccountSnapshot snapshot) : IReadOnlyAccountProvider
    {
        public Task<AccountReadResult> ReadSnapshotAsync(AccountBinding binding, CancellationToken cancellationToken)
        {
            cancellationToken.ThrowIfCancellationRequested();
            return Task.FromResult(binding == snapshot.Binding ? AccountReadResult.Success(snapshot) : AccountReadResult.Failure(AccountReadError.AuthenticationFailed));
        }
    }

    [Fact] public void OriginalHundredDollarTwoPercentStopDistanceAndThreeToOneExampleIsPreserved()
    {
        // Existing hypothetical calculator; explicit entry/SL/TP fixture, no execution integration.
        var limits = new TradeCore.Application.Risk.RiskLimits(10m, 100m, 10m, 100m, 100m, 5, 10000m, 0m, 10000m,
            new(10m, 100m, 10m, 100m, 100m, 5, 10000m, 0m, 10000m));
        var request = new TradeCore.Application.Risk.RiskRequest(TradeCore.Application.Risk.TradeDirection.Long,
            TradeCore.Application.Risk.RiskMode.BalancePercent, 2m, null, 1m, null, 10m, 9m, 0m, 0m, 0m,
            TradeCore.Application.Risk.MarginMode.Isolated, new(),
            new(TradeCore.Application.Risk.ContractKind.LinearUsdt, 1m, .1m, .1m, .1m, null, false, true),
            limits, new(100m, 100m, 100m, 0m, 0m, 0, 0m));
        var calculator = new TradeCore.Application.Risk.RiskCalculator();
        var decision = calculator.Preview(request);
        Assert.True(decision.Accepted); Assert.Equal(2m, decision.RiskBudget); Assert.Equal(2m, decision.Quantity);
        const decimal takeProfit = 13m;
        Assert.Equal(3m, (takeProfit - request.EntryPrice) / (request.EntryPrice - request.StopPrice));
        Assert.Equal(6m, decision.Quantity * (takeProfit - request.EntryPrice));
        Assert.Equal(1m, calculator.Preview(request with { StopPrice = 8m }).Quantity);
        Assert.Equal(3m, calculator.Preview(request with { UserRisk = 3m }).Quantity);
    }

    [Fact] public async Task DifferentFutureProviderCanUseSameValidatorAndReconciliationWithoutFinancialCoreChanges()
    {
        var binding = Binding with { ExchangeId = "another-synthetic-venue", ExternalAccountId = "another-account" };
        var s = Snapshot() with { Binding = binding, Positions = [], OpenOrders = [] };
        IReadOnlyAccountProvider provider = new AlternateFixtureProvider(s);
        var read = await provider.ReadSnapshotAsync(binding, default);
        Assert.True(AccountSnapshotValidator.Validate(binding, read, Now, Policy).IsUsableObservation);
        var r = AccountReconciliation.Reconcile(binding, read, Internal() with { Binding = binding }, Now, Policy);
        Assert.True(r.HasUsableAvailability); Assert.False(r.AuthorizesNewExposure);
    }

}
