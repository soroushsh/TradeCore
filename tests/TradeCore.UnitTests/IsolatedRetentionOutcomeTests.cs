using TradeCore.Infrastructure.Persistence.G02;

namespace TradeCore.UnitTests;

public sealed class IsolatedRetentionOutcomeTests
{
    [Theory]
    [InlineData(0)]
    [InlineData(7)]
    [InlineData(8)]
    [InlineData(999)]
    public async Task CallerCannotSelectPositiveOrUnboundedUncertaintyCategory(int reason)
    {
        await Assert.ThrowsAsync<ArgumentException>(()=>IsolatedRetentionOutcome.ObserveUncertaintyAsync(null!,null!,
            RetentionAttemptProtocolTests.Start(),Guid.NewGuid(),(RetentionUncertainty)reason));
    }
    [Fact]
    public async Task EmptyStableObservationCannotReachDatabaseBoundary()
        =>await Assert.ThrowsAsync<ArgumentException>(()=>IsolatedRetentionOutcome.ObserveUncertaintyAsync(null!,null!,
            RetentionAttemptProtocolTests.Start(),Guid.Empty,RetentionUncertainty.Restart));
    [Fact]
    public void UnknownAcknowledgementCannotClaimHistoricalApplicationOrCurrentResolution()
    {
        var result=new IsolatedRetentionOutcomeResult(false,null,null,false,false);
        Assert.Null(result.HistoricalApplicationResult);Assert.Null(result.CurrentDisposition);Assert.False(result.TransitionEligible);Assert.False(result.ObservationStoredThisCall);
    }
}
