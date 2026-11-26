using System.IdentityModel.Tokens.Jwt;
using System.Security.Claims;
using System.Security.Cryptography;
using System.Text;
using Microsoft.AspNetCore.Identity;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Localization;
using Microsoft.IdentityModel.Tokens;
using TradeCore.Domain;
using TradeCore.Infrastructure.Persistence;

namespace TradeCore.Api;

public record Credentials(string? Email, string? Password);
public record PreferencesRequest(string? Language, string? TimeZone);
public record AccessResponse(string AccessToken, DateTime ExpiresAtUtc);

public static class IdentityEndpoints
{
    private const string CookieName = "tradecore_refresh";
    public static void MapIdentityEndpoints(this WebApplication app)
    {
        var auth = app.MapGroup("/api/v1/auth").RequireRateLimiting("authentication");
        auth.MapPost("/register", Register);
        auth.MapPost("/login", Login);
        auth.MapPost("/refresh", Refresh);
        auth.MapPost("/logout", Logout);
        var users = app.MapGroup("/api/v1/users").RequireAuthorization("AuthenticatedUser");
        users.MapGet("/me", GetMe);
        users.MapPut("/me/preferences", UpdatePreferences);
        users.MapGet("/{id:guid}", GetUser);
        app.MapGet("/api/v1/admin/status", () => Results.NoContent()).RequireAuthorization("Administrator");
    }
    private static IResult Error(IStringLocalizer<Messages> text, string key, int status) => Results.Json(new { error = text[key].Value }, statusCode: status);
    private static Guid? UserId(ClaimsPrincipal principal) => Guid.TryParse(principal.FindFirstValue(ClaimTypes.NameIdentifier), out var id) ? id : null;
    private static string Hash(string token) => Convert.ToHexString(SHA256.HashData(Encoding.UTF8.GetBytes(token)));
    private static (string Raw, RefreshToken Entity) NewRefresh(Guid userId)
    {
        var raw = Convert.ToBase64String(RandomNumberGenerator.GetBytes(32));
        return (raw, new RefreshToken { Id = Guid.NewGuid(), UserId = userId, TokenHash = Hash(raw), ExpiresAtUtc = DateTime.UtcNow.AddDays(7), Version = Guid.NewGuid() });
    }
    private static void SetCookie(HttpContext http, string token) => http.Response.Cookies.Append(CookieName, token, new CookieOptions { HttpOnly = true, Secure = true, SameSite = SameSiteMode.Strict, Path = "/api/v1/auth", Expires = DateTimeOffset.UtcNow.AddDays(7), IsEssential = true });
    private static AccessResponse Access(ApplicationUser user, IList<string> roles, IConfiguration config, Guid sessionId)
    {
        var key = config["Jwt:SigningKey"] ?? throw new InvalidOperationException("JWT signing configuration is missing.");
        var expires = DateTime.UtcNow.AddMinutes(15);
        var claims = new List<Claim> { new(JwtRegisteredClaimNames.Sub, user.Id.ToString()), new(JwtRegisteredClaimNames.Jti, Guid.NewGuid().ToString()), new("session_id", sessionId.ToString()) };
        claims.AddRange(roles.Select(role => new Claim(ClaimTypes.Role, role)));
        var jwt = new JwtSecurityToken(config["Jwt:Issuer"], config["Jwt:Audience"], claims, expires: expires, signingCredentials: new SigningCredentials(new SymmetricSecurityKey(Encoding.UTF8.GetBytes(key)), SecurityAlgorithms.HmacSha256));
        return new AccessResponse(new JwtSecurityTokenHandler().WriteToken(jwt), expires);
    }
    private static async Task<IResult> Register(Credentials request, UserManager<ApplicationUser> users, TradeCoreDbContext db, IStringLocalizer<Messages> text, CancellationToken ct)
    {
        if (string.IsNullOrWhiteSpace(request.Email) || request.Email.Length > 256 || string.IsNullOrEmpty(request.Password) || request.Password.Length > 256) return Error(text, "InvalidRegistration", 400);
        var user = new ApplicationUser { Id = Guid.NewGuid(), UserName = request.Email, Email = request.Email };
        await using var tx = await db.Database.BeginTransactionAsync(ct);
        db.DomainUsers.Add(new User { Id = user.Id, CreatedAtUtc = DateTime.UtcNow });
        db.UserPreferences.Add(new UserPreference { UserId = user.Id });
        await db.SaveChangesAsync(ct);
        var result = await users.CreateAsync(user, request.Password);
        if (!result.Succeeded) return Error(text, "InvalidRegistration", 400);
        result = await users.AddToRoleAsync(user, "User");
        if (!result.Succeeded) return Error(text, "InvalidRegistration", 400);
        await tx.CommitAsync(ct);
        return Results.NoContent();
    }
    private static async Task<IResult> Login(Credentials request, UserManager<ApplicationUser> users, TradeCoreDbContext db, HttpContext http, IConfiguration config, IStringLocalizer<Messages> text, CancellationToken ct)
    {
        var user = string.IsNullOrWhiteSpace(request.Email) ? null : await users.FindByEmailAsync(request.Email);
        if (user is null || !user.IsActive || await users.IsLockedOutAsync(user) || (string.IsNullOrEmpty(request.Password) || request.Password.Length > 256) || !await users.CheckPasswordAsync(user, request.Password))
        {
            if (user is not null && user.IsActive && !await users.IsLockedOutAsync(user)) await users.AccessFailedAsync(user);
            return Error(text, "InvalidCredentials", 401);
        }
        await users.ResetAccessFailedCountAsync(user);
        var token = NewRefresh(user.Id); db.RefreshTokens.Add(token.Entity); await db.SaveChangesAsync(ct); SetCookie(http, token.Raw);
        return Results.Ok(Access(user, await users.GetRolesAsync(user), config, token.Entity.Id));
    }
    private static async Task<IResult> Refresh(UserManager<ApplicationUser> users, TradeCoreDbContext db, HttpContext http, IConfiguration config, IStringLocalizer<Messages> text, CancellationToken ct)
    {
        if (!http.Request.Cookies.TryGetValue(CookieName, out var raw) || raw.Length > 128) return Error(text, "InvalidToken", 401);
        var hash = Hash(raw);
        var old = await db.RefreshTokens.SingleOrDefaultAsync(x => x.TokenHash == hash, ct);
        if (old is null || old.RevokedAtUtc is not null || old.ExpiresAtUtc <= DateTime.UtcNow) return Error(text, "InvalidToken", 401);
        var user = await users.FindByIdAsync(old.UserId.ToString());
        if (user is null || !user.IsActive || await users.IsLockedOutAsync(user)) return Error(text, "InvalidToken", 401);
        var next = NewRefresh(user.Id); old.RevokedAtUtc = DateTime.UtcNow; old.Version = Guid.NewGuid(); db.RefreshTokens.Add(next.Entity);
        try { await db.SaveChangesAsync(ct); } catch (DbUpdateConcurrencyException) { return Error(text, "InvalidToken", 401); }
        SetCookie(http, next.Raw); return Results.Ok(Access(user, await users.GetRolesAsync(user), config, next.Entity.Id));
    }
    private static async Task<IResult> Logout(TradeCoreDbContext db, HttpContext http, CancellationToken ct)
    {
        if (http.Request.Cookies.TryGetValue(CookieName, out var raw) && raw.Length <= 128)
        {
            var hash = Hash(raw); var token = await db.RefreshTokens.SingleOrDefaultAsync(x => x.TokenHash == hash, ct);
            if (token is not null && token.RevokedAtUtc is null) { token.RevokedAtUtc = DateTime.UtcNow; token.Version = Guid.NewGuid(); try { await db.SaveChangesAsync(ct); } catch (DbUpdateConcurrencyException) { } }
        }
        http.Response.Cookies.Delete(CookieName, new CookieOptions { Secure = true, HttpOnly = true, SameSite = SameSiteMode.Strict, Path = "/api/v1/auth" }); return Results.NoContent();
    }
    private static async Task<IResult> GetMe(ClaimsPrincipal principal, UserManager<ApplicationUser> users, TradeCoreDbContext db, CancellationToken ct)
    {
        var id = UserId(principal)!.Value; var user = await users.FindByIdAsync(id.ToString());
        var pref = await db.UserPreferences.AsNoTracking().SingleAsync(x => x.UserId == id, ct);
        return Results.Ok(new { id, email = user!.Email, isActive = user.IsActive, pref.Language, pref.TimeZone });
    }
    private static async Task<IResult> GetUser(Guid id, ClaimsPrincipal principal, UserManager<ApplicationUser> users, IStringLocalizer<Messages> text)
    {
        if (UserId(principal) != id) return Error(text, "NotFound", 404);
        var user = await users.FindByIdAsync(id.ToString());
        return user is null ? Error(text, "NotFound", 404) : Results.Ok(new { id = user.Id, email = user.Email, isActive = user.IsActive });
    }
    private static async Task<IResult> UpdatePreferences(PreferencesRequest request, ClaimsPrincipal principal, TradeCoreDbContext db, IStringLocalizer<Messages> text, CancellationToken ct)
    {
        if (request.Language is not ("en-US" or "fa-IR") || string.IsNullOrWhiteSpace(request.TimeZone) || request.TimeZone.Length > 100) return Error(text, "InvalidPreferences", 400);
        try { _ = TimeZoneInfo.FindSystemTimeZoneById(request.TimeZone); } catch (TimeZoneNotFoundException) { return Error(text, "InvalidPreferences", 400); } catch (InvalidTimeZoneException) { return Error(text, "InvalidPreferences", 400); }
        var id = UserId(principal)!.Value; var pref = await db.UserPreferences.SingleAsync(x => x.UserId == id, ct); pref.Language = request.Language; pref.TimeZone = request.TimeZone; await db.SaveChangesAsync(ct); return Results.NoContent();
    }
}




