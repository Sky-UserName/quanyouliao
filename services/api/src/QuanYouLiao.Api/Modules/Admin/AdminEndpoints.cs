using Microsoft.EntityFrameworkCore;
using QuanYouLiao.Api.Domain;
using QuanYouLiao.Api.Infrastructure;

namespace QuanYouLiao.Api.Modules.Admin;

public static class AdminEndpoints
{
    public static IEndpointRouteBuilder MapAdminEndpoints(this IEndpointRouteBuilder app)
    {
        var group = app.MapGroup("/api/v1/admin")
            .RequireAuthorization(policy => policy.RequireRole("super-admin", "operations"))
            .WithTags("Admin");

        group.MapGet("/dashboard", async (AppDbContext db, CancellationToken cancellationToken) =>
        {
            var today = DateTime.UtcNow.Date;
            var revenue = await db.Orders.Where(x => x.Status == "paid").SumAsync(x => (decimal?)x.TotalAmount, cancellationToken) ?? 0;
            var todayRevenue = await db.Orders.Where(x => x.Status == "paid" && x.PaidAtUtc >= today).SumAsync(x => (decimal?)x.TotalAmount, cancellationToken) ?? 0;
            return Results.Ok(new
            {
                users = await db.Users.CountAsync(cancellationToken),
                articles = await db.Articles.CountAsync(cancellationToken),
                paidOrders = await db.Orders.CountAsync(x => x.Status == "paid", cancellationToken),
                pendingWithdrawals = await db.WithdrawalRequests.CountAsync(x => x.Status == "pending", cancellationToken),
                revenue,
                todayRevenue
            });
        });

        group.MapGet("/users", async (string? keyword, int? page, int? pageSize, AppDbContext db, CancellationToken cancellationToken) =>
        {
            var pageNumber = Math.Max(1, page ?? 1);
            var size = Math.Clamp(pageSize ?? 20, 1, 100);
            var query = db.Users.AsNoTracking();
            if (!string.IsNullOrWhiteSpace(keyword))
            {
                query = query.Where(x => x.Nickname.Contains(keyword));
            }
            var total = await query.CountAsync(cancellationToken);
            var items = await query.OrderByDescending(x => x.CreatedAtUtc).Skip((pageNumber - 1) * size).Take(size)
                .Select(x => new { x.Id, x.Nickname, x.AvatarUrl, x.ReferralCode, x.IsEnabled, x.CreatedAtUtc })
                .ToListAsync(cancellationToken);
            return Results.Ok(new { page = pageNumber, pageSize = size, total, items });
        });

        group.MapPut("/users/{id:guid}/status", async (Guid id, UpdateStatusRequest request, AppDbContext db, CancellationToken cancellationToken) =>
        {
            var user = await db.Users.FindAsync([id], cancellationToken);
            if (user is null) return Results.NotFound();
            user.IsEnabled = request.Enabled;
            user.UpdatedAtUtc = DateTime.UtcNow;
            await db.SaveChangesAsync(cancellationToken);
            return Results.NoContent();
        });

        group.MapGet("/categories", async (AppDbContext db, CancellationToken cancellationToken) =>
            Results.Ok(await db.LotteryCategories.AsNoTracking().OrderBy(x => x.SortOrder).ToListAsync(cancellationToken)));

        group.MapPost("/categories", async (CategoryRequest request, AppDbContext db, CancellationToken cancellationToken) =>
        {
            var item = new LotteryCategory { Name = request.Name.Trim(), Slug = request.Slug.Trim(), SortOrder = request.SortOrder, IsEnabled = true };
            db.LotteryCategories.Add(item);
            await SaveAuditAsync(db, "category.create", "LotteryCategory", item.Id, item.Name, cancellationToken);
            return Results.Created($"/api/v1/admin/categories/{item.Id}", item);
        });

        group.MapGet("/articles", async (string? keyword, string? status, AppDbContext db, CancellationToken cancellationToken) =>
        {
            var query = db.Articles.AsNoTracking();
            if (!string.IsNullOrWhiteSpace(keyword)) query = query.Where(x => x.Title.Contains(keyword));
            if (!string.IsNullOrWhiteSpace(status)) query = query.Where(x => x.Status == status);
            var rows = await query.OrderByDescending(x => x.CreatedAtUtc)
                .Select(x => new { x.Id, x.CategoryId, x.Title, x.AuthorName, x.Price, x.Status, x.IsHot, x.ViewCount, x.PurchaseCount, x.PublishedAtUtc })
                .ToListAsync(cancellationToken);
            return Results.Ok(rows);
        });

        group.MapPost("/articles", async (ArticleRequest request, AppDbContext db, CancellationToken cancellationToken) =>
        {
            var item = new Article();
            ApplyArticle(item, request);
            db.Articles.Add(item);
            var product = new ContentProduct { ProductType = "article", ReferenceId = item.Id, Name = item.Title, Price = item.Price };
            db.ContentProducts.Add(product);
            await SaveAuditAsync(db, "article.create", "Article", item.Id, item.Title, cancellationToken);
            return Results.Created($"/api/v1/admin/articles/{item.Id}", new { item.Id, productId = product.Id });
        });

        group.MapPut("/articles/{id:guid}", async (Guid id, ArticleRequest request, AppDbContext db, CancellationToken cancellationToken) =>
        {
            var item = await db.Articles.FindAsync([id], cancellationToken);
            if (item is null) return Results.NotFound();
            ApplyArticle(item, request);
            var product = await db.ContentProducts.FirstAsync(x => x.ProductType == "article" && x.ReferenceId == id, cancellationToken);
            product.Name = item.Title;
            product.Price = item.Price;
            await SaveAuditAsync(db, "article.update", "Article", item.Id, item.Title, cancellationToken);
            return Results.NoContent();
        });

        group.MapGet("/albums", async (AppDbContext db, CancellationToken cancellationToken) =>
            Results.Ok(await db.Albums.AsNoTracking().OrderByDescending(x => x.CreatedAtUtc).ToListAsync(cancellationToken)));

        group.MapPost("/albums", async (AlbumRequest request, AppDbContext db, CancellationToken cancellationToken) =>
        {
            var album = new Album
            {
                Name = request.Name.Trim(),
                Description = request.Description,
                CoverUrl = request.CoverUrl ?? string.Empty,
                Price = request.Price,
                ValidityDays = request.ValidityDays,
                Status = request.Status
            };
            db.Albums.Add(album);
            db.ContentProducts.Add(new ContentProduct
            {
                ProductType = "album",
                ReferenceId = album.Id,
                Name = album.Name,
                Price = album.Price,
                ValidityDays = album.ValidityDays
            });
            foreach (var (articleId, index) in request.ArticleIds.Distinct().Select((value, index) => (value, index)))
            {
                db.AlbumArticles.Add(new AlbumArticle { AlbumId = album.Id, ArticleId = articleId, SortOrder = index + 1 });
            }
            await SaveAuditAsync(db, "album.create", "Album", album.Id, album.Name, cancellationToken);
            return Results.Created($"/api/v1/admin/albums/{album.Id}", album);
        });

        group.MapGet("/orders", async (string? status, AppDbContext db, CancellationToken cancellationToken) =>
        {
            var query = db.Orders.AsNoTracking();
            if (!string.IsNullOrWhiteSpace(status)) query = query.Where(x => x.Status == status);
            return Results.Ok(await query.OrderByDescending(x => x.CreatedAtUtc)
                .Select(x => new { x.Id, x.OrderNo, x.UserId, x.TotalAmount, x.Status, x.PaymentMethod, x.ProviderTransactionId, x.PaidAtUtc, x.CreatedAtUtc })
                .ToListAsync(cancellationToken));
        });

        group.MapGet("/withdrawals", async (string? status, AppDbContext db, CancellationToken cancellationToken) =>
        {
            var query = db.WithdrawalRequests.AsNoTracking();
            if (!string.IsNullOrWhiteSpace(status)) query = query.Where(x => x.Status == status);
            return Results.Ok(await query.OrderByDescending(x => x.CreatedAtUtc).ToListAsync(cancellationToken));
        });

        group.MapPut("/withdrawals/{id:guid}/status", async (
            Guid id,
            ReviewWithdrawalRequest request,
            HttpContext context,
            AppDbContext db,
            CancellationToken cancellationToken) =>
        {
            var item = await db.WithdrawalRequests.FindAsync([id], cancellationToken);
            if (item is null) return Results.NotFound();
            if (item.Status != "pending") return Results.Conflict(new { message = "该申请已处理。" });
            if (request.Status is not ("approved" or "rejected" or "paid")) return Results.BadRequest(new { message = "状态不正确。" });

            item.Status = request.Status;
            item.ReviewNote = request.Note;
            item.ReviewedAtUtc = DateTime.UtcNow;
            item.ReviewedByAdminId = context.RequireUserId();
            if (request.Status == "rejected")
            {
                var wallet = await db.WalletAccounts.FirstAsync(x => x.UserId == item.UserId, cancellationToken);
                wallet.PromotionBalance += item.Amount;
            }
            await SaveAuditAsync(db, "withdrawal.review", "WithdrawalRequest", item.Id, $"{item.RequestNo}:{request.Status}", cancellationToken);
            return Results.NoContent();
        });

        group.MapGet("/settings/commission", async (AppDbContext db, CancellationToken cancellationToken) =>
            Results.Ok(await db.CommissionSettings.AsNoTracking().FirstAsync(cancellationToken)));

        group.MapPut("/settings/commission", async (CommissionSettingRequest request, AppDbContext db, CancellationToken cancellationToken) =>
        {
            if (request.Rate < 0 || request.Rate > 1 || request.MinimumWithdrawalAmount <= 0)
                return Results.BadRequest(new { message = "佣金配置不正确。" });
            var setting = await db.CommissionSettings.FirstAsync(cancellationToken);
            setting.Rate = request.Rate;
            setting.MinimumWithdrawalAmount = request.MinimumWithdrawalAmount;
            await SaveAuditAsync(db, "setting.commission", "CommissionSetting", setting.Id, $"{request.Rate:P0}/{request.MinimumWithdrawalAmount}", cancellationToken);
            return Results.NoContent();
        });

        group.MapGet("/audit-logs", async (AppDbContext db, CancellationToken cancellationToken) =>
            Results.Ok(await db.AuditLogs.AsNoTracking().OrderByDescending(x => x.CreatedAtUtc).Take(200).ToListAsync(cancellationToken)));

        group.MapGet("/promotion-relations", async (AppDbContext db, CancellationToken cancellationToken) =>
            Results.Ok(await db.PromotionRelations.AsNoTracking().OrderByDescending(x => x.BoundAtUtc).ToListAsync(cancellationToken)));

        group.MapGet("/announcements", async (AppDbContext db, CancellationToken cancellationToken) =>
            Results.Ok(await db.Announcements.AsNoTracking().OrderByDescending(x => x.CreatedAtUtc).ToListAsync(cancellationToken)));
        group.MapPost("/announcements", async (AnnouncementRequest request, AppDbContext db, CancellationToken cancellationToken) =>
        {
            var item = new Announcement { Title = request.Title.Trim(), Content = request.Content, IsPublished = request.IsPublished };
            db.Announcements.Add(item);
            await SaveAuditAsync(db, "announcement.create", "Announcement", item.Id, item.Title, cancellationToken);
            return Results.Created($"/api/v1/admin/announcements/{item.Id}", item);
        });

        group.MapGet("/banners", async (AppDbContext db, CancellationToken cancellationToken) =>
            Results.Ok(await db.Banners.AsNoTracking().OrderBy(x => x.SortOrder).ToListAsync(cancellationToken)));
        group.MapPost("/banners", async (BannerRequest request, AppDbContext db, CancellationToken cancellationToken) =>
        {
            var item = new Banner { Title = request.Title.Trim(), ImageUrl = request.ImageUrl, LinkUrl = request.LinkUrl, SortOrder = request.SortOrder, IsEnabled = true };
            db.Banners.Add(item);
            await SaveAuditAsync(db, "banner.create", "Banner", item.Id, item.Title, cancellationToken);
            return Results.Created($"/api/v1/admin/banners/{item.Id}", item);
        });

        group.MapGet("/faqs", async (AppDbContext db, CancellationToken cancellationToken) =>
            Results.Ok(await db.Faqs.AsNoTracking().OrderBy(x => x.SortOrder).ToListAsync(cancellationToken)));
        group.MapPost("/faqs", async (FaqRequest request, AppDbContext db, CancellationToken cancellationToken) =>
        {
            var item = new Faq { Question = request.Question.Trim(), Answer = request.Answer, SortOrder = request.SortOrder, IsEnabled = true };
            db.Faqs.Add(item);
            await SaveAuditAsync(db, "faq.create", "Faq", item.Id, item.Question, cancellationToken);
            return Results.Created($"/api/v1/admin/faqs/{item.Id}", item);
        });

        group.MapGet("/customer-service", async (AppDbContext db, CancellationToken cancellationToken) =>
            Results.Ok(await db.CustomerServiceSettings.AsNoTracking().FirstAsync(cancellationToken)));
        group.MapPut("/customer-service", async (CustomerServiceRequest request, AppDbContext db, CancellationToken cancellationToken) =>
        {
            var item = await db.CustomerServiceSettings.FirstAsync(cancellationToken);
            item.WeChatId = request.WeChatId.Trim();
            item.QrCodeUrl = request.QrCodeUrl;
            item.ServiceHours = request.ServiceHours;
            await SaveAuditAsync(db, "customer-service.update", "CustomerServiceSetting", item.Id, item.WeChatId, cancellationToken);
            return Results.NoContent();
        });

        group.MapGet("/admin-users", async (AppDbContext db, CancellationToken cancellationToken) =>
            Results.Ok(await db.AdminUsers.AsNoTracking().Select(x => new { x.Id, x.Username, x.DisplayName, x.RoleCode, x.IsEnabled, x.CreatedAtUtc }).ToListAsync(cancellationToken)));
        group.MapGet("/roles", async (AppDbContext db, CancellationToken cancellationToken) =>
            Results.Ok(await db.Roles.AsNoTracking().ToListAsync(cancellationToken)));
        group.MapGet("/permissions", async (AppDbContext db, CancellationToken cancellationToken) =>
            Results.Ok(await db.Permissions.AsNoTracking().ToListAsync(cancellationToken)));

        return app;
    }

