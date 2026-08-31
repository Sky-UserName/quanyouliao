using Microsoft.EntityFrameworkCore;
using QuanYouLiao.Api.Infrastructure;

namespace QuanYouLiao.Api.Modules.Content;

public static class ContentEndpoints
{
    public static IEndpointRouteBuilder MapContentEndpoints(this IEndpointRouteBuilder app)
    {
        var group = app.MapGroup("/api/v1/content").WithTags("Content");

        group.MapGet("/categories", async (AppDbContext db, CancellationToken cancellationToken) =>
        {
            var items = await db.LotteryCategories.AsNoTracking()
                .Where(x => x.IsEnabled)
                .OrderBy(x => x.SortOrder)
                .Select(x => new { x.Id, x.Name, x.Slug })
                .ToListAsync(cancellationToken);
            return Results.Ok(items);
        });

        group.MapGet("/articles", async (
            AppDbContext db,
            string? keyword,
            string? categoryId,
            string? sort,
            int? page,
            int? pageSize,
            CancellationToken cancellationToken) =>
        {
            var pageNumber = Math.Max(1, page ?? 1);
            var size = Math.Clamp(pageSize ?? 10, 1, 50);
            var query = db.Articles.AsNoTracking().Where(x => x.Status == "published");
            if (!string.IsNullOrWhiteSpace(keyword))
            {
                var term = keyword.Trim();
                query = query.Where(x => x.Title.Contains(term) || x.Summary.Contains(term));
            }
            if (Guid.TryParse(categoryId, out var parsedCategoryId))
            {
                query = query.Where(x => x.CategoryId == parsedCategoryId);
            }
            query = sort == "hot"
                ? query.OrderByDescending(x => x.IsHot).ThenByDescending(x => x.PurchaseCount)
                : query.OrderByDescending(x => x.PublishedAtUtc);

            var total = await query.CountAsync(cancellationToken);
            var rows = await query.Skip((pageNumber - 1) * size).Take(size)
                .Select(x => new
                {
                    x.Id,
                    x.CategoryId,
                    x.Title,
                    x.Summary,
                    x.Price,
                    x.IsHot,
                    x.ViewCount,
                    x.PurchaseCount,
                    x.PublishedAtUtc
                }).ToListAsync(cancellationToken);

            return Results.Ok(new { page = pageNumber, pageSize = size, total, items = rows });
        });

        group.MapGet("/articles/{id:guid}", async (Guid id, HttpContext context, AppDbContext db, CancellationToken cancellationToken) =>
        {
            var article = await db.Articles.FirstOrDefaultAsync(x => x.Id == id && x.Status == "published", cancellationToken);
            if (article is null)
            {
                return Results.NotFound();
            }

            var product = await db.ContentProducts.AsNoTracking()
                .FirstAsync(x => x.ProductType == "article" && x.ReferenceId == article.Id, cancellationToken);
            var userId = context.TryGetUserId();
            var unlocked = article.Price == 0;
            if (userId.HasValue && !unlocked)
            {
                unlocked = await db.Entitlements.AsNoTracking().AnyAsync(
                    x => x.UserId == userId && x.ProductId == product.Id &&
                         (x.ExpiresAtUtc == null || x.ExpiresAtUtc > DateTime.UtcNow),
                    cancellationToken);

                if (!unlocked)
                {
                    var albumIds = db.AlbumArticles.AsNoTracking()
                        .Where(x => x.ArticleId == article.Id)
                        .Select(x => x.AlbumId);
                    var albumProductIds = db.ContentProducts.AsNoTracking()
                        .Where(x => x.ProductType == "album" && albumIds.Contains(x.ReferenceId))
                        .Select(x => x.Id);
                    unlocked = await db.Entitlements.AsNoTracking().AnyAsync(
                        x => x.UserId == userId && albumProductIds.Contains(x.ProductId) &&
                             (x.ExpiresAtUtc == null || x.ExpiresAtUtc > DateTime.UtcNow),
                        cancellationToken);
                }
            }

            article.ViewCount += 1;
            await db.SaveChangesAsync(cancellationToken);

            return Results.Ok(new
            {
                article.Id,
                productId = product.Id,
                article.CategoryId,
                article.Title,
                article.Summary,
                article.PreviewHtml,
                contentHtml = unlocked ? article.ContentHtml : null,
                article.PurchaseGuide,
                article.PurchaseNotice,
                article.Price,
                article.ViewCount,
                article.PurchaseCount,
                article.PublishedAtUtc,
                isUnlocked = unlocked,
                disclaimer = "预测内容仅供参考，不构成任何保证，请理性参与、量力而行。"
            });
        });

        group.MapGet("/albums", async (AppDbContext db, CancellationToken cancellationToken) =>
        {
            var items = await db.Albums.AsNoTracking().Where(x => x.Status == "published")
                .OrderByDescending(x => x.CreatedAtUtc)
                .Select(x => new { x.Id, x.Name, x.Description, x.CoverUrl, x.Price, x.ValidityDays })
                .ToListAsync(cancellationToken);
            return Results.Ok(items);
        });

        group.MapGet("/albums/{id:guid}", async (Guid id, HttpContext context, AppDbContext db, CancellationToken cancellationToken) =>
        {
            var album = await db.Albums.AsNoTracking().FirstOrDefaultAsync(x => x.Id == id && x.Status == "published", cancellationToken);
            if (album is null)
            {
                return Results.NotFound();
            }
            var product = await db.ContentProducts.AsNoTracking()
                .FirstAsync(x => x.ProductType == "album" && x.ReferenceId == album.Id, cancellationToken);
            var articleIds = await db.AlbumArticles.AsNoTracking().Where(x => x.AlbumId == id)
                .OrderBy(x => x.SortOrder).Select(x => x.ArticleId).ToListAsync(cancellationToken);
            var articles = await db.Articles.AsNoTracking().Where(x => articleIds.Contains(x.Id))
                .Select(x => new { x.Id, x.Title, x.Summary, x.Price, x.PublishedAtUtc }).ToListAsync(cancellationToken);
            var userId = context.TryGetUserId();
            var entitlement = userId.HasValue
                ? await db.Entitlements.AsNoTracking()
                    .Where(x => x.UserId == userId && x.ProductId == product.Id &&
                                (x.ExpiresAtUtc == null || x.ExpiresAtUtc > DateTime.UtcNow))
                    .OrderByDescending(x => x.ExpiresAtUtc)
                    .Select(x => new { x.ExpiresAtUtc })
                    .FirstOrDefaultAsync(cancellationToken)
                : null;
            return Results.Ok(new
            {
                album.Id,
                productId = product.Id,
                album.Name,
                album.Description,
                album.CoverUrl,
                album.Price,
                album.ValidityDays,
                isUnlocked = entitlement is not null,
                expiresAtUtc = entitlement?.ExpiresAtUtc,
                articles
            });
        });

        group.MapGet("/purchased", async (HttpContext context, AppDbContext db, CancellationToken cancellationToken) =>
        {
            var userId = context.RequireUserId();
            var entitlements = await db.Entitlements.AsNoTracking()
                .Where(x => x.UserId == userId && (x.ExpiresAtUtc == null || x.ExpiresAtUtc > DateTime.UtcNow))
                .OrderByDescending(x => x.CreatedAtUtc)
                .ToListAsync(cancellationToken);
            var productIds = entitlements.Select(x => x.ProductId).ToArray();
            var products = await db.ContentProducts.AsNoTracking().Where(x => productIds.Contains(x.Id)).ToListAsync(cancellationToken);
            var result = entitlements.Select(e =>
            {
                var product = products.First(p => p.Id == e.ProductId);
                return new { product.Id, product.ProductType, product.ReferenceId, product.Name, product.Price, e.StartsAtUtc, e.ExpiresAtUtc };
            });
            return Results.Ok(result);
        }).RequireAuthorization();

        return app;
    }
}
