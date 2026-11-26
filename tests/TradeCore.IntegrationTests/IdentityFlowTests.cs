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
        await using var connection = new SqliteConnection("Data Source=:memory:");
        await connection.OpenAsync();
        await using var factory = new WebApplicationFactory<Program>().WithWebHostBuilder(builder => {
            builder.UseEnvironment("Development");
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
        var persian = await client.SendAsync(persianRequest); Assert.Contains("گذرواژه", await persian.Content.ReadAsStringAsync());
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





