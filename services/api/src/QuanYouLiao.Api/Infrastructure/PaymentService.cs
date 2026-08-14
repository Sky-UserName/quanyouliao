using QuanYouLiao.Api.Domain;

namespace QuanYouLiao.Api.Infrastructure;

public sealed record PayIntent(string Provider, string TradeType, string? PayUrl, object? Parameters);

public interface IPaymentProvider
{
    Task<PayIntent> CreateAsync(Order order, HttpContext context, CancellationToken cancellationToken);
}

public sealed class ConfigurablePaymentProvider(IConfiguration configuration) : IPaymentProvider
{
    public Task<PayIntent> CreateAsync(Order order, HttpContext context, CancellationToken cancellationToken)
    {
        var configured = order.PaymentMethod switch
        {
            "wechat-jsapi" => !string.IsNullOrWhiteSpace(configuration["WeChatPay:MerchantId"]),
            "wechat-h5" => !string.IsNullOrWhiteSpace(configuration["WeChatPay:MerchantId"]),
            "alipay-wap" => !string.IsNullOrWhiteSpace(configuration["Alipay:AppId"]),
            _ => false
        };

        if (!configured)
        {
            var localUrl = $"{context.Request.Scheme}://{context.Request.Host}/api/v1/payments/dev/complete/{order.OrderNo}";
            return Task.FromResult(new PayIntent(
                "development",
                order.PaymentMethod,
                localUrl,
                new { order.OrderNo, order.TotalAmount, message = "支付密钥未配置，当前返回本地联调地址。" }));
        }

        return Task.FromResult(new PayIntent(
            order.PaymentMethod.StartsWith("wechat", StringComparison.Ordinal) ? "wechat" : "alipay",
            order.PaymentMethod,
            null,
            new { order.OrderNo, order.TotalAmount, message = "真实渠道适配器已预留签名与下单入口。" }));
    }
}

