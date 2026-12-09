using System.Reflection;
using TradeCore.Infrastructure.Persistence.G02;

namespace TradeCore.UnitTests;

public sealed class IsolatedRetentionAttemptTests
{
    [Fact]
    public async Task MissingVerifiedConnectionCannotChargeOrConstructInvocation()
        =>await Assert.ThrowsAsync<ArgumentNullException>(()=>IsolatedRetentionAttempt.ChargeAsync(null!,RetentionAttemptProtocolTests.Start()));

    [Fact]
    public async Task MissingLiveInvocationCannotBecomeWholeRollbackProof()
        =>await Assert.ThrowsAsync<ArgumentNullException>(()=>IsolatedRetentionOutcome.ObserveWholeRollbackAsync(null!,null!,null!,Guid.NewGuid()));

    [Fact]
    public void StoredOriginalDataHasNoAccessibleOneUseConstructorOrRestoreFactory()
    {
        var type=typeof(IsolatedRetentionAttempt.OneUsePermit);
        Assert.All(type.GetConstructors(BindingFlags.Instance|BindingFlags.Public|BindingFlags.NonPublic),x=>Assert.True(x.IsPrivate));
        Assert.All(type.GetMethods(BindingFlags.Static|BindingFlags.Public|BindingFlags.NonPublic).Where(x=>x.ReturnType==type),x=>Assert.True(x.IsPrivate));
    }
}
