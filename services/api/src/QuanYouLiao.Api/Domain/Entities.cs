namespace QuanYouLiao.Api.Domain;

public abstract class Entity
{
    public Guid Id { get; set; } = Guid.NewGuid();
    public DateTime CreatedAtUtc { get; set; } = DateTime.UtcNow;
    public DateTime UpdatedAtUtc { get; set; } = DateTime.UtcNow;
}

public sealed class User : Entity
{
    public string Nickname { get; set; } = string.Empty;
    public string AvatarUrl { get; set; } = string.Empty;
    public string PhoneNumber { get; set; } = string.Empty;
    public string UserLevel { get; set; } = "普通用户";
    public string Tags { get; set; } = string.Empty;
    public string? ReferralCode { get; set; }
    public bool IsEnabled { get; set; } = true;
}

public sealed class OAuthIdentity : Entity
{
    public Guid UserId { get; set; }
    public string Provider { get; set; } = "wechat";
    public string ProviderUserId { get; set; } = string.Empty;
    public string? UnionId { get; set; }
}

public sealed class RefreshToken : Entity
{
    public Guid UserId { get; set; }
    public string TokenHash { get; set; } = string.Empty;
    public DateTime ExpiresAtUtc { get; set; }
    public DateTime? RevokedAtUtc { get; set; }
    public string? ReplacedByTokenHash { get; set; }
}

public sealed class AdminUser : Entity
{
    public string Username { get; set; } = string.Empty;
    public string DisplayName { get; set; } = string.Empty;
    public string PasswordHash { get; set; } = string.Empty;
    public string RoleCode { get; set; } = "operations";
    public bool IsEnabled { get; set; } = true;
}

public sealed class Role : Entity
{
    public string Code { get; set; } = string.Empty;
    public string Name { get; set; } = string.Empty;
}

public sealed class Permission : Entity
{
    public string Code { get; set; } = string.Empty;
    public string Name { get; set; } = string.Empty;
}

public sealed class RolePermission : Entity
{
    public Guid RoleId { get; set; }
    public Guid PermissionId { get; set; }
}

public sealed class LotteryCategory : Entity
{
    public string Name { get; set; } = string.Empty;
    public string Slug { get; set; } = string.Empty;
    public int SortOrder { get; set; }
    public bool IsEnabled { get; set; } = true;
}

public sealed class Article : Entity
{
    public Guid CategoryId { get; set; }
    public string Title { get; set; } = string.Empty;
    public string Slug { get; set; } = string.Empty;
    public string AuthorName { get; set; } = string.Empty;
    public string AuthorAvatarUrl { get; set; } = string.Empty;
    public string Summary { get; set; } = string.Empty;
    public string PreviewHtml { get; set; } = string.Empty;
    public string ContentHtml { get; set; } = string.Empty;
    public string PurchaseGuide { get; set; } = string.Empty;
    public string PurchaseNotice { get; set; } = string.Empty;
    public decimal Price { get; set; }
    public string Status { get; set; } = "draft";
    public bool IsHot { get; set; }
    public int ViewCount { get; set; }
    public int PurchaseCount { get; set; }
    public DateTime? PublishedAtUtc { get; set; }
}

public sealed class Album : Entity
{
    public string Name { get; set; } = string.Empty;
    public string Description { get; set; } = string.Empty;
    public string CoverUrl { get; set; } = string.Empty;
    public decimal Price { get; set; }
    public int ValidityDays { get; set; }
    public string Status { get; set; } = "draft";
}

public sealed class AlbumArticle : Entity
{
    public Guid AlbumId { get; set; }
    public Guid ArticleId { get; set; }
    public int SortOrder { get; set; }
}

public sealed class ContentProduct : Entity
{
    public string ProductType { get; set; } = "article";
    public Guid ReferenceId { get; set; }
    public string Name { get; set; } = string.Empty;
    public decimal Price { get; set; }
    public int? ValidityDays { get; set; }
    public bool IsEnabled { get; set; } = true;
}

public sealed class Entitlement : Entity
{
    public Guid UserId { get; set; }
    public Guid ProductId { get; set; }
    public DateTime StartsAtUtc { get; set; } = DateTime.UtcNow;
    public DateTime? ExpiresAtUtc { get; set; }
    public Guid OrderId { get; set; }
}

public sealed class Order : Entity
{
    public string OrderNo { get; set; } = string.Empty;
    public Guid UserId { get; set; }
    public decimal TotalAmount { get; set; }
    public string Status { get; set; } = "pending";
    public string PaymentMethod { get; set; } = "balance";
    public DateTime? PaidAtUtc { get; set; }
    public string? ProviderTransactionId { get; set; }
}

public sealed class OrderItem : Entity
{
    public Guid OrderId { get; set; }
    public Guid ProductId { get; set; }
    public string ProductName { get; set; } = string.Empty;
    public string ProductType { get; set; } = string.Empty;
    public decimal UnitPrice { get; set; }
    public int Quantity { get; set; } = 1;
}

