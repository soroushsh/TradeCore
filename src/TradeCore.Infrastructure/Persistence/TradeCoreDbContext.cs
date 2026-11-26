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
    public DbSet<PaperAccount> PaperAccounts => Set<PaperAccount>();
    public DbSet<PaperOrder> PaperOrders => Set<PaperOrder>();
    public DbSet<PaperPosition> PaperPositions => Set<PaperPosition>();
    public DbSet<PaperFill> PaperFills => Set<PaperFill>();
    public DbSet<PaperProtection> PaperProtections => Set<PaperProtection>();
    public DbSet<PaperBalanceEntry> PaperBalanceEntries => Set<PaperBalanceEntry>();
    public DbSet<PaperReceipt> PaperReceipts => Set<PaperReceipt>();
    public DbSet<PaperJournal> PaperJournals => Set<PaperJournal>();
    public DbSet<PaperJournalLine> PaperJournalLines => Set<PaperJournalLine>();
    public DbSet<PaperFundingAudit> PaperFundingAudits => Set<PaperFundingAudit>();

    public override int SaveChanges(bool acceptAllChangesOnSuccess)
    {
        FinancialPrecisionGuard.Validate(this);
        return base.SaveChanges(acceptAllChangesOnSuccess);
    }

    public override Task<int> SaveChangesAsync(bool acceptAllChangesOnSuccess, CancellationToken cancellationToken = default)
    {
        FinancialPrecisionGuard.Validate(this);
        return base.SaveChangesAsync(acceptAllChangesOnSuccess, cancellationToken);
    }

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
        Owned<PaperAccount>(model); Owned<PaperOrder>(model); Owned<PaperPosition>(model); Owned<PaperFill>(model); Owned<PaperProtection>(model); Owned<PaperBalanceEntry>(model); Owned<PaperReceipt>(model);
        Owned<PaperJournal>(model); Owned<PaperJournalLine>(model); Owned<PaperFundingAudit>(model);
        ConfigurePaperLedger(model);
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
    private static void ConfigurePaperLedger(ModelBuilder model)
    {
        model.Entity<PaperAccount>(e => {
            e.Property(x=>x.Version).IsConcurrencyToken();
            e.ToTable(t=>t.HasCheckConstraint("CK_PaperAccounts_Margin", "\"Balance\" >= 0 AND \"ReservedMargin\" >= 0 AND \"ReservedMargin\" <= \"Balance\""));
            e.ToTable(t=>t.HasCheckConstraint("CK_PaperAccounts_Projection", "\"Available\" >= 0 AND \"OrderReserved\" >= 0 AND \"PositionMargin\" >= 0 AND \"DeficitLiability\" >= 0 AND \"JournalSequence\" >= 0 AND \"ReservedMargin\" = \"OrderReserved\" + \"PositionMargin\" AND \"Balance\" = \"Available\" + \"ReservedMargin\""));
        });
        model.Entity<PaperPosition>(e => {
            e.HasAlternateKey(x=>new { x.UserId,x.AccountId,x.Id }); e.Property(x=>x.Version).IsConcurrencyToken();
            e.HasIndex(x=>new { x.UserId,x.AccountId,x.Symbol }).IsUnique().HasFilter("\"IsOpen\" = TRUE");
            e.ToTable(t=>t.HasCheckConstraint("CK_PaperPositions_Values", "\"Quantity\" >= 0 AND \"QuantityStep\" > 0 AND \"PriceTick\" > 0 AND \"ReservedMargin\" >= 0 AND \"Leverage\" > 0 AND \"Multiplier\" > 0 AND (\"IsOpen\" = (\"Quantity\" > 0))"));
            e.ToTable(t=>t.HasCheckConstraint("CK_PaperPositions_Integrity", "\"Side\" IN ('Long','Short') AND length(trim(\"Symbol\")) > 0 AND \"AverageEntryPrice\" > 0 AND CASE WHEN \"QuantityStep\" > 0 THEN mod(\"Quantity\", \"QuantityStep\") = 0 ELSE FALSE END"));
        });
        model.Entity<PaperOrder>(e => {
            e.HasAlternateKey(x=>new { x.UserId,x.AccountId,x.Id }); e.HasIndex(x=>new { x.UserId,x.AccountId,x.ClientOrderId }).IsUnique();
            e.Property(x=>x.ClientOrderId).HasMaxLength(128); e.Property(x=>x.RequestHash).HasMaxLength(64);
            e.ToTable(t=>t.HasCheckConstraint("CK_PaperOrders_Values", "\"Quantity\" > 0 AND \"FilledQuantity\" >= 0 AND \"FilledQuantity\" <= \"Quantity\" AND \"ReservedMargin\" >= 0"));
            e.ToTable(t=>t.HasCheckConstraint("CK_PaperOrders_Integrity", "\"Side\" IN ('Long','Short') AND \"Kind\" IN ('Market','Limit') AND \"Status\" IN ('Pending','New','PartiallyFilled','Filled','Cancelled','Rejected','Expired') AND length(trim(\"Symbol\")) > 0"));
        });
        model.Entity<PaperFill>(e => {
            e.HasAlternateKey(x=>new { x.UserId,x.AccountId,x.Id }); e.HasIndex(x=>new { x.UserId,x.AccountId,x.OrderId,x.FillKey }).IsUnique(); e.Property(x=>x.FillKey).HasMaxLength(128);
            e.ToTable(t=>t.HasCheckConstraint("CK_PaperFills_Values", "\"Quantity\" > 0 AND \"Price\" > 0 AND \"Fee\" >= 0"));
        });
        model.Entity<PaperProtection>(e => {
            e.HasIndex(x=>new { x.UserId,x.AccountId,x.PositionId,x.Sequence }).IsUnique();
            e.ToTable(t=>t.HasCheckConstraint("CK_PaperProtections_Values", "\"TriggerPrice\" > 0 AND \"Quantity\" >= 0"));
            e.ToTable(t=>t.HasCheckConstraint("CK_PaperProtections_Integrity", "\"Kind\" IN ('StopLoss','TakeProfit') AND \"Side\" IN ('Buy','Sell') AND \"Status\" IN ('Active','Filled','Cancelled') AND (\"Status\" <> 'Active' OR \"Quantity\" > 0) AND \"Sequence\" > 0"));
        });
        model.Entity<PaperBalanceEntry>(e => { e.HasIndex(x=>new { x.UserId,x.AccountId,x.OperationKey }).IsUnique(); e.HasIndex(x=>new { x.UserId,x.AccountId,x.FillId }).IsUnique(); e.Property(x=>x.OperationKey).HasMaxLength(128); });
        model.Entity<PaperReceipt>(e => { e.HasIndex(x=>new { x.UserId,x.AccountId,x.IdempotencyKey }).IsUnique(); e.Property(x=>x.IdempotencyKey).HasMaxLength(128); e.Property(x=>x.RequestHash).HasMaxLength(64); e.Property(x=>x.ResponseJson).HasColumnType("jsonb"); });
        model.Entity<PaperJournal>(e => {
            e.HasAlternateKey(x=>new { x.UserId,x.AccountId,x.Id });
            e.HasIndex(x=>new { x.UserId,x.AccountId,x.OperationKey,x.Kind }).IsUnique();
            e.HasIndex(x=>new { x.UserId,x.AccountId,x.Sequence }).IsUnique();
            e.Property(x=>x.OperationKey).HasMaxLength(128); e.Property(x=>x.Kind).HasMaxLength(32);
            e.ToTable(t=>t.HasCheckConstraint("CK_PaperJournals_Values", "length(trim(\"OperationKey\")) > 0 AND length(trim(\"Kind\")) > 0 AND \"Sequence\" > 0 AND \"TransactionId\" > 0"));
            e.ToTable(t=>t.HasCheckConstraint("CK_PaperJournals_AllowedKind", "\"Kind\" IN ('Funding','DeficitSettlement')"));
        });
        model.Entity<PaperJournalLine>(e => {
            e.HasIndex(x=>new { x.JournalId,x.LineNumber }).IsUnique();
            e.Property(x=>x.LedgerAccount).HasMaxLength(32); e.Property(x=>x.Side).HasMaxLength(6);
            e.ToTable(t=>t.HasCheckConstraint("CK_PaperJournalLines_Values", "\"LineNumber\" > 0 AND \"Amount\" > 0 AND \"Amount\" <= 999999999999999999 AND \"Side\" IN ('Debit','Credit') AND \"LedgerAccount\" IN ('Available','OrderReserved','PositionMargin','DeficitLiability','SimulationFunding','FeeExpense','PnlClearing')"));
        });
        model.Entity<PaperFundingAudit>(e => {
            e.HasIndex(x=>new { x.UserId,x.AccountId,x.IdempotencyKey }).IsUnique(); e.HasIndex(x=>x.JournalId).IsUnique();
            e.Property(x=>x.IdempotencyKey).HasMaxLength(128); e.Property(x=>x.Action).HasMaxLength(32); e.Property(x=>x.Reason).HasMaxLength(512);
            e.ToTable(t=>t.HasCheckConstraint("CK_PaperFundingAudits_Values", "\"Action\" IN ('Funding','DeficitSettlement') AND \"Amount\" > 0 AND \"Amount\" <= 999999999999999999 AND length(trim(\"Reason\")) > 0 AND length(trim(\"IdempotencyKey\")) > 0"));
            e.HasOne<ApplicationUser>().WithMany().HasForeignKey(x=>x.ActorId).OnDelete(DeleteBehavior.Restrict);
        });
        PaperAccountLink<PaperPosition>(model); PaperAccountLink<PaperOrder>(model); PaperAccountLink<PaperFill>(model); PaperAccountLink<PaperProtection>(model); PaperAccountLink<PaperBalanceEntry>(model); PaperAccountLink<PaperReceipt>(model);
        PaperAccountLink<PaperJournal>(model); PaperAccountLink<PaperJournalLine>(model); PaperAccountLink<PaperFundingAudit>(model);
        model.Entity<PaperJournalLine>().HasOne<PaperJournal>().WithMany().HasForeignKey(x=>new { x.UserId,x.AccountId,x.JournalId }).HasPrincipalKey(x=>new { x.UserId,x.AccountId,x.Id }).OnDelete(DeleteBehavior.Restrict);
        model.Entity<PaperFundingAudit>().HasOne<PaperJournal>().WithMany().HasForeignKey(x=>new { x.UserId,x.AccountId,x.JournalId }).HasPrincipalKey(x=>new { x.UserId,x.AccountId,x.Id }).OnDelete(DeleteBehavior.Restrict);
        model.Entity<PaperOrder>().HasOne<PaperPosition>().WithMany().HasForeignKey(x=>new { x.UserId,x.AccountId,x.PositionId }).HasPrincipalKey(x=>new { x.UserId,x.AccountId,x.Id }).OnDelete(DeleteBehavior.Restrict);
        model.Entity<PaperFill>().HasOne<PaperOrder>().WithMany().HasForeignKey(x=>new { x.UserId,x.AccountId,x.OrderId }).HasPrincipalKey(x=>new { x.UserId,x.AccountId,x.Id }).OnDelete(DeleteBehavior.Restrict);
        model.Entity<PaperFill>().HasOne<PaperPosition>().WithMany().HasForeignKey(x=>new { x.UserId,x.AccountId,x.PositionId }).HasPrincipalKey(x=>new { x.UserId,x.AccountId,x.Id }).OnDelete(DeleteBehavior.Restrict);
        model.Entity<PaperProtection>().HasOne<PaperPosition>().WithMany().HasForeignKey(x=>new { x.UserId,x.AccountId,x.PositionId }).HasPrincipalKey(x=>new { x.UserId,x.AccountId,x.Id }).OnDelete(DeleteBehavior.Restrict);
        model.Entity<PaperBalanceEntry>().HasOne<PaperFill>().WithMany().HasForeignKey(x=>new { x.UserId,x.AccountId,x.FillId }).HasPrincipalKey(x=>new { x.UserId,x.AccountId,x.Id }).OnDelete(DeleteBehavior.Restrict);
        Link<PaperOrder, RiskDecisionRecord>(model, nameof(PaperOrder.RiskDecisionId));
    }
    private static void PaperAccountLink<T>(ModelBuilder model) where T : class, IUserOwned
    {
        model.Entity<T>().HasOne<PaperAccount>().WithMany().HasForeignKey(nameof(IUserOwned.UserId), "AccountId").HasPrincipalKey(nameof(PaperAccount.UserId), nameof(PaperAccount.Id)).OnDelete(DeleteBehavior.Restrict);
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








