using System.Security.Cryptography;
using System.Text;
using Microsoft.EntityFrameworkCore;
using QuanYouLiao.Api.Domain;
using QuanYouLiao.Api.Infrastructure;

namespace QuanYouLiao.Api.Modules.Commerce;

public static class CommerceEndpoints
{
    public static IEndpointRouteBuilder MapCommerceEndpoints(this IEndpointRouteBuilder app)
    {
        var orders = app.MapGroup("/api/v1/orders").RequireAuthorization().WithTags("Commerce");

        orders.MapPost("/", async (CreateOrderRequest request, HttpContext context, AppDbContext db, CancellationToken cancellationToken) =>
        {
            var userId = context.RequireUserId();
            var product = await db.ContentProducts.FirstOrDefaultAsync(x => x.Id == request.ProductId && x.IsEnabled, cancellationToken);
            if (product is null)
            {
                return Results.NotFound(new { message = "商品不存在或已下架。" });
            }

            var existing = await db.Entitlements.AnyAsync(
                x => x.UserId == userId && x.ProductId == product.Id &&
                     (x.ExpiresAtUtc == null || x.ExpiresAtUtc > DateTime.UtcNow),
                cancellationToken);
            if (existing)
            {
                return Results.Conflict(new { message = "当前内容已解锁，无需重复购买。" });
            }

            var order = new Order
            {
                OrderNo = NewNo("QL"),
                UserId = userId,
                TotalAmount = product.Price,
                PaymentMethod = request.PaymentMethod,
                Status = product.Price == 0 ? "paid" : "pending"
            };
            db.Orders.Add(order);
            db.OrderItems.Add(new OrderItem
            {
                OrderId = order.Id,
                ProductId = product.Id,
                ProductName = product.Name,
                ProductType = product.ProductType,
                UnitPrice = product.Price
            });

            if (product.Price == 0)
            {
                order.PaidAtUtc = DateTime.UtcNow;
                await GrantEntitlementAsync(db, order, product, cancellationToken);
            }
            await db.SaveChangesAsync(cancellationToken);
            return Results.Created($"/api/v1/orders/{order.OrderNo}", ToOrder(order));
        });

        orders.MapGet("/", async (HttpContext context, AppDbContext db, CancellationToken cancellationToken) =>
        {
            var userId = context.RequireUserId();
            var rows = await db.Orders.AsNoTracking().Where(x => x.UserId == userId)
                .OrderByDescending(x => x.CreatedAtUtc)
                .Select(x => new { x.Id, x.OrderNo, x.TotalAmount, x.Status, x.PaymentMethod, x.PaidAtUtc, x.CreatedAtUtc })
                .ToListAsync(cancellationToken);
            return Results.Ok(rows);
        });

        orders.MapGet("/{orderNo}", async (string orderNo, HttpContext context, AppDbContext db, CancellationToken cancellationToken) =>
        {
            var userId = context.RequireUserId();
            var order = await db.Orders.AsNoTracking().FirstOrDefaultAsync(x => x.OrderNo == orderNo && x.UserId == userId, cancellationToken);
            if (order is null)
            {
                return Results.NotFound();
            }
            var items = await db.OrderItems.AsNoTracking().Where(x => x.OrderId == order.Id)
                .Select(x => new { x.ProductId, x.ProductName, x.ProductType, x.UnitPrice, x.Quantity })
                .ToListAsync(cancellationToken);
            return Results.Ok(new { order.Id, order.OrderNo, order.TotalAmount, order.Status, order.PaymentMethod, order.PaidAtUtc, order.CreatedAtUtc, items });
        });

        orders.MapPost("/{orderNo}/pay", async (
            string orderNo,
            PayOrderRequest request,
            HttpContext context,
            AppDbContext db,
            IPaymentProvider provider,
            CancellationToken cancellationToken) =>
        {
            var userId = context.RequireUserId();
            var order = await db.Orders.FirstOrDefaultAsync(x => x.OrderNo == orderNo && x.UserId == userId, cancellationToken);
            if (order is null)
            {
                return Results.NotFound();
            }
            if (order.Status == "paid")
            {
                return Results.Ok(new { order.OrderNo, order.Status, message = "订单已支付。" });
            }

            order.PaymentMethod = request.PaymentMethod;
            if (request.PaymentMethod == "balance")
            {
                var wallet = await db.WalletAccounts.FirstAsync(x => x.UserId == userId, cancellationToken);
                if (wallet.Balance < order.TotalAmount)
                {
                    return Results.BadRequest(new { message = "余额不足。", balance = wallet.Balance, required = order.TotalAmount });
                }

                wallet.Balance -= order.TotalAmount;
                db.WalletTransactions.Add(new WalletTransaction
                {
                    UserId = userId,
                    TransactionNo = NewNo("WT"),
                    Type = "purchase",
                    Amount = -order.TotalAmount,
                    BalanceAfter = wallet.Balance,
                    OrderId = order.Id,
                    Description = $"余额支付订单 {order.OrderNo}"
                });
                await CompleteOrderAsync(db, order, $"BAL-{order.OrderNo}", cancellationToken);
                await db.SaveChangesAsync(cancellationToken);
                return Results.Ok(new { order.OrderNo, order.Status, balance = wallet.Balance });
            }

            var intent = await provider.CreateAsync(order, context, cancellationToken);
            db.Payments.Add(new Payment
            {
                OrderId = order.Id,
                Provider = intent.Provider,
                Status = "created",
                PayUrl = intent.PayUrl
            });
            order.Status = "paying";
            await db.SaveChangesAsync(cancellationToken);
            return Results.Ok(new { order.OrderNo, order.Status, payIntent = intent });
        });

        var wallet = app.MapGroup("/api/v1/wallet").RequireAuthorization().WithTags("Wallet");
        wallet.MapGet("/", async (HttpContext context, AppDbContext db, CancellationToken cancellationToken) =>
        {
            var userId = context.RequireUserId();
            var account = await db.WalletAccounts.AsNoTracking().FirstAsync(x => x.UserId == userId, cancellationToken);
            var plans = await db.RechargePlans.AsNoTracking().Where(x => x.IsEnabled).OrderBy(x => x.SortOrder).Select(x => x.Amount).ToListAsync(cancellationToken);
            return Results.Ok(new { account.Balance, account.PromotionBalance, rechargePlans = plans });
        });

        wallet.MapGet("/transactions", async (HttpContext context, AppDbContext db, CancellationToken cancellationToken) =>
        {
            var userId = context.RequireUserId();
            var rows = await db.WalletTransactions.AsNoTracking().Where(x => x.UserId == userId)
                .OrderByDescending(x => x.CreatedAtUtc).Take(100)
                .Select(x => new { x.TransactionNo, x.Type, x.Amount, x.BalanceAfter, x.Description, x.CreatedAtUtc })
                .ToListAsync(cancellationToken);
            return Results.Ok(rows);
        });

        wallet.MapPost("/topups", async (
            CreateTopupRequest request,
            HttpContext context,
            AppDbContext db,
            IPaymentProvider provider,
            CancellationToken cancellationToken) =>
        {
            var userId = context.RequireUserId();
            if (request.Amount <= 0 || request.Amount > 100_000)
            {
                return Results.BadRequest(new { message = "充值金额不正确。" });
            }
            if (request.PaymentMethod == "balance")
            {
                return Results.BadRequest(new { message = "充值不能使用余额支付。" });
            }

            var order = new Order
            {
                OrderNo = NewNo("RC"),
                UserId = userId,
                TotalAmount = request.Amount,
                PaymentMethod = request.PaymentMethod,
                Status = "paying"
            };
            db.Orders.Add(order);
            db.OrderItems.Add(new OrderItem
            {
                OrderId = order.Id,
                ProductId = Guid.Empty,
                ProductName = $"余额充值 ¥{request.Amount:0.00}",
                ProductType = "recharge",
                UnitPrice = request.Amount
            });
            var intent = await provider.CreateAsync(order, context, cancellationToken);
            db.Payments.Add(new Payment { OrderId = order.Id, Provider = intent.Provider, Status = "created", PayUrl = intent.PayUrl });
            await db.SaveChangesAsync(cancellationToken);
            return Results.Ok(new { order.OrderNo, order.TotalAmount, payIntent = intent });
        });

        var payments = app.MapGroup("/api/v1/payments").WithTags("Payments");
        payments.MapGet("/dev/complete/{orderNo}", async (string orderNo, AppDbContext db, IConfiguration configuration, CancellationToken cancellationToken) =>
        {
            if (!configuration.GetValue("Payment:EnableDevelopmentCompletion", true))
            {
                return Results.NotFound();
            }
            var order = await db.Orders.FirstOrDefaultAsync(x => x.OrderNo == orderNo, cancellationToken);
            if (order is null)
            {
                return Results.NotFound();
            }
            await CompleteOrderAsync(db, order, $"DEV-{order.OrderNo}", cancellationToken);
            await db.SaveChangesAsync(cancellationToken);
            return Results.Ok(new { order.OrderNo, order.Status });
        });

        payments.MapPost("/wechat/notify", (PaymentNotifyRequest request, AppDbContext db, CancellationToken cancellationToken) =>
            HandleCallbackAsync("wechat", request, db, cancellationToken));
        payments.MapPost("/alipay/notify", (PaymentNotifyRequest request, AppDbContext db, CancellationToken cancellationToken) =>
            HandleCallbackAsync("alipay", request, db, cancellationToken));

        return app;
    }

