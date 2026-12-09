using System.Security.Claims;
using System.Text;
using System.Threading.RateLimiting;
using Microsoft.AspNetCore.Authentication.JwtBearer;
using Microsoft.AspNetCore.Identity;
using Microsoft.EntityFrameworkCore;
using Microsoft.IdentityModel.Tokens;
using Microsoft.Extensions.Localization;
using TradeCore.Api;
using TradeCore.Application.Risk;
using FluentValidation;
using System.Text.Json.Serialization;
using TradeCore.Infrastructure.Persistence;

var builder = WebApplication.CreateBuilder(args);
builder.Services.AddOpenApi();
builder.Services.ConfigureHttpJsonOptions(options => { options.SerializerOptions.Encoder = System.Text.Encodings.Web.JavaScriptEncoder.Default; options.SerializerOptions.Converters.Add(new DecimalStringConverter()); options.SerializerOptions.Converters.Add(new JsonStringEnumConverter(allowIntegerValues: false)); });
builder.Services.AddScoped<IRiskCalculator, RiskCalculator>();
builder.Services.AddScoped<IValidator<RiskProfileInput>, RiskProfileInputValidator>();
builder.Services.AddTradeCoreMessaging(builder.Configuration);
builder.Services.AddLocalization();
builder.Services.Configure<RequestLocalizationOptions>(options => options.SetDefaultCulture("en-US").AddSupportedCultures("en-US", "fa-IR").AddSupportedUICultures("en-US", "fa-IR"));
var connectionString = builder.Configuration.GetConnectionString("DefaultConnection");
if (!string.IsNullOrWhiteSpace(connectionString))
{
    var runtimeGuard = new ApiRuntimeConnectionGuard(builder.Configuration["DatabaseRuntime:ExpectedDatabase"],
        builder.Configuration["DatabaseRuntime:ExpectedLogin"]);
    builder.Services.AddDbContext<TradeCoreDbContext>(options => options.UseNpgsql(connectionString).AddInterceptors(runtimeGuard));
}
builder.Services.AddIdentityCore<ApplicationUser>(options => {
    options.User.RequireUniqueEmail = true; options.Password.RequiredLength = 12;
    options.Lockout.AllowedForNewUsers = true; options.Lockout.MaxFailedAccessAttempts = 5; options.Lockout.DefaultLockoutTimeSpan = TimeSpan.FromMinutes(15);
}).AddRoles<IdentityRole<Guid>>().AddEntityFrameworkStores<TradeCoreDbContext>();
var signingKey = builder.Configuration["Jwt:SigningKey"];
var issuer = builder.Configuration["Jwt:Issuer"];
var audience = builder.Configuration["Jwt:Audience"];
if (string.IsNullOrWhiteSpace(signingKey) || Encoding.UTF8.GetByteCount(signingKey) < 32 || string.IsNullOrWhiteSpace(issuer) || string.IsNullOrWhiteSpace(audience))
    throw new InvalidOperationException("Configure Jwt:SigningKey (at least 32 UTF-8 bytes), Jwt:Issuer, and Jwt:Audience in secure configuration.");
builder.Services.AddAuthentication(JwtBearerDefaults.AuthenticationScheme).AddJwtBearer(options => {
    options.MapInboundClaims = true;
    options.TokenValidationParameters = new TokenValidationParameters { ValidateIssuer = true, ValidIssuer = issuer, ValidateAudience = true, ValidAudience = audience, ValidateIssuerSigningKey = true, IssuerSigningKey = new SymmetricSecurityKey(Encoding.UTF8.GetBytes(signingKey)), ValidateLifetime = true, ClockSkew = TimeSpan.Zero, ValidAlgorithms = [SecurityAlgorithms.HmacSha256] };
    options.Events = new JwtBearerEvents { OnTokenValidated = async context => {
        var id = context.Principal?.FindFirstValue(ClaimTypes.NameIdentifier);
        var manager = context.HttpContext.RequestServices.GetRequiredService<UserManager<ApplicationUser>>();
        var user = id is null ? null : await manager.FindByIdAsync(id);
        if (user is null || !user.IsActive || await manager.IsLockedOutAsync(user)) { context.Fail("Invalid session"); return; }
        var sessionClaim = context.Principal!.FindFirstValue("session_id");
        var db = context.HttpContext.RequestServices.GetRequiredService<TradeCoreDbContext>();
        if (!Guid.TryParse(sessionClaim, out var sessionId) || !await db.RefreshTokens.AnyAsync(x => x.Id == sessionId && x.UserId == user.Id && x.RevokedAtUtc == null && x.ExpiresAtUtc > DateTime.UtcNow)) { context.Fail("Invalid session"); return; }
        var identity = (ClaimsIdentity)context.Principal!.Identity!;
        foreach (var role in identity.FindAll(ClaimTypes.Role).ToArray()) identity.RemoveClaim(role);
        foreach (var role in await manager.GetRolesAsync(user)) identity.AddClaim(new Claim(ClaimTypes.Role, role));
    }, OnChallenge = async context => {
        context.HandleResponse(); context.Response.StatusCode = 401;
        var text = context.HttpContext.RequestServices.GetRequiredService<IStringLocalizer<Messages>>();
        await context.Response.WriteAsJsonAsync(new { error = text["InvalidToken"].Value });
    }, OnForbidden = async context => {
        context.Response.StatusCode = 403;
        var text = context.HttpContext.RequestServices.GetRequiredService<IStringLocalizer<Messages>>();
        await context.Response.WriteAsJsonAsync(new { error = text["Forbidden"].Value });
    } };
});
builder.Services.AddAuthorization(options => { options.AddPolicy("AuthenticatedUser", policy => policy.RequireAuthenticatedUser()); options.AddPolicy("Administrator", policy => policy.RequireRole("Admin")); });
builder.Services.AddRateLimiter(options => { options.RejectionStatusCode = 429; options.AddPolicy("authentication", context => RateLimitPartition.GetFixedWindowLimiter(context.Connection.RemoteIpAddress?.ToString() ?? "unknown", _ => new FixedWindowRateLimiterOptions { PermitLimit = 20, Window = TimeSpan.FromMinutes(1), QueueLimit = 0 })); });
builder.Services.AddHealthChecks().AddCheck<DatabaseHealthCheck>("database", tags: ["ready"]);
var app = builder.Build();
app.UseRequestLocalization();
app.UseStatusCodePages(async status => { if (status.HttpContext.Request.Path.StartsWithSegments("/api")) { var text = status.HttpContext.RequestServices.GetRequiredService<IStringLocalizer<Messages>>(); await status.HttpContext.Response.WriteAsJsonAsync(new { error = text["RequestFailed"].Value }); } });
if (app.Environment.IsDevelopment()) app.MapOpenApi();
app.Use(async (context, next) => { if (context.Request.Path.StartsWithSegments("/api/v1")) context.Response.Headers.CacheControl = "no-store"; await next(); });
app.UseRateLimiter(); app.UseAuthentication(); app.UseAuthorization();
app.MapHealthChecks("/health/live", new() { Predicate = _ => false });
app.MapHealthChecks("/health/ready");
app.MapIdentityEndpoints();
app.MapRiskEndpoints();
app.MapNotificationEndpoints();
app.Run();
public partial class Program;





