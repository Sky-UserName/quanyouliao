using Ganss.Xss;
using Microsoft.EntityFrameworkCore;
using QuanYouLiao.Api.Domain;
using QuanYouLiao.Api.Infrastructure;

namespace QuanYouLiao.Api.Modules.Admin;

public static class AdminEndpoints
{
    private static readonly HtmlSanitizer ContentSanitizer = new();

    public static IEndpointRouteBuilder MapAdminEndpoints(this IEndpointRouteBuilder app)
    {
        var group = app.MapGroup("/api/v1/admin")
            .RequireAuthorization(policy => policy.RequireRole("super-admin"))
            .WithTags("Admin");

        var channelConfigurations = group.MapGroup("/channel-configurations")
            .RequireAuthorization(policy => policy.RequireRole("super-admin"));

        group.MapPost("/uploads/content-image", async (HttpContext context, IWebHostEnvironment environment, CancellationToken cancellationToken) =>
        {
            if (!context.Request.HasFormContentType) return Results.BadRequest(new { message = "请选择图片。" });
            var form = await context.Request.ReadFormAsync(cancellationToken);
            var file = form.Files.GetFile("file");
            if (file is null || file.Length == 0) return Results.BadRequest(new { message = "请选择图片。" });
            if (file.Length > 8 * 1024 * 1024) return Results.BadRequest(new { message = "图片不能超过 8MB。" });
            var extension = Path.GetExtension(file.FileName).ToLowerInvariant();
            var allowed = new[] { ".jpg", ".jpeg", ".png", ".gif", ".webp" };
            if (!allowed.Contains(extension) || !file.ContentType.StartsWith("image/", StringComparison.OrdinalIgnoreCase)) return Results.BadRequest(new { message = "仅支持 JPG、PNG、GIF 或 WEBP 图片。" });
            var relativeDirectory = Path.Combine("uploads", "content", DateTime.UtcNow.ToString("yyyyMM"));
            var directory = Path.Combine(environment.WebRootPath ?? Path.Combine(environment.ContentRootPath, "wwwroot"), relativeDirectory);
            Directory.CreateDirectory(directory);
            var fileName = $"{Guid.NewGuid():N}{extension}";
            await using (var stream = File.Create(Path.Combine(directory, fileName))) await file.CopyToAsync(stream, cancellationToken);
            var url = $"{context.Request.Scheme}://{context.Request.Host}/uploads/content/{DateTime.UtcNow:yyyyMM}/{fileName}";
            return Results.Ok(new { url });
        });

        channelConfigurations.MapGet("/", async (
            AppDbContext db,
            ChannelConfigurationProtector protector,
            CancellationToken cancellationToken) =>
        {
            var configurations = await db.ChannelConfigurations.AsNoTracking()
                .OrderBy(x => x.SortOrder)
                .ToListAsync(cancellationToken);
            var configurationIds = configurations.Select(x => x.Id).ToArray();
            var items = await db.ChannelConfigurationItems.AsNoTracking()
                .Where(x => configurationIds.Contains(x.ChannelConfigurationId))
                .OrderBy(x => x.SortOrder)
                .ToListAsync(cancellationToken);

            return Results.Ok(configurations.Select(configuration => new
            {
                configuration.Code,
                configuration.Name,
                configuration.Description,
                configuration.IsEnabled,
                configuration.UpdatedAtUtc,
                items = items.Where(x => x.ChannelConfigurationId == configuration.Id).Select(item =>
                {
                    var hasValue = protector.HasUsableValue(item);
                    return new
                    {
                        item.Key,
                        item.Label,
                        value = item.IsSecret ? string.Empty : item.Value,
                        item.IsSecret,
                        item.IsRequired,
                        hasValue,
                        maskedValue = item.IsSecret && hasValue ? "••••••••" : string.Empty
                    };
                })
            }));
        });

        channelConfigurations.MapPut("/{code}", async (
            string code,
            SaveChannelConfigurationRequest request,
            AppDbContext db,
            ChannelConfigurationProtector protector,
            CancellationToken cancellationToken) =>
        {
            var configuration = await db.ChannelConfigurations.FirstOrDefaultAsync(x => x.Code == code, cancellationToken);
            if (configuration is null) return Results.NotFound();

            var items = await db.ChannelConfigurationItems
                .Where(x => x.ChannelConfigurationId == configuration.Id)
                .ToDictionaryAsync(x => x.Key, cancellationToken);
            var values = request.Values ?? [];
            var unknownKeys = values.Keys.Where(key => !items.ContainsKey(key)).ToArray();
            if (unknownKeys.Length > 0)
            {
                return Results.BadRequest(new { message = "包含未知配置项。", keys = unknownKeys });
            }

            var updatedKeys = new List<string>();
            foreach (var (key, rawValue) in values)
            {
                var item = items[key];
                if (item.IsSecret && string.IsNullOrWhiteSpace(rawValue)) continue;

                var value = rawValue?.Trim() ?? string.Empty;
                item.Value = protector.Encode(value, item.IsSecret);
                item.UpdatedAtUtc = DateTime.UtcNow;
                updatedKeys.Add(key);
            }

            configuration.UpdatedAtUtc = DateTime.UtcNow;
            await SaveAuditAsync(
                db,
                "channel-configuration.update",
                "ChannelConfiguration",
                configuration.Id,
                $"{configuration.Code}:{string.Join(',', updatedKeys)}",
                cancellationToken);
            return Results.NoContent();
        });

        channelConfigurations.MapPut("/{code}/status", async (
            string code,
            UpdateStatusRequest request,
            AppDbContext db,
            ChannelConfigurationProtector protector,
            CancellationToken cancellationToken) =>
        {
            var configuration = await db.ChannelConfigurations.FirstOrDefaultAsync(x => x.Code == code, cancellationToken);
            if (configuration is null) return Results.NotFound();

            if (request.Enabled)
            {
                var items = await db.ChannelConfigurationItems
                    .Where(x => x.ChannelConfigurationId == configuration.Id)
                    .ToListAsync(cancellationToken);
                var missingFields = items
                    .Where(x => x.IsRequired && !protector.HasUsableValue(x))
                    .Select(x => x.Label)
                    .ToArray();
                if (missingFields.Length > 0)
                {
                    return Results.BadRequest(new { message = "请先完成必填配置。", missingFields });
                }
            }

            configuration.IsEnabled = request.Enabled;
            configuration.UpdatedAtUtc = DateTime.UtcNow;
            await SaveAuditAsync(
                db,
                request.Enabled ? "channel-configuration.enable" : "channel-configuration.disable",
                "ChannelConfiguration",
                configuration.Id,
                configuration.Code,
                cancellationToken);
            return Results.NoContent();
        });

        group.MapGet("/dashboard", async (AppDbContext db, CancellationToken cancellationToken) =>
        {
            var today = DateTime.UtcNow.Date;
            var revenue = await db.Orders.Where(x => x.Status == "paid" && x.PaymentMethod != "balance").SumAsync(x => (decimal?)x.TotalAmount, cancellationToken) ?? 0;
            var todayRevenue = await db.Orders.Where(x => x.Status == "paid" && x.PaymentMethod != "balance" && x.PaidAtUtc >= today).SumAsync(x => (decimal?)x.TotalAmount, cancellationToken) ?? 0;
            return Results.Ok(new
            {
                users = await db.Users.CountAsync(cancellationToken),
                articles = await db.Articles.CountAsync(x => x.Status == "published", cancellationToken),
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
                query = query.Where(x => x.Nickname.Contains(keyword) || x.PhoneNumber.Contains(keyword) || (x.ReferralCode != null && x.ReferralCode.Contains(keyword)));
            }
            var total = await query.CountAsync(cancellationToken);
            var items = await query.OrderByDescending(x => x.CreatedAtUtc).Skip((pageNumber - 1) * size).Take(size)
                .Select(x => new { x.Id, x.Nickname, x.AvatarUrl, x.PhoneNumber, x.UserLevel, x.Tags, x.ReferralCode, x.IsEnabled, x.CreatedAtUtc })
                .ToListAsync(cancellationToken);
            return Results.Ok(new { page = pageNumber, pageSize = size, total, items });
        });

        group.MapGet("/users/{id:guid}", async (Guid id, AppDbContext db, CancellationToken cancellationToken) =>
        {
            var user = await db.Users.AsNoTracking().FirstOrDefaultAsync(x => x.Id == id, cancellationToken);
            if (user is null) return Results.NotFound();
            var wallet = await db.WalletAccounts.AsNoTracking().FirstOrDefaultAsync(x => x.UserId == id, cancellationToken);
            var orders = await db.Orders.AsNoTracking().Where(x => x.UserId == id).OrderByDescending(x => x.CreatedAtUtc).Take(20)
                .Select(x => new { x.OrderNo, x.TotalAmount, x.Status, x.PaymentMethod, x.CreatedAtUtc, x.PaidAtUtc }).ToListAsync(cancellationToken);
            var transactions = await db.WalletTransactions.AsNoTracking().Where(x => x.UserId == id).OrderByDescending(x => x.CreatedAtUtc).Take(20)
                .Select(x => new { x.TransactionNo, x.Type, x.Amount, x.BalanceAfter, x.Description, x.CreatedAtUtc }).ToListAsync(cancellationToken);
            return Results.Ok(new { user.Id, user.Nickname, user.AvatarUrl, user.PhoneNumber, user.UserLevel, user.Tags, user.ReferralCode, user.IsEnabled, user.CreatedAtUtc, wallet, orders, transactions });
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

        group.MapPut("/users/{id:guid}", async (Guid id, UpdateUserRequest request, AppDbContext db, CancellationToken cancellationToken) =>
        {
            var user = await db.Users.FindAsync([id], cancellationToken);
            if (user is null) return Results.NotFound();
            user.Nickname = request.Nickname.Trim();
            user.PhoneNumber = request.PhoneNumber?.Trim() ?? string.Empty;
            user.UserLevel = string.IsNullOrWhiteSpace(request.UserLevel) ? "普通用户" : request.UserLevel.Trim();
            user.Tags = request.Tags?.Trim() ?? string.Empty;
            user.UpdatedAtUtc = DateTime.UtcNow;
            await SaveAuditAsync(db, "user.update", "User", user.Id, user.Nickname, cancellationToken);
            return Results.NoContent();
        });

        group.MapGet("/categories", async (AppDbContext db, CancellationToken cancellationToken) =>
            Results.Ok(await db.LotteryCategories.AsNoTracking().OrderBy(x => x.SortOrder).ToListAsync(cancellationToken)));

        group.MapPost("/categories", async (CategoryRequest request, AppDbContext db, CancellationToken cancellationToken) =>
        {
            if (string.IsNullOrWhiteSpace(request.Name) || string.IsNullOrWhiteSpace(request.Slug)) return Results.BadRequest(new { message = "名称和标识不能为空。" });
            if (await db.LotteryCategories.AnyAsync(x => x.Slug == request.Slug.Trim(), cancellationToken)) return Results.Conflict(new { message = "分类标识已存在。" });
            var item = new LotteryCategory { Name = request.Name.Trim(), Slug = request.Slug.Trim(), SortOrder = request.SortOrder, IsEnabled = request.IsEnabled };
            db.LotteryCategories.Add(item);
            await SaveAuditAsync(db, "category.create", "LotteryCategory", item.Id, item.Name, cancellationToken);
            return Results.Created($"/api/v1/admin/categories/{item.Id}", item);
        });
        group.MapPut("/categories/{id:guid}", async (Guid id, CategoryRequest request, AppDbContext db, CancellationToken cancellationToken) =>
        {
            var item = await db.LotteryCategories.FindAsync([id], cancellationToken);
            if (item is null) return Results.NotFound();
            if (string.IsNullOrWhiteSpace(request.Name) || string.IsNullOrWhiteSpace(request.Slug)) return Results.BadRequest(new { message = "名称和标识不能为空。" });
            if (await db.LotteryCategories.AnyAsync(x => x.Id != id && x.Slug == request.Slug.Trim(), cancellationToken)) return Results.Conflict(new { message = "分类标识已存在。" });
            item.Name = request.Name.Trim(); item.Slug = request.Slug.Trim(); item.SortOrder = request.SortOrder; item.IsEnabled = request.IsEnabled; item.UpdatedAtUtc = DateTime.UtcNow;
            await SaveAuditAsync(db, "category.update", "LotteryCategory", item.Id, item.Name, cancellationToken);
            return Results.NoContent();
        });
        group.MapDelete("/categories/{id:guid}", async (Guid id, AppDbContext db, CancellationToken cancellationToken) =>
        {
            var item = await db.LotteryCategories.FindAsync([id], cancellationToken);
            if (item is null) return Results.NotFound();
            if (await db.Articles.AnyAsync(x => x.CategoryId == id, cancellationToken)) return Results.Conflict(new { message = "该彩种仍有关联文章，不能删除。" });
            db.LotteryCategories.Remove(item); await SaveAuditAsync(db, "category.delete", "LotteryCategory", id, item.Name, cancellationToken); return Results.NoContent();
        });

        group.MapGet("/articles", async (string? keyword, string? status, AppDbContext db, CancellationToken cancellationToken) =>
        {
            var query = db.Articles.AsNoTracking();
            if (!string.IsNullOrWhiteSpace(keyword)) query = query.Where(x => x.Title.Contains(keyword));
            if (!string.IsNullOrWhiteSpace(status)) query = query.Where(x => x.Status == status);
            var rows = await query.OrderByDescending(x => x.CreatedAtUtc)
                .Select(x => new { x.Id, x.CategoryId, x.Title, x.Slug, x.Summary, x.PreviewHtml, x.ContentHtml, x.PurchaseGuide, x.PurchaseNotice, x.Price, x.Status, x.IsHot, x.ViewCount, x.PurchaseCount, x.PublishedAtUtc, x.CreatedAtUtc, x.UpdatedAtUtc })
                .ToListAsync(cancellationToken);
            return Results.Ok(rows);
        });

        group.MapPost("/articles", async (ArticleRequest request, AppDbContext db, CancellationToken cancellationToken) =>
        {
            var validationError = await ValidateArticleAsync(request, null, db, cancellationToken);
            if (validationError is not null) return Results.BadRequest(new { message = validationError });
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
            var validationError = await ValidateArticleAsync(request, id, db, cancellationToken);
            if (validationError is not null) return Results.BadRequest(new { message = validationError });
            ApplyArticle(item, request);
            var product = await db.ContentProducts.FirstAsync(x => x.ProductType == "article" && x.ReferenceId == id, cancellationToken);
            product.Name = item.Title;
            product.Price = item.Price;
            await SaveAuditAsync(db, "article.update", "Article", item.Id, item.Title, cancellationToken);
            return Results.NoContent();
        });
        group.MapDelete("/articles/{id:guid}", async (Guid id, AppDbContext db, CancellationToken cancellationToken) =>
        {
            var item = await db.Articles.FindAsync([id], cancellationToken);
            if (item is null) return Results.NotFound();
            var product = await db.ContentProducts.FirstOrDefaultAsync(x => x.ProductType == "article" && x.ReferenceId == id, cancellationToken);
            if (product is not null && await db.OrderItems.AnyAsync(x => x.ProductId == product.Id, cancellationToken)) return Results.Conflict(new { message = "已有订单的文章不能删除，请改为草稿。" });
            if (product is not null) db.ContentProducts.Remove(product);
            db.Articles.Remove(item); await SaveAuditAsync(db, "article.delete", "Article", id, item.Title, cancellationToken); return Results.NoContent();
        });

        group.MapGet("/albums", async (AppDbContext db, CancellationToken cancellationToken) =>
        {
            var albums = await db.Albums.AsNoTracking().OrderByDescending(x => x.CreatedAtUtc).ToListAsync(cancellationToken);
            var links = await db.AlbumArticles.AsNoTracking().OrderBy(x => x.SortOrder).ToListAsync(cancellationToken);
            return Results.Ok(albums.Select(x => new { x.Id, x.Name, x.Description, x.CoverUrl, x.Price, x.ValidityDays, x.Status, x.CreatedAtUtc, x.UpdatedAtUtc, articleIds = links.Where(link => link.AlbumId == x.Id).Select(link => link.ArticleId).ToArray() }));
        });

        group.MapPost("/albums", async (AlbumRequest request, AppDbContext db, CancellationToken cancellationToken) =>
        {
            var validationError = await ValidateAlbumAsync(request, db, cancellationToken);
            if (validationError is not null) return Results.BadRequest(new { message = validationError });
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
            foreach (var (articleId, index) in (request.ArticleIds ?? []).Distinct().Select((value, index) => (value, index)))
            {
                db.AlbumArticles.Add(new AlbumArticle { AlbumId = album.Id, ArticleId = articleId, SortOrder = index + 1 });
            }
            await SaveAuditAsync(db, "album.create", "Album", album.Id, album.Name, cancellationToken);
            return Results.Created($"/api/v1/admin/albums/{album.Id}", album);
        });
        group.MapPut("/albums/{id:guid}", async (Guid id, AlbumRequest request, AppDbContext db, CancellationToken cancellationToken) =>
        {
            var album = await db.Albums.FindAsync([id], cancellationToken);
            if (album is null) return Results.NotFound();
            var validationError = await ValidateAlbumAsync(request, db, cancellationToken);
            if (validationError is not null) return Results.BadRequest(new { message = validationError });
            album.Name = request.Name.Trim(); album.Description = request.Description; album.CoverUrl = request.CoverUrl ?? string.Empty; album.Price = request.Price; album.ValidityDays = request.ValidityDays; album.Status = request.Status; album.UpdatedAtUtc = DateTime.UtcNow;
            var product = await db.ContentProducts.FirstAsync(x => x.ProductType == "album" && x.ReferenceId == id, cancellationToken);
            product.Name = album.Name; product.Price = album.Price; product.ValidityDays = album.ValidityDays; product.IsEnabled = request.Status == "published";
            var links = await db.AlbumArticles.Where(x => x.AlbumId == id).ToListAsync(cancellationToken); db.AlbumArticles.RemoveRange(links);
            foreach (var (articleId, index) in (request.ArticleIds ?? []).Distinct().Select((value, index) => (value, index))) db.AlbumArticles.Add(new AlbumArticle { AlbumId = id, ArticleId = articleId, SortOrder = index + 1 });
            await SaveAuditAsync(db, "album.update", "Album", id, album.Name, cancellationToken); return Results.NoContent();
        });
        group.MapDelete("/albums/{id:guid}", async (Guid id, AppDbContext db, CancellationToken cancellationToken) =>
        {
            var album = await db.Albums.FindAsync([id], cancellationToken); if (album is null) return Results.NotFound();
            var product = await db.ContentProducts.FirstOrDefaultAsync(x => x.ProductType == "album" && x.ReferenceId == id, cancellationToken);
            if (product is not null && await db.OrderItems.AnyAsync(x => x.ProductId == product.Id, cancellationToken)) return Results.Conflict(new { message = "已有订单的专辑不能删除，请改为草稿。" });
            if (product is not null) db.ContentProducts.Remove(product); db.AlbumArticles.RemoveRange(await db.AlbumArticles.Where(x => x.AlbumId == id).ToListAsync(cancellationToken)); db.Albums.Remove(album);
            await SaveAuditAsync(db, "album.delete", "Album", id, album.Name, cancellationToken); return Results.NoContent();
        });

        group.MapGet("/orders", async (string? keyword, string? status, string? paymentMethod, int? page, int? pageSize, AppDbContext db, CancellationToken cancellationToken) =>
        {
            var pageNumber = Math.Max(1, page ?? 1); var size = Math.Clamp(pageSize ?? 20, 1, 100);
            var query = db.Orders.AsNoTracking();
            if (!string.IsNullOrWhiteSpace(status)) query = query.Where(x => x.Status == status);
            if (!string.IsNullOrWhiteSpace(paymentMethod)) query = query.Where(x => x.PaymentMethod == paymentMethod);
            if (!string.IsNullOrWhiteSpace(keyword)) query = query.Where(x => x.OrderNo.Contains(keyword) || (x.ProviderTransactionId != null && x.ProviderTransactionId.Contains(keyword)));
            var total = await query.CountAsync(cancellationToken);
            var items = await query.OrderByDescending(x => x.CreatedAtUtc).Skip((pageNumber - 1) * size).Take(size)
                .Select(x => new { x.Id, x.OrderNo, x.UserId, x.TotalAmount, x.Status, x.PaymentMethod, x.ProviderTransactionId, x.PaidAtUtc, x.CreatedAtUtc })
                .ToListAsync(cancellationToken);
            return Results.Ok(new { page = pageNumber, pageSize = size, total, items });
        });
        group.MapGet("/orders/{orderNo}", async (string orderNo, AppDbContext db, CancellationToken cancellationToken) =>
        {
            var order = await db.Orders.AsNoTracking().FirstOrDefaultAsync(x => x.OrderNo == orderNo, cancellationToken); if (order is null) return Results.NotFound();
            var items = await db.OrderItems.AsNoTracking().Where(x => x.OrderId == order.Id).ToListAsync(cancellationToken); return Results.Ok(new { order.Id, order.OrderNo, order.UserId, order.TotalAmount, order.Status, order.PaymentMethod, order.ProviderTransactionId, order.PaidAtUtc, order.CreatedAtUtc, items });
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
            if (request.Status is not ("approved" or "rejected" or "paid")) return Results.BadRequest(new { message = "状态不正确。" });
            if (item.Status == "pending" && request.Status == "paid") return Results.Conflict(new { message = "请先审核通过后再标记已打款。" });
            if (item.Status != "pending" && !(item.Status == "approved" && request.Status == "paid"))
                return Results.Conflict(new { message = "该申请已处理。" });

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

        group.MapGet("/recharge-plans", async (AppDbContext db, CancellationToken cancellationToken) =>
            Results.Ok(await db.RechargePlans.AsNoTracking().OrderBy(x => x.SortOrder).ToListAsync(cancellationToken)));
        group.MapPost("/recharge-plans", async (RechargePlanRequest request, AppDbContext db, CancellationToken cancellationToken) =>
        {
            if (request.Amount <= 0) return Results.BadRequest(new { message = "充值金额必须大于 0。" });
            var item = new RechargePlan { Amount = request.Amount, SortOrder = request.SortOrder, IsEnabled = request.IsEnabled };
            db.RechargePlans.Add(item); await SaveAuditAsync(db, "recharge-plan.create", "RechargePlan", item.Id, item.Amount.ToString("0.00"), cancellationToken); return Results.Created($"/api/v1/admin/recharge-plans/{item.Id}", item);
        });
        group.MapPut("/recharge-plans/{id:guid}", async (Guid id, RechargePlanRequest request, AppDbContext db, CancellationToken cancellationToken) =>
        {
            var item = await db.RechargePlans.FindAsync([id], cancellationToken); if (item is null) return Results.NotFound();
            if (request.Amount <= 0) return Results.BadRequest(new { message = "充值金额必须大于 0。" });
            item.Amount = request.Amount; item.SortOrder = request.SortOrder; item.IsEnabled = request.IsEnabled; item.UpdatedAtUtc = DateTime.UtcNow; await SaveAuditAsync(db, "recharge-plan.update", "RechargePlan", id, item.Amount.ToString("0.00"), cancellationToken); return Results.NoContent();
        });
        group.MapDelete("/recharge-plans/{id:guid}", async (Guid id, AppDbContext db, CancellationToken cancellationToken) =>
        {
            var item = await db.RechargePlans.FindAsync([id], cancellationToken); if (item is null) return Results.NotFound(); db.RechargePlans.Remove(item); await SaveAuditAsync(db, "recharge-plan.delete", "RechargePlan", id, item.Amount.ToString("0.00"), cancellationToken); return Results.NoContent();
        });

        group.MapGet("/finance", async (DateTime? from, DateTime? to, AppDbContext db, CancellationToken cancellationToken) =>
        {
            var start = from?.ToUniversalTime() ?? DateTime.UnixEpoch; var end = to?.ToUniversalTime() ?? DateTime.UtcNow.AddDays(1);
            var orders = db.Orders.AsNoTracking().Where(x => x.Status == "paid" && x.PaidAtUtc >= start && x.PaidAtUtc < end);
            var rows = await orders.GroupBy(x => x.PaymentMethod).Select(x => new { paymentMethod = x.Key, orderCount = x.Count(), amount = x.Sum(y => y.TotalAmount) }).ToListAsync(cancellationToken);
            var recharge = await db.OrderItems.AsNoTracking().Where(x => x.ProductType == "recharge").Join(db.Orders, item => item.OrderId, order => order.Id, (item, order) => new { item, order }).Where(x => x.order.Status == "paid" && x.order.PaidAtUtc >= start && x.order.PaidAtUtc < end).SumAsync(x => (decimal?)x.item.UnitPrice, cancellationToken) ?? 0;
            var commission = await db.CommissionLedgers.AsNoTracking().Where(x => x.CreatedAtUtc >= start && x.CreatedAtUtc < end).SumAsync(x => (decimal?)x.CommissionAmount, cancellationToken) ?? 0;
            return Results.Ok(new { from = start, to = end, orderCount = await orders.CountAsync(cancellationToken), revenue = await orders.SumAsync(x => (decimal?)x.TotalAmount, cancellationToken) ?? 0, recharge, commission, byPaymentMethod = rows });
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
        group.MapPut("/announcements/{id:guid}", async (Guid id, AnnouncementRequest request, AppDbContext db, CancellationToken cancellationToken) => { var item = await db.Announcements.FindAsync([id], cancellationToken); if (item is null) return Results.NotFound(); item.Title = request.Title.Trim(); item.Content = request.Content; item.IsPublished = request.IsPublished; item.UpdatedAtUtc = DateTime.UtcNow; await SaveAuditAsync(db, "announcement.update", "Announcement", id, item.Title, cancellationToken); return Results.NoContent(); });
        group.MapDelete("/announcements/{id:guid}", async (Guid id, AppDbContext db, CancellationToken cancellationToken) => { var item = await db.Announcements.FindAsync([id], cancellationToken); if (item is null) return Results.NotFound(); db.Announcements.Remove(item); await SaveAuditAsync(db, "announcement.delete", "Announcement", id, item.Title, cancellationToken); return Results.NoContent(); });

        group.MapGet("/banners", async (AppDbContext db, CancellationToken cancellationToken) =>
            Results.Ok(await db.Banners.AsNoTracking().OrderBy(x => x.SortOrder).ToListAsync(cancellationToken)));
        group.MapPost("/banners", async (BannerRequest request, AppDbContext db, CancellationToken cancellationToken) =>
        {
            var item = new Banner { Title = request.Title.Trim(), ImageUrl = request.ImageUrl, LinkUrl = request.LinkUrl, SortOrder = request.SortOrder, IsEnabled = true };
            db.Banners.Add(item);
            await SaveAuditAsync(db, "banner.create", "Banner", item.Id, item.Title, cancellationToken);
            return Results.Created($"/api/v1/admin/banners/{item.Id}", item);
        });
        group.MapPut("/banners/{id:guid}", async (Guid id, BannerRequest request, AppDbContext db, CancellationToken cancellationToken) => { var item = await db.Banners.FindAsync([id], cancellationToken); if (item is null) return Results.NotFound(); item.Title = request.Title.Trim(); item.ImageUrl = request.ImageUrl; item.LinkUrl = request.LinkUrl; item.SortOrder = request.SortOrder; item.IsEnabled = request.IsEnabled; item.UpdatedAtUtc = DateTime.UtcNow; await SaveAuditAsync(db, "banner.update", "Banner", id, item.Title, cancellationToken); return Results.NoContent(); });
        group.MapDelete("/banners/{id:guid}", async (Guid id, AppDbContext db, CancellationToken cancellationToken) => { var item = await db.Banners.FindAsync([id], cancellationToken); if (item is null) return Results.NotFound(); db.Banners.Remove(item); await SaveAuditAsync(db, "banner.delete", "Banner", id, item.Title, cancellationToken); return Results.NoContent(); });

        group.MapGet("/faqs", async (AppDbContext db, CancellationToken cancellationToken) =>
            Results.Ok(await db.Faqs.AsNoTracking().OrderBy(x => x.SortOrder).ToListAsync(cancellationToken)));
        group.MapPost("/faqs", async (FaqRequest request, AppDbContext db, CancellationToken cancellationToken) =>
        {
            var item = new Faq { Question = request.Question.Trim(), Answer = request.Answer, SortOrder = request.SortOrder, IsEnabled = true };
            db.Faqs.Add(item);
            await SaveAuditAsync(db, "faq.create", "Faq", item.Id, item.Question, cancellationToken);
            return Results.Created($"/api/v1/admin/faqs/{item.Id}", item);
        });
        group.MapPut("/faqs/{id:guid}", async (Guid id, FaqRequest request, AppDbContext db, CancellationToken cancellationToken) => { var item = await db.Faqs.FindAsync([id], cancellationToken); if (item is null) return Results.NotFound(); item.Question = request.Question.Trim(); item.Answer = request.Answer; item.SortOrder = request.SortOrder; item.IsEnabled = request.IsEnabled; item.UpdatedAtUtc = DateTime.UtcNow; await SaveAuditAsync(db, "faq.update", "Faq", id, item.Question, cancellationToken); return Results.NoContent(); });
        group.MapDelete("/faqs/{id:guid}", async (Guid id, AppDbContext db, CancellationToken cancellationToken) => { var item = await db.Faqs.FindAsync([id], cancellationToken); if (item is null) return Results.NotFound(); db.Faqs.Remove(item); await SaveAuditAsync(db, "faq.delete", "Faq", id, item.Question, cancellationToken); return Results.NoContent(); });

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

        return app;
    }

    private static void ApplyArticle(Article item, ArticleRequest request)
    {
        item.CategoryId = request.CategoryId;
        item.Title = request.Title.Trim();
        item.Slug = request.Slug.Trim();
        item.AuthorName = "全有料平台";
        item.AuthorAvatarUrl = string.Empty;
        item.Summary = request.Summary;
        item.PreviewHtml = ContentSanitizer.Sanitize(request.PreviewHtml);
        item.ContentHtml = ContentSanitizer.Sanitize(request.ContentHtml);
        item.PurchaseGuide = ContentSanitizer.Sanitize(request.PurchaseGuide ?? string.Empty);
        item.PurchaseNotice = string.IsNullOrWhiteSpace(request.PurchaseNotice)
            ? "<p>本内容仅供理性参考，不构成任何保证。请确认内容价值后再继续支付。</p>"
            : ContentSanitizer.Sanitize(request.PurchaseNotice);
        item.Price = request.Price;
        item.Status = request.Status;
        item.IsHot = request.IsHot;
        item.PublishedAtUtc = request.Status == "published" ? item.PublishedAtUtc ?? DateTime.UtcNow : null;
        item.UpdatedAtUtc = DateTime.UtcNow;
    }

    private static async Task<string?> ValidateArticleAsync(ArticleRequest request, Guid? articleId, AppDbContext db, CancellationToken cancellationToken)
    {
        if (string.IsNullOrWhiteSpace(request.Title) || string.IsNullOrWhiteSpace(request.Slug)) return "标题和文章标识不能为空。";
        if (request.Price < 0) return "文章价格不能小于 0。";
        if (request.Status is not ("draft" or "published")) return "文章状态不正确。";
        if (!await db.LotteryCategories.AnyAsync(x => x.Id == request.CategoryId, cancellationToken)) return "所选分类不存在。";
        if (await db.Articles.AnyAsync(x => x.Id != articleId && x.Slug == request.Slug.Trim(), cancellationToken)) return "文章标识已存在。";
        return null;
    }

    private static async Task<string?> ValidateAlbumAsync(AlbumRequest request, AppDbContext db, CancellationToken cancellationToken)
    {
        if (string.IsNullOrWhiteSpace(request.Name)) return "专辑名称不能为空。";
        if (request.Price < 0) return "专辑价格不能小于 0。";
        if (request.ValidityDays <= 0) return "有效期必须大于 0 天。";
        if (request.Status is not ("draft" or "published")) return "专辑状态不正确。";
        var articleIds = (request.ArticleIds ?? []).Distinct().ToArray();
        if (articleIds.Length > 0 && await db.Articles.CountAsync(x => articleIds.Contains(x.Id), cancellationToken) != articleIds.Length) return "专辑中包含不存在的文章。";
        return null;
    }

    private static async Task SaveAuditAsync(AppDbContext db, string action, string resourceType, Guid resourceId, string detail, CancellationToken cancellationToken)
    {
        db.AuditLogs.Add(new AuditLog { Action = action, ResourceType = resourceType, ResourceId = resourceId.ToString(), Detail = detail });
        await db.SaveChangesAsync(cancellationToken);
    }

    public sealed record UpdateStatusRequest(bool Enabled);
    public sealed record CategoryRequest(string Name, string Slug, int SortOrder, bool IsEnabled = true);
    public sealed record UpdateUserRequest(string Nickname, string? PhoneNumber, string? UserLevel, string? Tags);
    public sealed record ArticleRequest(Guid CategoryId, string Title, string Slug, string Summary, string PreviewHtml, string ContentHtml, string? PurchaseGuide, string? PurchaseNotice, decimal Price, string Status, bool IsHot);
    public sealed record AlbumRequest(string Name, string Description, string? CoverUrl, decimal Price, int ValidityDays, string Status, Guid[]? ArticleIds);
    public sealed record ReviewWithdrawalRequest(string Status, string? Note);
    public sealed record CommissionSettingRequest(decimal Rate, decimal MinimumWithdrawalAmount);
    public sealed record RechargePlanRequest(decimal Amount, int SortOrder, bool IsEnabled = true);
    public sealed record AnnouncementRequest(string Title, string Content, bool IsPublished);
    public sealed record BannerRequest(string Title, string ImageUrl, string LinkUrl, int SortOrder, bool IsEnabled = true);
    public sealed record FaqRequest(string Question, string Answer, int SortOrder, bool IsEnabled = true);
    public sealed record CustomerServiceRequest(string WeChatId, string QrCodeUrl, string ServiceHours);
    public sealed record SaveChannelConfigurationRequest(Dictionary<string, string?>? Values);
}
