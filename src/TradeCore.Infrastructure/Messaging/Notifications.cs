using System.Security.Cryptography;
using System.Text;
using System.Text.Json;
using Microsoft.EntityFrameworkCore;
using TradeCore.Domain;
using TradeCore.Infrastructure.Persistence;
using TradeCore.Messaging;

namespace TradeCore.Infrastructure.Messaging;

public sealed class NotificationDispatcher(TradeCoreDbContext db, IEnumerable<INotificationChannel> channels, TimeProvider clock) : INotificationDispatcher
{
    public async Task EnqueueAsync(NotificationRequest request, CancellationToken cancellationToken)
    {
        if (db.Database.CurrentTransaction is null) throw new InvalidOperationException("outbox_transaction_required");
        if (request.UserId==Guid.Empty || string.IsNullOrWhiteSpace(request.IdempotencyKey) || request.IdempotencyKey.Length>128 || request.Channel is null || request.Channel.Length>32 || !channels.Any(c=>c.Name==request.Channel) || request.Message is null || request.Message.Content is null || request.Message.Content.Length>1000000 || request.Message.Locale is not ("en-US" or "fa-IR") || (request.Message.Locale == "en-US" && request.Message.Direction != TextDirection.LeftToRight) || (request.Message.Locale == "fa-IR" && request.Message.Direction != TextDirection.RightToLeft) || request.Message.Actions is null) throw new ArgumentException("Invalid notification request.");
        var json=JsonSerializer.Serialize(request.Message); var hash=Convert.ToHexString(SHA256.HashData(Encoding.UTF8.GetBytes(json)));
        var existing=await db.NotificationDeliveries.AsNoTracking().SingleOrDefaultAsync(x=>x.UserId==request.UserId && x.Channel==request.Channel && x.IdempotencyKey==request.IdempotencyKey,cancellationToken);
        if (existing is not null) { if (existing.PayloadHash!=hash) throw new InvalidOperationException("idempotency_conflict"); return; }
        var now=clock.GetUtcNow().UtcDateTime;
        var delivery=new NotificationDelivery { Id=Guid.NewGuid(), UserId=request.UserId, Channel=request.Channel, IdempotencyKey=request.IdempotencyKey, PayloadHash=hash, MessageJson=json, CreatedAtUtc=now, NextAttemptAtUtc=now, Version=Guid.NewGuid() };
        db.NotificationDeliveries.Add(delivery);
        try { await db.SaveChangesAsync(cancellationToken); }
        catch (DbUpdateException) {
            db.Entry(delivery).State=EntityState.Detached;
            existing=await db.NotificationDeliveries.AsNoTracking().SingleOrDefaultAsync(x=>x.UserId==request.UserId && x.Channel==request.Channel && x.IdempotencyKey==request.IdempotencyKey,cancellationToken);
            if (existing is null) throw;
            if (existing.PayloadHash!=hash) throw new InvalidOperationException("idempotency_conflict");
        }
    }
}

/// <summary>Writes plain-text notifications. Consumers must render Content as text, never trusted HTML.</summary>
public sealed class InAppNotificationChannel(TradeCoreDbContext db, TimeProvider clock) : INotificationChannel
{
    public string Name => "in_app";
    public async Task DeliverAsync(Guid userId, Guid deliveryId, Guid lease, MessageResult message, CancellationToken cancellationToken)
    {
        var now=clock.GetUtcNow().UtcDateTime;
        await using var transaction=await db.Database.BeginTransactionAsync(cancellationToken);
        var claimed=await db.NotificationDeliveries.Where(x=>x.Id==deliveryId && x.UserId==userId && x.Status=="Processing" && x.Version==lease && x.LeaseUntilUtc>now)
            .ExecuteUpdateAsync(s=>s.SetProperty(x=>x.Status,"Delivered").SetProperty(x=>x.ErrorCode,(string?)null).SetProperty(x=>x.LeaseUntilUtc,(DateTime?)null).SetProperty(x=>x.Version,Guid.NewGuid()),cancellationToken);
        if (claimed!=1) return;
        if (!await db.Notifications.AsNoTracking().AnyAsync(x=>x.Id==deliveryId && x.UserId==userId,cancellationToken)) {
            db.Notifications.Add(new Notification { Id=deliveryId, UserId=userId, Status="Unread", Content=message.Content, Locale=message.Locale, Direction=message.Direction.ToString(), ActionsJson=JsonSerializer.Serialize(message.Actions), CreatedAtUtc=now });
            await db.SaveChangesAsync(cancellationToken);
        }
        await transaction.CommitAsync(cancellationToken);
    }
}