    private static async Task<IResult> HandleCallbackAsync(string provider, PaymentNotifyRequest request, AppDbContext db, CancellationToken cancellationToken)
    {
        var exists = await db.PaymentCallbacks.AnyAsync(x => x.Provider == provider && x.CallbackId == request.CallbackId, cancellationToken);
        if (exists)
        {
            return Results.Ok(new { success = true, duplicate = true });
        }
        var order = await db.Orders.FirstOrDefaultAsync(x => x.OrderNo == request.OrderNo, cancellationToken);
        if (order is null)
        {
            return Results.NotFound();
        }
        db.PaymentCallbacks.Add(new PaymentCallback
        {
            Provider = provider,
            CallbackId = request.CallbackId,
            PayloadHash = Convert.ToHexString(SHA256.HashData(Encoding.UTF8.GetBytes(request.RawPayload ?? string.Empty)))
        });
        await CompleteOrderAsync(db, order, request.ProviderTransactionId, cancellationToken);
        await db.SaveChangesAsync(cancellationToken);
        return Results.Ok(new { success = true });
    }

    internal static async Task CompleteOrderAsync(AppDbContext db, Order order, string providerTransactionId, CancellationToken cancellationToken)
    {
        if (order.Status == "paid")
        {
            return;
        }
        order.Status = "paid";
        order.PaidAtUtc = DateTime.UtcNow;
        order.ProviderTransactionId = providerTransactionId;
        var items = await db.OrderItems.Where(x => x.OrderId == order.Id).ToListAsync(cancellationToken);
        foreach (var item in items)
        {
            if (item.ProductType == "recharge")
            {
                var wallet = await db.WalletAccounts.FirstAsync(x => x.UserId == order.UserId, cancellationToken);
                wallet.Balance += item.UnitPrice;
                db.WalletTransactions.Add(new WalletTransaction
                {
                    UserId = order.UserId,
                    TransactionNo = NewNo("WT"),
                    Type = "topup",
                    Amount = item.UnitPrice,
                    BalanceAfter = wallet.Balance,
                    OrderId = order.Id,
                    Description = $"充值订单 {order.OrderNo}"
                });
                continue;
            }
            var product = await db.ContentProducts.FirstAsync(x => x.Id == item.ProductId, cancellationToken);
            await GrantEntitlementAsync(db, order, product, cancellationToken);
        }

        var relation = await db.PromotionRelations.FirstOrDefaultAsync(x => x.InviteeUserId == order.UserId, cancellationToken);
        if (relation is not null && items.Any(x => x.ProductType != "recharge"))
        {
            var setting = await db.CommissionSettings.FirstAsync(cancellationToken);
            var commission = decimal.Round(order.TotalAmount * setting.Rate, 2, MidpointRounding.ToZero);
            if (commission > 0 && !await db.CommissionLedgers.AnyAsync(x => x.UserId == relation.InviterUserId && x.SourceOrderId == order.Id, cancellationToken))
            {
                db.CommissionLedgers.Add(new CommissionLedger
                {
                    UserId = relation.InviterUserId,
                    SourceOrderId = order.Id,
                    InviteeUserId = order.UserId,
                    OrderAmount = order.TotalAmount,
                    CommissionRate = setting.Rate,
                    CommissionAmount = commission
                });
                var inviterWallet = await db.WalletAccounts.FirstAsync(x => x.UserId == relation.InviterUserId, cancellationToken);
                inviterWallet.PromotionBalance += commission;
            }
        }
    }

