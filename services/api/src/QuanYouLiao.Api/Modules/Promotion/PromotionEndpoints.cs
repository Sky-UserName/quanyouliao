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
            var consumedAmount = await db.CommissionLedgers.Where(x => x.UserId == userId).SumAsync(x => (decimal?)x.OrderAmount, cancellationToken) ?? 0;
            var setting = await db.CommissionSettings.AsNoTracking().FirstAsync(cancellationToken);
            return Results.Ok(new
            {
                totalCommission = total,
                availableBalance = wallet.PromotionBalance,
                inviteCount,
                consumedCount,
                consumedAmount,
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

        group.MapGet("/withdrawal-profile", async (HttpContext context, AppDbContext db, CancellationToken cancellationToken) =>
        {
            var userId = context.RequireUserId();
            var profile = await db.WithdrawalProfiles.AsNoTracking().FirstOrDefaultAsync(x => x.UserId == userId, cancellationToken);
            return Results.Ok(new
            {
                wechat = new { realName = profile?.WechatRealName ?? "", qrCodeUrl = profile?.WechatQrCodeUrl ?? "" },
                alipay = new { realName = profile?.AlipayRealName ?? "", qrCodeUrl = profile?.AlipayQrCodeUrl ?? "", account = profile?.AlipayAccount ?? "" }
            });
        });

        group.MapPost("/uploads/qr-code", async (HttpContext context, IWebHostEnvironment environment, CancellationToken cancellationToken) =>
        {
            var userId = context.RequireUserId();
            if (!context.Request.HasFormContentType)
                return Results.BadRequest(new { message = "请选择收款码图片。" });
            var form = await context.Request.ReadFormAsync(cancellationToken);
            var file = form.Files.GetFile("file");
            if (file is null || file.Length == 0)
                return Results.BadRequest(new { message = "请选择收款码图片。" });
            if (file.Length > 5 * 1024 * 1024)
                return Results.BadRequest(new { message = "收款码图片不能超过 5MB。" });
            var extension = Path.GetExtension(file.FileName).ToLowerInvariant();
            if (string.IsNullOrWhiteSpace(extension))
            {
                extension = file.ContentType.ToLowerInvariant() switch
                {
                    "image/png" => ".png",
                    "image/webp" => ".webp",
                    _ => ".jpg"
                };
            }
            var allowed = new[] { ".jpg", ".jpeg", ".png", ".webp" };
            if (!allowed.Contains(extension) || !file.ContentType.StartsWith("image/", StringComparison.OrdinalIgnoreCase))
                return Results.BadRequest(new { message = "仅支持 JPG、PNG 或 WEBP 图片。" });

            var relativeDirectory = Path.Combine("uploads", "withdrawal", userId.ToString("N"));
            var directory = Path.Combine(environment.WebRootPath ?? Path.Combine(environment.ContentRootPath, "wwwroot"), relativeDirectory);
            Directory.CreateDirectory(directory);
            var fileName = $"{Guid.NewGuid():N}{extension}";
            var filePath = Path.Combine(directory, fileName);
            await using (var stream = File.Create(filePath))
                await file.CopyToAsync(stream, cancellationToken);
            var url = $"{context.Request.Scheme}://{context.Request.Host}/uploads/withdrawal/{userId:N}/{fileName}";
            return Results.Ok(new { url });
        });

        group.MapPost("/withdrawals", async (CreateWithdrawalRequest request, HttpContext context, AppDbContext db, CancellationToken cancellationToken) =>
        {
            var userId = context.RequireUserId();
            var setting = await db.CommissionSettings.FirstAsync(cancellationToken);
            var wallet = await db.WalletAccounts.FirstAsync(x => x.UserId == userId, cancellationToken);
            var method = request.Method.Trim().ToLowerInvariant();
            if (method is not ("wechat" or "alipay"))
                return Results.BadRequest(new { message = "提现方式不正确。" });
            if (request.Amount < setting.MinimumWithdrawalAmount)
            {
                return Results.BadRequest(new { message = $"最低提现金额为 ¥{setting.MinimumWithdrawalAmount:0.00}。" });
            }
            if (request.Amount > wallet.PromotionBalance)
            {
                return Results.BadRequest(new { message = "可提现余额不足。" });
            }
            if (await db.WithdrawalRequests.AnyAsync(x => x.UserId == userId && (x.Status == "pending" || x.Status == "approved"), cancellationToken))
            {
                return Results.Conflict(new { message = "已有待处理的提现申请，请处理完成后再提交。" });
            }
            if (string.IsNullOrWhiteSpace(request.RealName)) return Results.BadRequest(new { message = "请填写真实姓名。" });
            if (string.IsNullOrWhiteSpace(request.QrCodeUrl) || !request.QrCodeUrl.Contains("/uploads/withdrawal/", StringComparison.OrdinalIgnoreCase))
                return Results.BadRequest(new { message = "请上传有效的收款码图片。" });
            if (method == "alipay" && string.IsNullOrWhiteSpace(request.Account))
                return Results.BadRequest(new { message = "请填写支付宝账号。" });

            wallet.PromotionBalance -= request.Amount;
            var profile = await db.WithdrawalProfiles.FirstOrDefaultAsync(x => x.UserId == userId, cancellationToken);
            if (profile is null)
            {
                profile = new WithdrawalProfile { UserId = userId };
                db.WithdrawalProfiles.Add(profile);
            }
            if (method == "wechat") { profile.WechatRealName = request.RealName.Trim(); profile.WechatQrCodeUrl = request.QrCodeUrl.Trim(); }
            else { profile.AlipayRealName = request.RealName.Trim(); profile.AlipayQrCodeUrl = request.QrCodeUrl.Trim(); profile.AlipayAccount = request.Account!.Trim(); }
            var withdrawal = new WithdrawalRequest
            {
                RequestNo = $"TX{DateTime.UtcNow:yyyyMMddHHmmss}{Random.Shared.Next(1000, 9999)}",
                UserId = userId,
                Amount = request.Amount,
                Method = method,
                RealNameSnapshot = request.RealName.Trim(),
                QrCodeUrlSnapshot = request.QrCodeUrl.Trim(),
                AccountSnapshot = request.Account?.Trim() ?? string.Empty
            };
            db.WithdrawalRequests.Add(withdrawal);
            await db.SaveChangesAsync(cancellationToken);
            return Results.Created($"/api/v1/promotion/withdrawals/{withdrawal.RequestNo}", new { withdrawal.RequestNo, withdrawal.Amount, withdrawal.Method, withdrawal.Status });
        });

        return app;
    }

    public sealed record CreateWithdrawalRequest(decimal Amount, string Method, string RealName, string QrCodeUrl, string? Account);
}
