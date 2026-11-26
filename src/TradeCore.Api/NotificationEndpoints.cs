using System.Security.Claims;
using System.Text.Json;
using System.Text.Json.Serialization;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Localization;
using TradeCore.Domain;
using TradeCore.Infrastructure.Persistence;

namespace TradeCore.Api;
public sealed record NotificationPreferenceInput([property: JsonRequired] bool Enabled, Guid? Version);
public static class NotificationEndpoints
{
    public static void MapNotificationEndpoints(this WebApplication app)
    {
        var group=app.MapGroup("/api/v1/notifications").RequireAuthorization("AuthenticatedUser");
        group.MapGet("/", List);
        group.MapGet("/delivery-status", Status);
        group.MapGet("/preferences/in-app", GetPreference);
        group.MapPut("/preferences/in-app", SetPreference);
    }
    private static Guid Owner(ClaimsPrincipal p) => Guid.Parse(p.FindFirstValue(ClaimTypes.NameIdentifier)!);
    private static async Task<IResult> List(ClaimsPrincipal user, TradeCoreDbContext db, int? offset, int? limit, CancellationToken ct)
    {
        var start=offset ?? 0; var take=limit ?? 20; if (start<0 || take is <1 or >100) return Results.BadRequest();
        var owner=Owner(user); var rows=await db.Notifications.AsNoTracking().Where(x=>x.UserId==owner).OrderByDescending(x=>x.CreatedAtUtc).ThenBy(x=>x.Id).Skip(start).Take(take).ToListAsync(ct);
        return Results.Ok(rows.Select(x=>new { x.Id, x.Status, x.Content, x.Locale, x.Direction, actions=JsonSerializer.Deserialize<JsonElement>(x.ActionsJson), x.CreatedAtUtc }));
    }
    private static async Task<IResult> Status(ClaimsPrincipal user, TradeCoreDbContext db, IStringLocalizer<Messages> text, int? offset, int? limit, CancellationToken ct)
    {
        var start=offset ?? 0; var take=limit ?? 20; if (start<0 || take is <1 or >100) return Results.BadRequest();
        var owner=Owner(user); var rows=await db.NotificationDeliveries.AsNoTracking().Where(x=>x.UserId==owner).OrderByDescending(x=>x.CreatedAtUtc).ThenBy(x=>x.Id).Skip(start).Take(take).Select(x=>new { x.Id, x.Channel, x.Status, x.Attempts, x.ErrorCode, x.CreatedAtUtc }).ToListAsync(ct); return Results.Ok(rows.Select(x=>new { x.Id, x.Channel, x.Status, x.Attempts, error=x.ErrorCode is null ? null : new { code=x.ErrorCode, message=text["NotificationError_"+x.ErrorCode].Value }, x.CreatedAtUtc }));
    }
    private static async Task<IResult> GetPreference(ClaimsPrincipal user, TradeCoreDbContext db, CancellationToken ct)
    {
        var owner=Owner(user); var preference=await db.NotificationPreferences.AsNoTracking().SingleOrDefaultAsync(x=>x.UserId==owner && x.Channel=="in_app",ct);
        return Results.Ok(new { enabled=preference?.Enabled ?? true, version=preference is null ? (Guid?)null : preference.Version });
    }
    private static async Task<IResult> SetPreference(NotificationPreferenceInput input, ClaimsPrincipal user, TradeCoreDbContext db, IStringLocalizer<Messages> text, CancellationToken ct)
    {
        IResult Conflict() => Results.Json(new { error=text["NotificationPreferenceConflict"].Value },statusCode:409);
        var owner=Owner(user); var preference=await db.NotificationPreferences.SingleOrDefaultAsync(x=>x.UserId==owner && x.Channel=="in_app",ct);
        if (preference is null) { if (input.Version is not null) return Conflict(); preference=new NotificationPreference { UserId=owner, Channel="in_app" }; db.NotificationPreferences.Add(preference); }
        else if (input.Version is null || input.Version!=preference.Version) return Conflict();
        preference.Enabled=input.Enabled; preference.Version=Guid.NewGuid();
        try { await db.SaveChangesAsync(ct); } catch (DbUpdateConcurrencyException) { return Conflict(); } catch (DbUpdateException ex) when (ex.InnerException is Npgsql.PostgresException { SqlState: Npgsql.PostgresErrorCodes.UniqueViolation }) { return Conflict(); }
        return Results.Ok(new { preference.Enabled, preference.Version });
    }
}

