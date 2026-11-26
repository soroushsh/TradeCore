using Microsoft.EntityFrameworkCore;
using Microsoft.AspNetCore.Identity;
using Microsoft.AspNetCore.Identity.EntityFrameworkCore;
using TradeCore.Domain;
namespace TradeCore.Infrastructure.Persistence;

public sealed class TradeCoreDbContext(DbContextOptions<TradeCoreDbContext> options) : IdentityDbContext<ApplicationUser, IdentityRole<Guid>, Guid>(options)
{
    public DbSet<User> DomainUsers => Set<User>();
    public DbSet<RefreshToken> RefreshTokens => Set<RefreshToken>();
    public DbSet<UserPreference> UserPreferences => Set<UserPreference>();
    public DbSet<RiskProfile> RiskProfiles => Set<RiskProfile>();
    public DbSet<RiskDecisionRecord> RiskDecisionRecords => Set<RiskDecisionRecord>();
    public DbSet<Role> DomainRoles => Set<Role>();
    public DbSet<ExchangeAccount> ExchangeAccounts => Set<ExchangeAccount>();
    public DbSet<SignalSource> SignalSources => Set<SignalSource>();
    public DbSet<SignalSubscription> SignalSubscriptions => Set<SignalSubscription>();
    public DbSet<SignalMessage> SignalMessages => Set<SignalMessage>();
    public DbSet<Signal> Signals => Set<Signal>();
    public DbSet<SignalExecutionPolicy> SignalExecutionPolicies => Set<SignalExecutionPolicy>();
    public DbSet<TradeExecution> TradeExecutions => Set<TradeExecution>();
    public DbSet<Order> Orders => Set<Order>();
    public DbSet<Fill> Fills => Set<Fill>();
    public DbSet<Position> Positions => Set<Position>();
    public DbSet<RiskSnapshot> RiskSnapshots => Set<RiskSnapshot>();
    public DbSet<Notification> Notifications => Set<Notification>();
    public DbSet<NotificationPreference> NotificationPreferences => Set<NotificationPreference>();
    public DbSet<NotificationDelivery> NotificationDeliveries => Set<NotificationDelivery>();
    public DbSet<MessageTemplate> MessageTemplates => Set<MessageTemplate>();
    public DbSet<AuditLog> AuditLogs => Set<AuditLog>();
    public DbSet<InboxMessage> InboxMessages => Set<InboxMessage>();
    public DbSet<OutboxMessage> OutboxMessages => Set<OutboxMessage>();

