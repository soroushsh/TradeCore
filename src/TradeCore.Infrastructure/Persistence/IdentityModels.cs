using Microsoft.AspNetCore.Identity;
namespace TradeCore.Infrastructure.Persistence;
public sealed class ApplicationUser : IdentityUser<Guid> { public bool IsActive { get; set; } = true; }
public sealed class RefreshToken
{
    public Guid Id { get; set; }
    public Guid UserId { get; set; }
    public string TokenHash { get; set; } = string.Empty;
    public DateTime ExpiresAtUtc { get; set; }
    public DateTime? RevokedAtUtc { get; set; }
    public Guid Version { get; set; }
}
