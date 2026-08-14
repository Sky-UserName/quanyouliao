using Microsoft.EntityFrameworkCore;
using QuanYouLiao.Api.Infrastructure;

namespace QuanYouLiao.Api.Modules.Operations;

public static class OperationsEndpoints
{
    public static IEndpointRouteBuilder MapOperationsEndpoints(this IEndpointRouteBuilder app)
    {
        var group = app.MapGroup("/api/v1/operations").WithTags("Operations");

        group.MapGet("/home", async (AppDbContext db, CancellationToken cancellationToken) =>
        {
            var banners = await db.Banners.AsNoTracking().Where(x => x.IsEnabled).OrderBy(x => x.SortOrder)
                .Select(x => new { x.Id, x.Title, x.ImageUrl, x.LinkUrl }).ToListAsync(cancellationToken);
            var announcements = await db.Announcements.AsNoTracking().Where(x => x.IsPublished).OrderByDescending(x => x.CreatedAtUtc)
                .Select(x => new { x.Id, x.Title, x.Content }).Take(5).ToListAsync(cancellationToken);
            return Results.Ok(new { banners, announcements });
        });

        group.MapGet("/faqs", async (AppDbContext db, CancellationToken cancellationToken) =>
        {
            var rows = await db.Faqs.AsNoTracking().Where(x => x.IsEnabled).OrderBy(x => x.SortOrder)
                .Select(x => new { x.Id, x.Question, x.Answer }).ToListAsync(cancellationToken);
            return Results.Ok(rows);
        });

        group.MapGet("/customer-service", async (AppDbContext db, CancellationToken cancellationToken) =>
        {
            var setting = await db.CustomerServiceSettings.AsNoTracking().FirstOrDefaultAsync(cancellationToken);
            return setting is null
                ? Results.NotFound()
                : Results.Ok(new { setting.WeChatId, setting.QrCodeUrl, setting.ServiceHours });
        });

        return app;
    }
}

