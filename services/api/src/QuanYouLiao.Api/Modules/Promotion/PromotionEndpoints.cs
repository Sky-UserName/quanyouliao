using Microsoft.EntityFrameworkCore;
using QuanYouLiao.Api.Domain;
using QuanYouLiao.Api.Infrastructure;

namespace QuanYouLiao.Api.Modules.Promotion;

public static class PromotionEndpoints
{
    public static IEndpointRouteBuilder MapPromotionEndpoints(this IEndpointRouteBuilder app)
    {
        var group = app.MapGroup("/api/v1/promotion").RequireAuthorization().WithTags("Promotion");

        group.MapGet("/overview", async (HttpContext context, AppDbContext db, CancellationToken cancellationToken) =>
        {
            var userId = context.RequireUserId();
            var wallet = await db.WalletAccounts.AsNoTracking().FirstAsync(x => x.UserId == userId, cancellationToken);
            var total = await db.CommissionLedgers.Where(x => x.UserId == userId).SumAsync(x => (decimal?)x.CommissionAmount, cancellationToken) ?? 0;
            var inviteCount = await db.PromotionRelations.CountAsync(x => x.InviterUserId == userId, cancellationToken);
            var consumedCount = await db.CommissionLedgers.Where(x => x.UserId == userId).Select(x => x.InviteeUserId).Distinct().CountAsync(cancellationToken);
            var setting = await db.CommissionSettings.AsNoTracking().FirstAsync(cancellationToken);
            return Results.Ok(new
            {
                totalCommission = total,
                availableBalance = wallet.PromotionBalance,
                inviteCount,
                consumedCount,
                commissionRate = setting.Rate,
                minimumWithdrawalAmount = setting.MinimumWithdrawalAmount
            });
        });

        group.MapGet("/invites", async (HttpContext context, AppDbContext db, CancellationToken cancellationToken) =>
        {
            var userId = context.RequireUserId();
            var relations = await db.PromotionRelations.AsNoTracking().Where(x => x.InviterUserId == userId).ToListAsync(cancellationToken);
            var inviteeIds = relations.Select(x => x.InviteeUserId).ToArray();
            var users = await db.Users.AsNoTracking().Where(x => inviteeIds.Contains(x.Id)).ToListAsync(cancellationToken);
            var consumers = await db.CommissionLedgers.AsNoTracking().Where(x => x.UserId == userId).Select(x => x.InviteeUserId).Distinct().ToListAsync(cancellationToken);
            var rows = relations.Select(relation =>
            {
                var user = users.First(x => x.Id == relation.InviteeUserId);
                return new { user.Id, user.Nickname, user.AvatarUrl, relation.BoundAtUtc, status = consumers.Contains(user.Id) ? "consumed" : "registered" };
            });
            return Results.Ok(rows);
        });

        group.MapGet("/commissions", async (HttpContext context, AppDbContext db, CancellationToken cancellationToken) =>
        {
            var userId = context.RequireUserId();
            var rows = await db.CommissionLedgers.AsNoTracking().Where(x => x.UserId == userId)
                .OrderByDescending(x => x.CreatedAtUtc)
                .Select(x => new { x.SourceOrderId, x.InviteeUserId, x.OrderAmount, x.CommissionRate, x.CommissionAmount, x.Status, x.CreatedAtUtc })
                .ToListAsync(cancellationToken);
            return Results.Ok(rows);
        });

        group.MapGet("/withdrawals", async (HttpContext context, AppDbContext db, CancellationToken cancellationToken) =>
        {
            var userId = context.RequireUserId();
            var rows = await db.WithdrawalRequests.AsNoTracking().Where(x => x.UserId == userId)
                .OrderByDescending(x => x.CreatedAtUtc)
                .Select(x => new { x.RequestNo, x.Amount, x.Method, x.Status, x.ReviewNote, x.CreatedAtUtc, x.ReviewedAtUtc })
                .ToListAsync(cancellationToken);
            return Results.Ok(rows);
        });

        group.MapPost("/withdrawals", async (CreateWithdrawalRequest request, HttpContext context, AppDbContext db, CancellationToken cancellationToken) =>
        {
            var userId = context.RequireUserId();
            var setting = await db.CommissionSettings.FirstAsync(cancellationToken);
            var wallet = await db.WalletAccounts.FirstAsync(x => x.UserId == userId, cancellationToken);
            if (request.Amount < setting.MinimumWithdrawalAmount)
            {
                return Results.BadRequest(new { message = $"最低提现金额为 ¥{setting.MinimumWithdrawalAmount:0.00}。" });
            }
            if (request.Amount > wallet.PromotionBalance)
            {
                return Results.BadRequest(new { message = "可提现余额不足。" });
            }
            if (string.IsNullOrWhiteSpace(request.Account))
            {
                return Results.BadRequest(new { message = "请填写提现账户。" });
            }

            wallet.PromotionBalance -= request.Amount;
            var withdrawal = new WithdrawalRequest
            {
                RequestNo = $"TX{DateTime.UtcNow:yyyyMMddHHmmss}{Random.Shared.Next(1000, 9999)}",
                UserId = userId,
                Amount = request.Amount,
                Method = request.Method,
                AccountSnapshot = request.Account.Trim()
            };
            db.WithdrawalRequests.Add(withdrawal);
            await db.SaveChangesAsync(cancellationToken);
            return Results.Created($"/api/v1/promotion/withdrawals/{withdrawal.RequestNo}", new { withdrawal.RequestNo, withdrawal.Amount, withdrawal.Method, withdrawal.Status });
        });

        return app;
    }

    public sealed record CreateWithdrawalRequest(decimal Amount, string Method, string Account);
}

