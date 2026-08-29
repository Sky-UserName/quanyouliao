using Microsoft.EntityFrameworkCore;
using QuanYouLiao.Api.Domain;

namespace QuanYouLiao.Api.Infrastructure;

public sealed class AppDbContext(DbContextOptions<AppDbContext> options) : DbContext(options)
{
    public DbSet<User> Users => Set<User>();
    public DbSet<OAuthIdentity> OAuthIdentities => Set<OAuthIdentity>();
    public DbSet<RefreshToken> RefreshTokens => Set<RefreshToken>();
    public DbSet<AdminUser> AdminUsers => Set<AdminUser>();
    public DbSet<Role> Roles => Set<Role>();
    public DbSet<Permission> Permissions => Set<Permission>();
    public DbSet<RolePermission> RolePermissions => Set<RolePermission>();
    public DbSet<LotteryCategory> LotteryCategories => Set<LotteryCategory>();
    public DbSet<Article> Articles => Set<Article>();
    public DbSet<Album> Albums => Set<Album>();
    public DbSet<AlbumArticle> AlbumArticles => Set<AlbumArticle>();
    public DbSet<ContentProduct> ContentProducts => Set<ContentProduct>();
    public DbSet<Entitlement> Entitlements => Set<Entitlement>();
    public DbSet<Order> Orders => Set<Order>();
    public DbSet<OrderItem> OrderItems => Set<OrderItem>();
    public DbSet<Payment> Payments => Set<Payment>();
    public DbSet<PaymentCallback> PaymentCallbacks => Set<PaymentCallback>();
    public DbSet<WalletAccount> WalletAccounts => Set<WalletAccount>();
    public DbSet<WalletTransaction> WalletTransactions => Set<WalletTransaction>();
    public DbSet<RechargePlan> RechargePlans => Set<RechargePlan>();
    public DbSet<PromotionRelation> PromotionRelations => Set<PromotionRelation>();
    public DbSet<CommissionSetting> CommissionSettings => Set<CommissionSetting>();
    public DbSet<CommissionLedger> CommissionLedgers => Set<CommissionLedger>();
    public DbSet<WithdrawalRequest> WithdrawalRequests => Set<WithdrawalRequest>();
    public DbSet<WithdrawalProfile> WithdrawalProfiles => Set<WithdrawalProfile>();
    public DbSet<Announcement> Announcements => Set<Announcement>();
    public DbSet<Banner> Banners => Set<Banner>();
    public DbSet<Faq> Faqs => Set<Faq>();
    public DbSet<CustomerServiceSetting> CustomerServiceSettings => Set<CustomerServiceSetting>();
    public DbSet<AuditLog> AuditLogs => Set<AuditLog>();
    public DbSet<ChannelConfiguration> ChannelConfigurations => Set<ChannelConfiguration>();
    public DbSet<ChannelConfigurationItem> ChannelConfigurationItems => Set<ChannelConfigurationItem>();

    protected override void OnModelCreating(ModelBuilder modelBuilder)
    {
        base.OnModelCreating(modelBuilder);

        modelBuilder.Entity<OAuthIdentity>().HasIndex(x => new { x.Provider, x.ProviderUserId }).IsUnique();
        modelBuilder.Entity<RefreshToken>().HasIndex(x => x.TokenHash).IsUnique();
        modelBuilder.Entity<AdminUser>().HasIndex(x => x.Username).IsUnique();
        modelBuilder.Entity<Role>().HasIndex(x => x.Code).IsUnique();
        modelBuilder.Entity<Permission>().HasIndex(x => x.Code).IsUnique();
        modelBuilder.Entity<LotteryCategory>().HasIndex(x => x.Slug).IsUnique();
        modelBuilder.Entity<Article>().HasIndex(x => x.Slug).IsUnique();
        modelBuilder.Entity<ContentProduct>().HasIndex(x => new { x.ProductType, x.ReferenceId }).IsUnique();
        modelBuilder.Entity<Entitlement>().HasIndex(x => new { x.UserId, x.ProductId });
        modelBuilder.Entity<Order>().HasIndex(x => x.OrderNo).IsUnique();
        modelBuilder.Entity<Payment>().HasIndex(x => x.ProviderTransactionId).IsUnique();
        modelBuilder.Entity<PaymentCallback>().HasIndex(x => new { x.Provider, x.CallbackId }).IsUnique();
        modelBuilder.Entity<WalletAccount>().HasIndex(x => x.UserId).IsUnique();
        modelBuilder.Entity<WalletTransaction>().HasIndex(x => x.TransactionNo).IsUnique();
        modelBuilder.Entity<PromotionRelation>().HasIndex(x => x.InviteeUserId).IsUnique();
        modelBuilder.Entity<CommissionLedger>().HasIndex(x => new { x.UserId, x.SourceOrderId }).IsUnique();
        modelBuilder.Entity<WithdrawalRequest>().HasIndex(x => x.RequestNo).IsUnique();
        modelBuilder.Entity<WithdrawalProfile>().HasIndex(x => x.UserId).IsUnique();
        modelBuilder.Entity<ChannelConfiguration>().HasIndex(x => x.Code).IsUnique();
        modelBuilder.Entity<ChannelConfigurationItem>().HasIndex(x => new { x.ChannelConfigurationId, x.Key }).IsUnique();

        foreach (var property in modelBuilder.Model.GetEntityTypes()
                     .SelectMany(entity => entity.GetProperties())
                     .Where(property => property.ClrType == typeof(decimal) || property.ClrType == typeof(decimal?)))
        {
            property.SetPrecision(18);
            property.SetScale(2);
        }
    }
}
