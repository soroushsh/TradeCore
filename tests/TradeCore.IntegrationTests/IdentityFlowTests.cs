using System.IdentityModel.Tokens.Jwt;
using System.Net;
using System.Net.Http.Headers;
using System.Net.Http.Json;
using System.Security.Claims;
using System.Text;
using Microsoft.AspNetCore.Hosting;
using Microsoft.AspNetCore.Identity;
using Microsoft.AspNetCore.Mvc.Testing;
using Microsoft.AspNetCore.TestHost;
using Microsoft.Data.Sqlite;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Infrastructure;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.DependencyInjection.Extensions;
using Microsoft.Extensions.Logging;
using Microsoft.IdentityModel.Tokens;
using TradeCore.Infrastructure.Persistence;

namespace TradeCore.IntegrationTests;

public class IdentityFlowTests
{
    [Fact]
    public async Task RegistrationLoginRotationAuthorizationLocalizationAndExpiry()
    {
        const string key = "test-only-signing-key-0123456789-abcdefgh";
        Environment.SetEnvironmentVariable("Jwt__SigningKey", key);
        Environment.SetEnvironmentVariable("Jwt__Issuer", "test");
        Environment.SetEnvironmentVariable("Jwt__Audience", "test");
        Environment.SetEnvironmentVariable("Messaging__WorkerEnabled", "false");
        Environment.SetEnvironmentVariable("Risk__System__MaxLeverage", "50");
        Environment.SetEnvironmentVariable("Risk__System__MaxRiskUsdt", "1000");
        Environment.SetEnvironmentVariable("Risk__System__MaxRiskPercent", "10");
        Environment.SetEnvironmentVariable("Risk__System__MaxDailyLoss", "2000");
        Environment.SetEnvironmentVariable("Risk__System__MaxOpenRisk", "4000");
        Environment.SetEnvironmentVariable("Risk__System__MaxPositions", "10");
        Environment.SetEnvironmentVariable("Risk__System__MaxExposure", "200000");
        Environment.SetEnvironmentVariable("Risk__System__MinAvailableMargin", "0");
        Environment.SetEnvironmentVariable("Risk__System__MaxPositionNotional", "200000");
        await using var connection = new SqliteConnection("Data Source=:memory:");
        await connection.OpenAsync();
        await using var factory = new WebApplicationFactory<Program>().WithWebHostBuilder(builder => {
            builder.UseEnvironment("Development");
            // In-memory API tests must not require permission to write Windows Event Log.
            builder.ConfigureLogging(logging => logging.ClearProviders().AddConsole());
            builder.ConfigureAppConfiguration((_, cfg) => cfg.AddInMemoryCollection(new Dictionary<string, string?> { ["Jwt:SigningKey"] = key, ["Jwt:Issuer"] = "test", ["Jwt:Audience"] = "test" }));
            builder.ConfigureTestServices(services => {
                services.RemoveAll<DbContextOptions<TradeCoreDbContext>>();
                services.RemoveAll<IDbContextOptionsConfiguration<TradeCoreDbContext>>();
                services.AddDbContext<TradeCoreDbContext>(options => options.UseSqlite(connection));
            });
        });
        using (var scope = factory.Services.CreateScope()) await scope.ServiceProvider.GetRequiredService<TradeCoreDbContext>().Database.EnsureCreatedAsync();
        using var client = factory.CreateClient(new WebApplicationFactoryClientOptions { BaseAddress = new Uri("https://localhost"), HandleCookies = false });
        var password = "ValidPassphrase1!";
        async Task Register(string email) { var response = await client.PostAsJsonAsync("/api/v1/auth/register", new { email, password }); Assert.Equal(HttpStatusCode.NoContent, response.StatusCode); }
        var weak = await client.PostAsJsonAsync("/api/v1/auth/register", new { email = "weak@example.test", password = "short" }); Assert.Equal(HttpStatusCode.BadRequest, weak.StatusCode);
        await Register("alice@example.test"); await Register("bob@example.test");
        var wrong = await client.PostAsJsonAsync("/api/v1/auth/login", new { email = "alice@example.test", password = "incorrect" });
        Assert.Equal(HttpStatusCode.Unauthorized, wrong.StatusCode); Assert.Contains("Invalid credentials", await wrong.Content.ReadAsStringAsync());
        using var persianRequest = new HttpRequestMessage(HttpMethod.Post, "/api/v1/auth/login") { Content = JsonContent.Create(new { email = "unknown@example.test", password }) };
        persianRequest.Headers.AcceptLanguage.ParseAdd("fa-IR");
        var persian = await client.SendAsync(persianRequest); using (var body=System.Text.Json.JsonDocument.Parse(await persian.Content.ReadAsStringAsync())) Assert.Contains("گذرواژه", body.RootElement.GetProperty("error").GetString());
        var login = await client.PostAsJsonAsync("/api/v1/auth/login", new { email = "alice@example.test", password }); Assert.Equal(HttpStatusCode.OK, login.StatusCode);
        var cookieHeader = login.Headers.GetValues("Set-Cookie").Single();
        Assert.True(cookieHeader.Contains("httponly", StringComparison.OrdinalIgnoreCase));
        Assert.True(cookieHeader.Contains("secure", StringComparison.OrdinalIgnoreCase));
        Assert.True(cookieHeader.Contains("samesite=strict", StringComparison.OrdinalIgnoreCase));
        Assert.True(cookieHeader.Contains("path=/api/v1/auth", StringComparison.OrdinalIgnoreCase));
        Assert.True(login.Headers.CacheControl?.NoStore);
        var firstCookie = cookieHeader.Split(';')[0];
        var access = (await login.Content.ReadFromJsonAsync<TokenResponse>())!.AccessToken;
        client.DefaultRequestHeaders.Authorization = new AuthenticationHeaderValue("Bearer", access);
        var me = await client.GetFromJsonAsync<Profile>("/api/v1/users/me"); Assert.NotNull(me);
        Assert.Equal(HttpStatusCode.Forbidden, (await client.GetAsync("/api/v1/admin/status")).StatusCode);
        Guid bobId;
        using (var scope = factory.Services.CreateScope()) { var manager = scope.ServiceProvider.GetRequiredService<UserManager<ApplicationUser>>(); bobId = (await manager.FindByEmailAsync("bob@example.test"))!.Id; }
        Assert.Equal(HttpStatusCode.NotFound, (await client.GetAsync($"/api/v1/users/{bobId}")).StatusCode);
        var limits = new { maxRiskPercent="5", maxRiskUsdt="500", maxLeverage="20", maxDailyLoss="1000", maxOpenRisk="2000", maxPositions=5, maxExposure="100000", minAvailableMargin="0", maxPositionNotional="100000" };
        var profileResponse = await client.PostAsJsonAsync("/api/v1/risk/profiles", new { name="Personal", mode="BalancePercent", risk="1", leverage="10", limits });
        Assert.Equal(HttpStatusCode.Created, profileResponse.StatusCode);
        using var profileJson = System.Text.Json.JsonDocument.Parse(await profileResponse.Content.ReadAsStringAsync());
        var profileId = profileJson.RootElement.GetProperty("id").GetGuid();
        var version = profileJson.RootElement.GetProperty("version").GetGuid();
        var update = new { name="Personal", mode="BalancePercent", risk="1", leverage="10", limits, version };
        Assert.Equal(HttpStatusCode.OK, (await client.PutAsJsonAsync($"/api/v1/risk/profiles/{profileId}", update)).StatusCode);
        Assert.Equal(HttpStatusCode.Conflict, (await client.PutAsJsonAsync($"/api/v1/risk/profiles/{profileId}", update)).StatusCode);
        using var bobClient = factory.CreateClient(new WebApplicationFactoryClientOptions { BaseAddress = new Uri("https://localhost"), HandleCookies = false });
        var bobLogin = await bobClient.PostAsJsonAsync("/api/v1/auth/login", new { email="bob@example.test", password });
        bobClient.DefaultRequestHeaders.Authorization = new AuthenticationHeaderValue("Bearer", (await bobLogin.Content.ReadFromJsonAsync<TokenResponse>())!.AccessToken);
        Assert.Equal(HttpStatusCode.NotFound, (await bobClient.GetAsync($"/api/v1/risk/profiles/{profileId}")).StatusCode);
        var preview = new { riskProfileId=profileId, direction="Long", entryPrice="100", stopPrice="90", entryFeeRate="0", exitFeeRate="0", slippageRate="0", marginMode="Isolated", contract=new { kind="LinearUsdt", multiplier="1", quantityStep="0.1", minimumQuantity="0.1", priceTick="0.1", supportsCross=true, supportsIsolated=true }, account=new { balance="10000", equity="10000", availableMargin="10000", dailyLoss="0", openRisk="0", openPositions=0, exposure="0" } };
        Assert.Equal(HttpStatusCode.NotFound, (await bobClient.PostAsJsonAsync("/api/v1/risk/preview", preview)).StatusCode);
        var settings=factory.Services.GetRequiredService<IConfiguration>();
        foreach (var limitKey in new[] { "MaxRiskPercent", "MaxRiskUsdt", "MaxLeverage", "MaxDailyLoss", "MaxOpenRisk", "MaxPositions", "MaxExposure", "MinAvailableMargin", "MaxPositionNotional" })
        {
            var name="Risk:System:"+limitKey; var savedLimit=settings[name];
            try
            {
                foreach (var invalid in new string?[] { null, "not-a-number", limitKey == "MinAvailableMargin" ? "-1" : "0" })
                {
                    settings[name]=invalid;
                    Assert.Equal(HttpStatusCode.ServiceUnavailable,(await client.PostAsJsonAsync("/api/v1/risk/preview",preview)).StatusCode);
                }
            }
            finally { settings[name]=savedLimit; }
        }
        var result = await client.PostAsJsonAsync("/api/v1/risk/preview", preview); Assert.Equal(HttpStatusCode.OK, result.StatusCode);
        using var previewJson = System.Text.Json.JsonDocument.Parse(await result.Content.ReadAsStringAsync());
        Assert.True(previewJson.RootElement.GetProperty("hypothetical").GetBoolean()); Assert.False(previewJson.RootElement.GetProperty("executionAllowed").GetBoolean());
        var incompletePreview=System.Text.Json.JsonSerializer.SerializeToNode(preview)!;
        incompletePreview["account"]!.AsObject().Remove("openPositions");
        Assert.Equal(HttpStatusCode.BadRequest,(await client.PostAsJsonAsync("/api/v1/risk/preview",incompletePreview)).StatusCode);
        Assert.True(previewJson.RootElement.GetProperty("decision").GetProperty("accepted").GetBoolean());
        Assert.Equal(10m, decimal.Parse(previewJson.RootElement.GetProperty("decision").GetProperty("quantity").GetString()!, System.Globalization.CultureInfo.InvariantCulture));
        using (var scope = factory.Services.CreateScope()) { var db=scope.ServiceProvider.GetRequiredService<TradeCoreDbContext>(); Assert.Equal(1,await db.RiskDecisionRecords.CountAsync()); }
        using (var scope=factory.Services.CreateScope()) {
            var services=scope.ServiceProvider; var builder=Assert.Single(services.GetServices<TradeCore.Messaging.IMessageBuilder>());
            var context=new TradeCore.Messaging.MessageContext(new Dictionary<string,TradeCore.Messaging.MessageValue> { ["Symbol"]=new TradeCore.Messaging.TextValue("BTCUSDT"), ["Reason"]=new TradeCore.Messaging.TextValue("<script>unsafe</script>") },TimeZoneInfo.Utc,[]);
            var message=builder.Build("TradeRejected","en-US",context); var queue=services.GetRequiredService<TradeCore.Messaging.INotificationDispatcher>();
            await using (var tx=await services.GetRequiredService<TradeCoreDbContext>().Database.BeginTransactionAsync()) { await queue.EnqueueAsync(new TradeCore.Messaging.NotificationRequest(me!.Id,"in_app","test-notification",message),default); await tx.CommitAsync(); }
            Assert.True(await services.GetRequiredService<TradeCore.Infrastructure.Messaging.NotificationProcessor>().ProcessNextAsync(default));
        }
        var aliceNotifications=await client.GetStringAsync("/api/v1/notifications/"); Assert.DoesNotContain("<script>",aliceNotifications);
        using (var notificationsJson=System.Text.Json.JsonDocument.Parse(aliceNotifications)) { Assert.Single(notificationsJson.RootElement.EnumerateArray()); Assert.Contains("<script>",notificationsJson.RootElement[0].GetProperty("content").GetString()); }
        using (var bobNotifications=System.Text.Json.JsonDocument.Parse(await bobClient.GetStringAsync("/api/v1/notifications/"))) Assert.Empty(bobNotifications.RootElement.EnumerateArray());
        var pref=await client.PutAsJsonAsync("/api/v1/notifications/preferences/in-app",new { enabled=false, version=(Guid?)null }); Assert.Equal(HttpStatusCode.OK,pref.StatusCode);
        Assert.Equal(HttpStatusCode.Conflict,(await client.PutAsJsonAsync("/api/v1/notifications/preferences/in-app",new { enabled=true, version=(Guid?)null })).StatusCode);
        using (var bobPref=System.Text.Json.JsonDocument.Parse(await bobClient.GetStringAsync("/api/v1/notifications/preferences/in-app"))) Assert.True(bobPref.RootElement.GetProperty("enabled").GetBoolean());

        var exchangeAccountId=Guid.NewGuid();
        using (var scope=factory.Services.CreateScope()) { var db=scope.ServiceProvider.GetRequiredService<TradeCoreDbContext>(); db.ExchangeAccounts.Add(new TradeCore.Domain.ExchangeAccount { Id=exchangeAccountId, UserId=me!.Id, Name="simulation", Exchange="paper", CreatedAtUtc=DateTime.UtcNow }); await db.SaveChangesAsync(); }
        var accountProfile=new { name="Account scoped", mode="BalancePercent", risk="1", leverage="10", limits, exchangeAccountId };
        Assert.Equal(HttpStatusCode.NotFound,(await bobClient.PostAsJsonAsync("/api/v1/risk/profiles",accountProfile)).StatusCode);
        var scoped=await client.PostAsJsonAsync("/api/v1/risk/profiles",accountProfile); Assert.Equal(HttpStatusCode.Created,scoped.StatusCode);
        using var scopedJson=System.Text.Json.JsonDocument.Parse(await scoped.Content.ReadAsStringAsync()); var scopedId=scopedJson.RootElement.GetProperty("id").GetGuid();
        var scopedPreview=System.Text.Json.JsonSerializer.SerializeToNode(preview)!; scopedPreview["riskProfileId"]=scopedId;
        Assert.Equal(HttpStatusCode.BadRequest,(await client.PostAsJsonAsync("/api/v1/risk/preview",scopedPreview)).StatusCode);
        scopedPreview["exchangeAccountId"]=exchangeAccountId; Assert.Equal(HttpStatusCode.OK,(await client.PostAsJsonAsync("/api/v1/risk/preview",scopedPreview)).StatusCode);
        var sourceId=Guid.NewGuid();
        using (var scope=factory.Services.CreateScope()) { var db=scope.ServiceProvider.GetRequiredService<TradeCoreDbContext>(); db.SignalSources.Add(new TradeCore.Domain.SignalSource { Id=sourceId, UserId=me!.Id, Name="test", SourceType="test", CreatedAtUtc=DateTime.UtcNow }); await db.SaveChangesAsync(); }
        Assert.Equal(HttpStatusCode.NotFound,(await bobClient.GetAsync($"/api/v1/risk/sources/{sourceId}/policy")).StatusCode);
        var policy=new { riskSource="ChannelSettings", leverageSource="UserSettings", missingRisk="UseUserValue", missingLeverage="UseUserValue", excessRisk="Reject", excessLeverage="Reject", approval="Automatic" };
        var initialPolicy=await client.PutAsJsonAsync($"/api/v1/risk/sources/{sourceId}/policy",new { policy, version=(Guid?)null }); Assert.Equal(HttpStatusCode.OK,initialPolicy.StatusCode);
        using var policyJson=System.Text.Json.JsonDocument.Parse(await initialPolicy.Content.ReadAsStringAsync()); var policyVersion=policyJson.RootElement.GetProperty("version").GetGuid();
        Assert.Equal(HttpStatusCode.OK,(await client.PutAsJsonAsync($"/api/v1/risk/sources/{sourceId}/policy",new { policy, version=policyVersion })).StatusCode);
        Assert.Equal(HttpStatusCode.Conflict,(await client.PutAsJsonAsync($"/api/v1/risk/sources/{sourceId}/policy",new { policy, version=policyVersion })).StatusCode);
        var channelPreview=System.Text.Json.JsonSerializer.SerializeToNode(preview)!; channelPreview["signalSourceId"]=sourceId; channelPreview["channelRisk"]="6";
        var reject=await client.PostAsJsonAsync("/api/v1/risk/preview",channelPreview); Assert.Equal(HttpStatusCode.OK,reject.StatusCode);
        using var rejectJson=System.Text.Json.JsonDocument.Parse(await reject.Content.ReadAsStringAsync()); Assert.False(rejectJson.RootElement.GetProperty("decision").GetProperty("accepted").GetBoolean());
        Assert.Equal(HttpStatusCode.NoContent, (await client.PutAsJsonAsync("/api/v1/users/me/preferences", new { language = "fa-IR", timeZone = "UTC" })).StatusCode);
        Assert.Equal("fa-IR", (await client.GetFromJsonAsync<Profile>("/api/v1/users/me"))!.Language);
        using (var scope = factory.Services.CreateScope()) {
            var manager = scope.ServiceProvider.GetRequiredService<UserManager<ApplicationUser>>(); var alice = (await manager.FindByEmailAsync("alice@example.test"))!;
            Assert.True((await manager.AddToRoleAsync(alice, "Admin")).Succeeded);
            var db = scope.ServiceProvider.GetRequiredService<TradeCoreDbContext>(); var raw = Uri.UnescapeDataString(firstCookie.Split('=', 2)[1]);
            var hashed = Convert.ToHexString(System.Security.Cryptography.SHA256.HashData(Encoding.UTF8.GetBytes(raw)));
            Assert.True(await db.RefreshTokens.AnyAsync(token => token.TokenHash == hashed));
        }
        Assert.Equal(HttpStatusCode.NoContent, (await client.GetAsync("/api/v1/admin/status")).StatusCode);
        Assert.Equal(HttpStatusCode.NotFound, (await client.GetAsync($"/api/v1/users/{bobId}")).StatusCode);
        using var refresh = new HttpRequestMessage(HttpMethod.Post, "/api/v1/auth/refresh"); refresh.Headers.Add("Cookie", firstCookie);
        var rotated = await client.SendAsync(refresh); Assert.Equal(HttpStatusCode.OK, rotated.StatusCode);
        var nextCookie = rotated.Headers.GetValues("Set-Cookie").Single().Split(';')[0]; Assert.True(firstCookie != nextCookie);
        client.DefaultRequestHeaders.Authorization = new AuthenticationHeaderValue("Bearer", (await rotated.Content.ReadFromJsonAsync<TokenResponse>())!.AccessToken);
        using var replay = new HttpRequestMessage(HttpMethod.Post, "/api/v1/auth/refresh"); replay.Headers.Add("Cookie", firstCookie);
        Assert.Equal(HttpStatusCode.Unauthorized, (await client.SendAsync(replay)).StatusCode);
        using var logout = new HttpRequestMessage(HttpMethod.Post, "/api/v1/auth/logout"); logout.Headers.Add("Cookie", nextCookie);
        Assert.Equal(HttpStatusCode.NoContent, (await client.SendAsync(logout)).StatusCode);
        Assert.Equal(HttpStatusCode.Unauthorized, (await client.GetAsync("/api/v1/users/me")).StatusCode);
        using var revoked = new HttpRequestMessage(HttpMethod.Post, "/api/v1/auth/refresh"); revoked.Headers.Add("Cookie", nextCookie);
        Assert.Equal(HttpStatusCode.Unauthorized, (await client.SendAsync(revoked)).StatusCode);
        var expired = new JwtSecurityToken("test", "test", [new Claim(JwtRegisteredClaimNames.Sub, me!.Id.ToString())], expires: DateTime.UtcNow.AddMinutes(-1), signingCredentials: new SigningCredentials(new SymmetricSecurityKey(Encoding.UTF8.GetBytes(key)), SecurityAlgorithms.HmacSha256));
        client.DefaultRequestHeaders.Authorization = new AuthenticationHeaderValue("Bearer", new JwtSecurityTokenHandler().WriteToken(expired));
        Assert.Equal(HttpStatusCode.Unauthorized, (await client.GetAsync("/api/v1/users/me")).StatusCode);
    }
    private sealed record TokenResponse(string AccessToken);
    private sealed record Profile(Guid Id, string Language);
}





















