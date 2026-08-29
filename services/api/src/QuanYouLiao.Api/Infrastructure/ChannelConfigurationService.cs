using System.Security.Cryptography;
using Microsoft.AspNetCore.DataProtection;
using QuanYouLiao.Api.Domain;

namespace QuanYouLiao.Api.Infrastructure;

public sealed record ChannelConfigurationItemDefinition(
    string Key,
    string Label,
    bool IsSecret,
    bool IsRequired,
    int SortOrder,
    string DevelopmentValue);

public sealed record ChannelConfigurationDefinition(
    string Code,
    string Name,
    string Description,
    int SortOrder,
    IReadOnlyList<ChannelConfigurationItemDefinition> Items);

public static class ChannelConfigurationCatalog
{
    public static IReadOnlyList<ChannelConfigurationDefinition> All { get; } =
    [
        new(
            "wechat-oauth",
            "微信公众号登录",
            "公众号网页授权所需参数。启用只保存配置状态，暂不发起真实 OAuth 请求。",
            1,
            [
                new("appId", "AppID", false, true, 1, "dev-wechat-app-id"),
                new("appSecret", "AppSecret", true, true, 2, "dev-wechat-app-secret"),
                new("redirectUri", "授权回调地址", false, true, 3, "http://localhost:5080/api/v1/auth/wechat/callback")
            ]),
        new(
            "wechat-pay",
            "微信支付",
            "微信 JSAPI/H5 支付参数。启用只保存配置状态，暂不发起真实支付。",
            2,
            [
                new("merchantId", "商户号", false, true, 1, "dev-wechat-merchant-id"),
                new("apiV3Key", "API v3 密钥", true, true, 2, "dev-wechat-api-v3-key"),
                new("certificateSerialNo", "证书序列号", false, true, 3, "DEV-CERT-SERIAL-NO"),
                new("privateKey", "商户私钥", true, true, 4, "dev-wechat-private-key"),
                new("notifyUrl", "支付回调地址", false, true, 5, "http://localhost:5080/api/v1/payments/wechat/notify")
            ]),
        new(
            "alipay",
            "支付宝支付",
            "支付宝 WAP 支付参数。启用只保存配置状态，暂不发起真实支付。",
            3,
            [
                new("appId", "应用 AppID", false, true, 1, "dev-alipay-app-id"),
                new("privateKey", "应用私钥", true, true, 2, "dev-alipay-private-key"),
                new("publicKey", "支付宝公钥", true, true, 3, "dev-alipay-public-key"),
                new("notifyUrl", "支付回调地址", false, true, 4, "http://localhost:5080/api/v1/payments/alipay/notify")
            ])
    ];
}

public sealed class ChannelConfigurationProtector(IDataProtectionProvider dataProtectionProvider)
{
    private readonly IDataProtector protector = dataProtectionProvider.CreateProtector("QuanYouLiao.ChannelConfiguration.v1");

    public string Encode(string value, bool isSecret) => isSecret ? protector.Protect(value) : value;

    public bool HasUsableValue(ChannelConfigurationItem item)
    {
        if (string.IsNullOrWhiteSpace(item.Value)) return false;
        if (!item.IsSecret) return true;

        try
        {
            return !string.IsNullOrWhiteSpace(protector.Unprotect(item.Value));
        }
        catch (CryptographicException)
        {
            return false;
        }
    }
}