public sealed class Payment : Entity
{
    public Guid OrderId { get; set; }
    public string Provider { get; set; } = string.Empty;
    public string Status { get; set; } = "created";
    public string? ProviderTransactionId { get; set; }
    public string? PayUrl { get; set; }
    public DateTime? CompletedAtUtc { get; set; }
}

public sealed class PaymentCallback : Entity
{
    public string Provider { get; set; } = string.Empty;
    public string CallbackId { get; set; } = string.Empty;
    public string PayloadHash { get; set; } = string.Empty;
    public DateTime ProcessedAtUtc { get; set; } = DateTime.UtcNow;
}

public sealed class WalletAccount : Entity
{
    public Guid UserId { get; set; }
    public decimal Balance { get; set; }
    public decimal PromotionBalance { get; set; }
}

public sealed class WalletTransaction : Entity
{
    public Guid UserId { get; set; }
    public string TransactionNo { get; set; } = string.Empty;
    public string Type { get; set; } = string.Empty;
    public decimal Amount { get; set; }
    public decimal BalanceAfter { get; set; }
    public Guid? OrderId { get; set; }
    public string Description { get; set; } = string.Empty;
}

public sealed class RechargePlan : Entity
{
    public decimal Amount { get; set; }
    public int SortOrder { get; set; }
    public bool IsEnabled { get; set; } = true;
}

public sealed class PromotionRelation : Entity
{
    public Guid InviterUserId { get; set; }
    public Guid InviteeUserId { get; set; }
    public DateTime BoundAtUtc { get; set; } = DateTime.UtcNow;
}

public sealed class CommissionSetting : Entity
{
    public decimal Rate { get; set; } = 0.10m;
    public decimal MinimumWithdrawalAmount { get; set; } = 100m;
}

public sealed class CommissionLedger : Entity
{
    public Guid UserId { get; set; }
    public Guid SourceOrderId { get; set; }
    public Guid InviteeUserId { get; set; }
    public decimal OrderAmount { get; set; }
    public decimal CommissionRate { get; set; }
    public decimal CommissionAmount { get; set; }
    public string Status { get; set; } = "available";
}

public sealed class WithdrawalRequest : Entity
{
    public string RequestNo { get; set; } = string.Empty;
    public Guid UserId { get; set; }
    public decimal Amount { get; set; }
    public string Method { get; set; } = "wechat";
    public string RealNameSnapshot { get; set; } = string.Empty;
    public string QrCodeUrlSnapshot { get; set; } = string.Empty;
    public string AccountSnapshot { get; set; } = string.Empty;
    public string Status { get; set; } = "pending";
    public string? ReviewNote { get; set; }
    public Guid? ReviewedByAdminId { get; set; }
    public DateTime? ReviewedAtUtc { get; set; }
}

public sealed class WithdrawalProfile : Entity
{
    public Guid UserId { get; set; }
    public string WechatRealName { get; set; } = string.Empty;
    public string WechatQrCodeUrl { get; set; } = string.Empty;
    public string AlipayRealName { get; set; } = string.Empty;
    public string AlipayQrCodeUrl { get; set; } = string.Empty;
    public string AlipayAccount { get; set; } = string.Empty;
}

public sealed class Announcement : Entity
{
    public string Title { get; set; } = string.Empty;
    public string Content { get; set; } = string.Empty;
    public bool IsPublished { get; set; }
}

public sealed class Banner : Entity
{
    public string Title { get; set; } = string.Empty;
    public string ImageUrl { get; set; } = string.Empty;
    public string LinkUrl { get; set; } = string.Empty;
    public int SortOrder { get; set; }
    public bool IsEnabled { get; set; } = true;
}

public sealed class Faq : Entity
{
    public string Question { get; set; } = string.Empty;
    public string Answer { get; set; } = string.Empty;
    public int SortOrder { get; set; }
    public bool IsEnabled { get; set; } = true;
}

public sealed class CustomerServiceSetting : Entity
{
    public string WeChatId { get; set; } = string.Empty;
    public string QrCodeUrl { get; set; } = string.Empty;
    public string ServiceHours { get; set; } = string.Empty;
}

public sealed class AuditLog : Entity
{
    public Guid? AdminUserId { get; set; }
    public string Action { get; set; } = string.Empty;
    public string ResourceType { get; set; } = string.Empty;
    public string ResourceId { get; set; } = string.Empty;
    public string Detail { get; set; } = string.Empty;
    public string IpAddress { get; set; } = string.Empty;
}

public sealed class ChannelConfiguration : Entity
{
    public string Code { get; set; } = string.Empty;
    public string Name { get; set; } = string.Empty;
    public string Description { get; set; } = string.Empty;
    public bool IsEnabled { get; set; }
    public int SortOrder { get; set; }
}

public sealed class ChannelConfigurationItem : Entity
{
    public Guid ChannelConfigurationId { get; set; }
    public string Key { get; set; } = string.Empty;
    public string Label { get; set; } = string.Empty;
    public string Value { get; set; } = string.Empty;
    public bool IsSecret { get; set; }
    public bool IsRequired { get; set; }
    public int SortOrder { get; set; }
}