    private static void ApplyArticle(Article item, ArticleRequest request)
    {
        item.CategoryId = request.CategoryId;
        item.Title = request.Title.Trim();
        item.Slug = request.Slug.Trim();
        item.AuthorName = request.AuthorName.Trim();
        item.AuthorAvatarUrl = request.AuthorAvatarUrl ?? string.Empty;
        item.Summary = request.Summary;
        item.PreviewHtml = request.PreviewHtml;
        item.ContentHtml = request.ContentHtml;
        item.Price = request.Price;
        item.Status = request.Status;
        item.IsHot = request.IsHot;
        item.PublishedAtUtc = request.Status == "published" ? item.PublishedAtUtc ?? DateTime.UtcNow : null;
        item.UpdatedAtUtc = DateTime.UtcNow;
    }

    private static async Task SaveAuditAsync(AppDbContext db, string action, string resourceType, Guid resourceId, string detail, CancellationToken cancellationToken)
    {
        db.AuditLogs.Add(new AuditLog { Action = action, ResourceType = resourceType, ResourceId = resourceId.ToString(), Detail = detail });
        await db.SaveChangesAsync(cancellationToken);
    }

    public sealed record UpdateStatusRequest(bool Enabled);
    public sealed record CategoryRequest(string Name, string Slug, int SortOrder);
    public sealed record ArticleRequest(Guid CategoryId, string Title, string Slug, string AuthorName, string? AuthorAvatarUrl, string Summary, string PreviewHtml, string ContentHtml, decimal Price, string Status, bool IsHot);
    public sealed record AlbumRequest(string Name, string Description, string? CoverUrl, decimal Price, int ValidityDays, string Status, Guid[] ArticleIds);
    public sealed record ReviewWithdrawalRequest(string Status, string? Note);
    public sealed record CommissionSettingRequest(decimal Rate, decimal MinimumWithdrawalAmount);
    public sealed record AnnouncementRequest(string Title, string Content, bool IsPublished);
    public sealed record BannerRequest(string Title, string ImageUrl, string LinkUrl, int SortOrder);
    public sealed record FaqRequest(string Question, string Answer, int SortOrder);
    public sealed record CustomerServiceRequest(string WeChatId, string QrCodeUrl, string ServiceHours);
}
