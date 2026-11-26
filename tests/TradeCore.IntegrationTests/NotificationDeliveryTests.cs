using Microsoft.Data.Sqlite;
using Microsoft.EntityFrameworkCore;
using TradeCore.Domain;
using TradeCore.Infrastructure.Messaging;
using TradeCore.Infrastructure.Persistence;
using TradeCore.Messaging;
namespace TradeCore.IntegrationTests;

public sealed class NotificationDeliveryTests
{
    private sealed class Clock : TimeProvider { public DateTimeOffset Now = new(2026,1,1,0,0,0,TimeSpan.Zero); public override DateTimeOffset GetUtcNow()=>Now; public void Advance(TimeSpan span)=>Now+=span; }
    private static async Task Enqueue(TradeCoreDbContext db, INotificationDispatcher queue, NotificationRequest request)
    {
        await using var tx=await db.Database.BeginTransactionAsync(); await queue.EnqueueAsync(request,default); await tx.CommitAsync();
    }
    private sealed class FailingChannel : INotificationChannel { public string Name=>"test_failure"; public Task DeliverAsync(Guid userId, Guid deliveryId, Guid lease, MessageResult message, CancellationToken cancellationToken) => throw new InvalidOperationException("test failure"); }
    [Fact]
    public async Task DurableDeliveryIsIdempotentIsolatedAndHonorsPreferences()
    {
        await using var connection=new SqliteConnection("Data Source=:memory:"); await connection.OpenAsync();
        var options=new DbContextOptionsBuilder<TradeCoreDbContext>().UseSqlite(connection).Options; await using var db=new TradeCoreDbContext(options); await db.Database.EnsureCreatedAsync();
        var alice=Guid.NewGuid(); var bob=Guid.NewGuid(); db.DomainUsers.AddRange(new User { Id=alice, CreatedAtUtc=DateTime.UtcNow },new User { Id=bob, CreatedAtUtc=DateTime.UtcNow }); await db.SaveChangesAsync();
        var clock=new Clock(); var channel=new InAppNotificationChannel(db,clock); INotificationChannel[] channels=[channel]; var queue=new NotificationDispatcher(db,channels,clock); var worker=new NotificationProcessor(db,channels,clock);
        var message=new MessageResult("Hello <tag>","en-US",TextDirection.LeftToRight,[]);
        await Assert.ThrowsAsync<InvalidOperationException>(()=>queue.EnqueueAsync(new NotificationRequest(alice,"in_app","no-tx",message),default));
        await using (var tx=await db.Database.BeginTransactionAsync()) {
            db.NotificationPreferences.Add(new NotificationPreference { UserId=alice,Channel="in_app",Enabled=false,Version=Guid.NewGuid() });
            await queue.EnqueueAsync(new NotificationRequest(alice,"in_app","rolled-back",message),default); await tx.RollbackAsync();
        }
        db.ChangeTracker.Clear(); Assert.Empty(await db.NotificationDeliveries.ToListAsync()); Assert.Empty(await db.NotificationPreferences.ToListAsync());
        var first=new NotificationRequest(alice,"in_app","key-1",message); await Enqueue(db,queue,first); await Enqueue(db,queue,first);
        await Assert.ThrowsAsync<InvalidOperationException>(()=>Enqueue(db,queue,first with { Message=message with { Content="different" } }));
        await Enqueue(db,queue,new NotificationRequest(bob,"in_app","key-1",message));
        Assert.Equal(2,await db.NotificationDeliveries.CountAsync());
        Assert.True(await worker.ProcessNextAsync(default)); Assert.True(await worker.ProcessNextAsync(default)); Assert.False(await worker.ProcessNextAsync(default));
        Assert.Equal(1,await db.Notifications.CountAsync(x=>x.UserId==alice)); Assert.Equal(1,await db.Notifications.CountAsync(x=>x.UserId==bob));
        Assert.All(await db.NotificationDeliveries.AsNoTracking().ToListAsync(),x=>Assert.Equal("Delivered",x.Status));
        await Enqueue(db,queue,first); Assert.Equal(2,await db.Notifications.CountAsync());
        db.NotificationPreferences.Add(new NotificationPreference { UserId=alice,Channel="in_app",Enabled=false,Version=Guid.NewGuid() }); await db.SaveChangesAsync();
        await Enqueue(db,queue,new NotificationRequest(alice,"in_app","suppressed",message)); Assert.True(await worker.ProcessNextAsync(default));
        Assert.Equal("Suppressed",(await db.NotificationDeliveries.AsNoTracking().SingleAsync(x=>x.IdempotencyKey=="suppressed")).Status); Assert.Equal(1,await db.Notifications.CountAsync(x=>x.UserId==alice));
    }
    [Fact]
    public async Task ExpiredLeaseIsReclaimedAndStaleWorkerCannotDeliver()
    {
        await using var connection=new SqliteConnection("Data Source=:memory:"); await connection.OpenAsync();
        var options=new DbContextOptionsBuilder<TradeCoreDbContext>().UseSqlite(connection).Options; await using var db=new TradeCoreDbContext(options); await db.Database.EnsureCreatedAsync();
        var owner=Guid.NewGuid(); db.DomainUsers.Add(new User { Id=owner,CreatedAtUtc=DateTime.UtcNow }); await db.SaveChangesAsync();
        var clock=new Clock(); var channel=new InAppNotificationChannel(db,clock); INotificationChannel[] channels=[channel]; var queue=new NotificationDispatcher(db,channels,clock); var worker=new NotificationProcessor(db,channels,clock);
        var message=new MessageResult("message","en-US",TextDirection.LeftToRight,[]); await Enqueue(db,queue,new NotificationRequest(owner,"in_app","lease",message));
        var job=await db.NotificationDeliveries.AsNoTracking().SingleAsync(); var staleLease=Guid.NewGuid();
        await db.NotificationDeliveries.Where(x=>x.Id==job.Id).ExecuteUpdateAsync(s=>s.SetProperty(x=>x.Status,"Processing").SetProperty(x=>x.Version,staleLease).SetProperty(x=>x.Attempts,1).SetProperty(x=>x.LeaseUntilUtc,clock.Now.UtcDateTime.AddSeconds(-1)));
        await channel.DeliverAsync(owner,job.Id,staleLease,message,default); Assert.Empty(await db.Notifications.ToListAsync());
        Assert.True(await worker.ProcessNextAsync(default)); Assert.Single(await db.Notifications.ToListAsync());
        await channel.DeliverAsync(owner,job.Id,staleLease,message,default); Assert.Single(await db.Notifications.ToListAsync());
        Assert.Equal("Delivered",(await db.NotificationDeliveries.AsNoTracking().SingleAsync()).Status);
    }
    [Fact]
    public async Task FailuresRetryWithBackoffAndEventuallyRemainFailed()
    {
        await using var connection=new SqliteConnection("Data Source=:memory:"); await connection.OpenAsync();
        var options=new DbContextOptionsBuilder<TradeCoreDbContext>().UseSqlite(connection).Options; await using var db=new TradeCoreDbContext(options); await db.Database.EnsureCreatedAsync();
        var owner=Guid.NewGuid(); db.DomainUsers.Add(new User { Id=owner,CreatedAtUtc=DateTime.UtcNow }); await db.SaveChangesAsync();
        var clock=new Clock(); INotificationChannel[] channels=[new FailingChannel()]; var queue=new NotificationDispatcher(db,channels,clock); var worker=new NotificationProcessor(db,channels,clock);
        await Enqueue(db,queue,new NotificationRequest(owner,"test_failure","retry",new MessageResult("message","en-US",TextDirection.LeftToRight,[])));
        for(var i=1;i<=5;i++) {
            Assert.True(await worker.ProcessNextAsync(default)); var delivery=await db.NotificationDeliveries.AsNoTracking().SingleAsync(); Assert.Equal(i,delivery.Attempts);
            Assert.Equal(i==5 ? "Failed" : "Retry",delivery.Status); Assert.Equal("delivery_failed",delivery.ErrorCode);
            if(i<5) { Assert.False(await worker.ProcessNextAsync(default)); clock.Advance(TimeSpan.FromMinutes(10)); }
        }
        Assert.False(await worker.ProcessNextAsync(default));
    }
}