/// <summary>Claims persistent jobs with a compare-and-swap lease. A channel must be idempotent by delivery ID.</summary>
public sealed class NotificationProcessor(TradeCoreDbContext db, IEnumerable<INotificationChannel> channels, TimeProvider clock)
{
    private const int MaxAttempts=5;
    public async Task<bool> ProcessNextAsync(CancellationToken cancellationToken)
    {
        var now=clock.GetUtcNow().UtcDateTime;
        var job=await db.NotificationDeliveries.AsNoTracking().Where(x=>((x.Status=="Pending" || x.Status=="Retry") && x.NextAttemptAtUtc<=now) || (x.Status=="Processing" && x.LeaseUntilUtc<=now)).OrderBy(x=>x.NextAttemptAtUtc).ThenBy(x=>x.Id).FirstOrDefaultAsync(cancellationToken);
        if (job is null) return false;
        if (job.Attempts>=MaxAttempts) {
            await db.NotificationDeliveries.Where(x=>x.Id==job.Id && x.Version==job.Version).ExecuteUpdateAsync(s=>s.SetProperty(x=>x.Status,"Failed").SetProperty(x=>x.ErrorCode,"attempt_limit").SetProperty(x=>x.LeaseUntilUtc,(DateTime?)null).SetProperty(x=>x.Version,Guid.NewGuid()),cancellationToken); return true;
        }
        var lease=Guid.NewGuid(); var expiry=now.AddMinutes(2);
        var claimed=await db.NotificationDeliveries.Where(x=>x.Id==job.Id && x.Version==job.Version).ExecuteUpdateAsync(s=>s.SetProperty(x=>x.Status,"Processing").SetProperty(x=>x.Attempts,job.Attempts+1).SetProperty(x=>x.LeaseUntilUtc,expiry).SetProperty(x=>x.Version,lease),cancellationToken);
        if (claimed!=1) return true;
        try {
            var enabled=await db.NotificationPreferences.AsNoTracking().Where(x=>x.UserId==job.UserId && x.Channel==job.Channel).Select(x=>(bool?)x.Enabled).SingleOrDefaultAsync(cancellationToken) ?? true;
            if (!enabled) { await Finish(job.Id,lease,"Suppressed",null,now,cancellationToken); return true; }
            var channel=channels.SingleOrDefault(x=>x.Name==job.Channel);
            if (channel is null) { await Finish(job.Id,lease,"Failed","channel_unavailable",now,cancellationToken); return true; }
            var message=JsonSerializer.Deserialize<MessageResult>(job.MessageJson) ?? throw new InvalidOperationException("invalid_message");
            await channel.DeliverAsync(job.UserId,job.Id,lease,message,cancellationToken);
            await Finish(job.Id,lease,"Delivered",null,now,cancellationToken);
        } catch (OperationCanceledException) when (cancellationToken.IsCancellationRequested) { throw; }
        catch (Exception) {
            var attempts=job.Attempts+1; var next=now.AddSeconds(15*(1 << Math.Min(attempts-1,4)));
            await Finish(job.Id,lease,attempts>=MaxAttempts ? "Failed" : "Retry","delivery_failed",next,cancellationToken);
        }
        return true;
    }
    private Task<int> Finish(Guid id, Guid lease, string status, string? error, DateTime next, CancellationToken cancellationToken) => db.NotificationDeliveries.Where(x=>x.Id==id && x.Status=="Processing" && x.Version==lease).ExecuteUpdateAsync(s=>s.SetProperty(x=>x.Status,status).SetProperty(x=>x.ErrorCode,error).SetProperty(x=>x.NextAttemptAtUtc,next).SetProperty(x=>x.LeaseUntilUtc,(DateTime?)null).SetProperty(x=>x.Version,Guid.NewGuid()),cancellationToken);
}