    protected override void ConfigureConventions(ModelConfigurationBuilder builder)
    {
        builder.Properties<string>().HaveMaxLength(256);
        builder.Properties<decimal>().HavePrecision(28, 10);
    }
    protected override void OnModelCreating(ModelBuilder model)
    {
        base.OnModelCreating(model);
        model.Entity<User>().ToTable("Users");
        model.Entity<Role>().ToTable("Roles");
        model.Entity<ApplicationUser>().HasOne<User>().WithOne().HasForeignKey<ApplicationUser>(x => x.Id).OnDelete(DeleteBehavior.Restrict);
        model.Entity<RefreshToken>(e => { e.HasIndex(x => x.TokenHash).IsUnique(); e.Property(x => x.TokenHash).HasMaxLength(64); e.Property(x => x.Version).IsConcurrencyToken(); e.HasOne<ApplicationUser>().WithMany().HasForeignKey(x => x.UserId).OnDelete(DeleteBehavior.Cascade); });
        model.Entity<IdentityRole<Guid>>().HasData(
            new IdentityRole<Guid> { Id = Guid.Parse("2845f963-bdde-4525-94aa-a64602d021c8"), Name = "User", NormalizedName = "USER", ConcurrencyStamp = "user-role" },
            new IdentityRole<Guid> { Id = Guid.Parse("82533f8d-635b-4d0d-a5f8-a6e9b0fd4057"), Name = "Admin", NormalizedName = "ADMIN", ConcurrencyStamp = "admin-role" });
        model.Entity<User>().HasKey(x => x.Id);
        model.Entity<Role>().HasIndex(x => x.Name).IsUnique();
        model.Entity<UserPreference>(e => { e.HasKey(x => x.UserId); e.Property(x => x.Language).HasMaxLength(16); e.HasOne(x => x.User).WithOne().HasForeignKey<UserPreference>(x => x.UserId).OnDelete(DeleteBehavior.Restrict); });
        Owned<ExchangeAccount>(model); Owned<RiskProfile>(model); Owned<RiskDecisionRecord>(model); Owned<SignalSource>(model); Owned<SignalSubscription>(model); Owned<SignalMessage>(model); Owned<Signal>(model); Owned<SignalExecutionPolicy>(model); Owned<TradeExecution>(model); Owned<Order>(model); Owned<Fill>(model); Owned<Position>(model); Owned<RiskSnapshot>(model); Owned<Notification>(model); Owned<NotificationDelivery>(model); Owned<AuditLog>(model);
        model.Entity<RiskProfile>(e => { e.Property(x => x.Name).HasMaxLength(100); e.Property(x => x.RiskPercent).HasPrecision(9, 4); e.Property(x => x.Version).IsConcurrencyToken(); e.HasIndex(x => new { x.UserId, x.Name }).IsUnique(); });
        model.Entity<RiskProfile>().HasOne<ExchangeAccount>().WithMany().HasForeignKey(nameof(RiskProfile.UserId), nameof(RiskProfile.ExchangeAccountId)).HasPrincipalKey(nameof(ExchangeAccount.UserId), nameof(ExchangeAccount.Id)).OnDelete(DeleteBehavior.Restrict);
        Link<RiskDecisionRecord, RiskProfile>(model, nameof(RiskDecisionRecord.RiskProfileId));
        model.Entity<RiskDecisionRecord>().Property(x => x.DecisionJson).HasColumnType("jsonb");
        model.Entity<RiskDecisionRecord>().HasIndex(x => new { x.UserId, x.CreatedAtUtc });
        Link<SignalSubscription, SignalSource>(model, nameof(SignalSubscription.SignalSourceId));
        Link<SignalMessage, SignalSource>(model, nameof(SignalMessage.SignalSourceId));
        Link<Signal, SignalMessage>(model, nameof(Signal.SignalMessageId));
        Link<SignalExecutionPolicy, SignalSource>(model, nameof(SignalExecutionPolicy.SignalSourceId));
        Link<TradeExecution, Signal>(model, nameof(TradeExecution.SignalId));
        Link<Order, TradeExecution>(model, nameof(Order.TradeExecutionId));
        Link<Fill, Order>(model, nameof(Fill.OrderId));
        Link<Position, TradeExecution>(model, nameof(Position.TradeExecutionId));
        Link<RiskSnapshot, TradeExecution>(model, nameof(RiskSnapshot.TradeExecutionId));
        model.Entity<SignalSubscription>().HasIndex(x => new { x.UserId, x.SignalSourceId }).IsUnique();
        model.Entity<SignalExecutionPolicy>().HasIndex(x => new { x.UserId, x.SignalSourceId }).IsUnique();
        model.Entity<SignalExecutionPolicy>().Property(x => x.Version).IsConcurrencyToken();
        model.Entity<SignalMessage>().HasIndex(x => new { x.UserId, x.SignalSourceId, x.ExternalId }).IsUnique();
        model.Entity<SignalMessage>().Property(x => x.OriginalContent).HasColumnType("text");
        model.Entity<TradeExecution>().HasIndex(x => new { x.UserId, x.IdempotencyKey }).IsUnique();
        model.Entity<Order>().HasIndex(x => new { x.UserId, x.ClientOrderId }).IsUnique();
        model.Entity<Fill>().HasIndex(x => new { x.UserId, x.OrderId, x.ExternalId }).IsUnique();
        model.Entity<MessageTemplate>().HasIndex(x => new { x.Name, x.Language }).IsUnique();
        model.Entity<MessageTemplate>().Property(x => x.Content).HasColumnType("text");
        model.Entity<Notification>().Property(x => x.Content).HasColumnType("text");
        model.Entity<Notification>().Property(x => x.ActionsJson).HasColumnType("jsonb");
        model.Entity<NotificationPreference>(e => { e.HasKey(x=>new { x.UserId, x.Channel }); e.Property(x=>x.Channel).HasMaxLength(32); e.Property(x=>x.Version).IsConcurrencyToken(); e.HasOne<User>().WithMany().HasForeignKey(x=>x.UserId).OnDelete(DeleteBehavior.Restrict); });
        model.Entity<NotificationDelivery>(e => { e.Property(x=>x.Channel).HasMaxLength(32); e.Property(x=>x.IdempotencyKey).HasMaxLength(128); e.Property(x=>x.MessageJson).HasColumnType("jsonb"); e.Property(x=>x.PayloadHash).HasMaxLength(64); e.Property(x=>x.Version).IsConcurrencyToken(); e.HasIndex(x=>new { x.UserId, x.Channel, x.IdempotencyKey }).IsUnique(); e.HasIndex(x=>new { x.Status, x.NextAttemptAtUtc }); });
        model.Entity<InboxMessage>().HasIndex(x => new { x.Source, x.IdempotencyKey }).IsUnique();
        model.Entity<InboxMessage>().Property(x => x.Payload).HasColumnType("jsonb");
        model.Entity<OutboxMessage>().HasIndex(x => x.IdempotencyKey).IsUnique();
        model.Entity<OutboxMessage>().Property(x => x.Payload).HasColumnType("jsonb");
    }
    private static void Owned<T>(ModelBuilder model) where T : class, IUserOwned
    {
        var e = model.Entity<T>(); e.HasKey(x => x.Id); e.HasAlternateKey(x => new { x.UserId, x.Id });
        if (typeof(T) == typeof(RiskProfile)) e.HasOne<User>("User").WithMany().HasForeignKey(x => x.UserId).OnDelete(DeleteBehavior.Restrict);
        else e.HasOne<User>().WithMany().HasForeignKey(x => x.UserId).OnDelete(DeleteBehavior.Restrict);
    }
    private static void Link<TDependent, TPrincipal>(ModelBuilder model, string foreignId)
        where TDependent : class, IUserOwned where TPrincipal : class, IUserOwned
    {
        model.Entity<TDependent>().HasOne<TPrincipal>().WithMany().HasForeignKey(nameof(IUserOwned.UserId), foreignId).HasPrincipalKey(nameof(IUserOwned.UserId), nameof(IUserOwned.Id)).OnDelete(DeleteBehavior.Restrict);
    }
}