    private static async Task GrantEntitlementAsync(AppDbContext db, Order order, ContentProduct product, CancellationToken cancellationToken)
    {
        var existing = await db.Entitlements.FirstOrDefaultAsync(
            x => x.UserId == order.UserId && x.ProductId == product.Id,
            cancellationToken);
        DateTime? expires = product.ValidityDays.HasValue
            ? DateTime.UtcNow.AddDays(product.ValidityDays.Value)
            : null;
        if (existing is null)
        {
            db.Entitlements.Add(new Entitlement
            {
                UserId = order.UserId,
                ProductId = product.Id,
                OrderId = order.Id,
                StartsAtUtc = DateTime.UtcNow,
                ExpiresAtUtc = expires
            });
            if (product.ProductType == "article")
            {
                var article = await db.Articles.FirstOrDefaultAsync(x => x.Id == product.ReferenceId, cancellationToken);
                if (article is not null) article.PurchaseCount += 1;
            }
        }
        else if (expires.HasValue)
        {
            var baseDate = existing.ExpiresAtUtc.HasValue && existing.ExpiresAtUtc > DateTime.UtcNow
                ? existing.ExpiresAtUtc.Value
                : DateTime.UtcNow;
            existing.ExpiresAtUtc = baseDate.AddDays(product.ValidityDays!.Value);
            existing.OrderId = order.Id;
        }
    }

    private static object ToOrder(Order order) => new
    {
        order.Id,
        order.OrderNo,
        order.TotalAmount,
        order.Status,
        order.PaymentMethod,
        order.CreatedAtUtc
    };

    private static string NewNo(string prefix) => $"{prefix}{DateTime.UtcNow:yyyyMMddHHmmss}{Random.Shared.Next(1000, 9999)}";

    public sealed record CreateOrderRequest(Guid ProductId, string PaymentMethod = "balance");
    public sealed record PayOrderRequest(string PaymentMethod);
    public sealed record CreateTopupRequest(decimal Amount, string PaymentMethod);
    public sealed record PaymentNotifyRequest(string OrderNo, string CallbackId, string ProviderTransactionId, string? RawPayload);
}
