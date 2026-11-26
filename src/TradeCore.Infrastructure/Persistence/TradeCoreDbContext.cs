using Microsoft.EntityFrameworkCore;
using TradeCore.Domain;
namespace TradeCore.Infrastructure.Persistence;

public sealed class TradeCoreDbContext(DbContextOptions<TradeCoreDbContext> options) : DbContext(options)
{
    public DbSet<User> Users => Set<User>();
    public DbSet<UserPreference> UserPreferences => Set<UserPreference>();
    public DbSet<RiskProfile> RiskProfiles => Set<RiskProfile>();
    public DbSet<Role> Roles => Set<Role>();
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
        model.Entity<User>().HasKey(x => x.Id);
        model.Entity<Role>().HasIndex(x => x.Name).IsUnique();
        model.Entity<UserPreference>(e => { e.HasKey(x => x.UserId); e.Property(x => x.Language).HasMaxLength(16); e.HasOne(x => x.User).WithOne().HasForeignKey<UserPreference>(x => x.UserId).OnDelete(DeleteBehavior.Restrict); });
        Owned<ExchangeAccount>(model); Owned<RiskProfile>(model); Owned<SignalSource>(model); Owned<SignalSubscription>(model); Owned<SignalMessage>(model); Owned<Signal>(model); Owned<SignalExecutionPolicy>(model); Owned<TradeExecution>(model); Owned<Order>(model); Owned<Fill>(model); Owned<Position>(model); Owned<RiskSnapshot>(model); Owned<Notification>(model); Owned<AuditLog>(model);
        model.Entity<RiskProfile>(e => { e.Property(x => x.Name).HasMaxLength(100); e.Property(x => x.RiskPercent).HasPrecision(9, 4); e.HasIndex(x => new { x.UserId, x.Name }).IsUnique(); });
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
        model.Entity<SignalMessage>().HasIndex(x => new { x.UserId, x.SignalSourceId, x.ExternalId }).IsUnique();
        model.Entity<SignalMessage>().Property(x => x.OriginalContent).HasColumnType("text");
        model.Entity<TradeExecution>().HasIndex(x => new { x.UserId, x.IdempotencyKey }).IsUnique();
        model.Entity<Order>().HasIndex(x => new { x.UserId, x.ClientOrderId }).IsUnique();
        model.Entity<Fill>().HasIndex(x => new { x.UserId, x.OrderId, x.ExternalId }).IsUnique();
        model.Entity<MessageTemplate>().HasIndex(x => new { x.Name, x.Language }).IsUnique();
        model.Entity<MessageTemplate>().Property(x => x.Content).HasColumnType("text");
        model.Entity<Notification>().Property(x => x.Content).HasColumnType("text");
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

