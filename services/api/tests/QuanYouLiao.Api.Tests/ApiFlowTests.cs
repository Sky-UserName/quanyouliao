using System.Net.Http.Headers;
using System.Net.Http.Json;
using System.Text.Json.Nodes;
using FluentAssertions;
using Microsoft.AspNetCore.Hosting;
using Microsoft.AspNetCore.Mvc.Testing;

namespace QuanYouLiao.Api.Tests;

public sealed class ApiFlowTests : IClassFixture<WebApplicationFactory<Program>>
{
    private readonly HttpClient client;

    public ApiFlowTests(WebApplicationFactory<Program> factory)
    {
        client = factory.WithWebHostBuilder(builder => builder.UseEnvironment("Development")).CreateClient();
    }

    [Fact]
    public async Task Paid_article_is_locked_until_entitlement_is_granted()
    {
        var article = await FirstPaidArticleAsync();
        var locked = await client.GetFromJsonAsync<JsonObject>($"/api/v1/content/articles/{article["id"]}");
        locked!["isUnlocked"]!.GetValue<bool>().Should().BeFalse();
        locked["contentHtml"].Should().BeNull();

        await LoginAsync();
        var productId = locked["productId"]!.GetValue<Guid>();
        var orderResponse = await client.PostAsJsonAsync("/api/v1/orders", new { productId, paymentMethod = "wechat" });
        orderResponse.EnsureSuccessStatusCode();
        var order = await orderResponse.Content.ReadFromJsonAsync<JsonObject>();
        var orderNo = order!["orderNo"]!.GetValue<string>();

        (await client.PostAsJsonAsync($"/api/v1/orders/{orderNo}/pay", new { paymentMethod = "wechat" })).EnsureSuccessStatusCode();
        (await client.GetAsync($"/api/v1/payments/dev/complete/{orderNo}")).EnsureSuccessStatusCode();

        var unlocked = await client.GetFromJsonAsync<JsonObject>($"/api/v1/content/articles/{article["id"]}");
        unlocked!["isUnlocked"]!.GetValue<bool>().Should().BeTrue();
        unlocked["contentHtml"]!.GetValue<string>().Should().NotBeNullOrWhiteSpace();
    }

    [Fact]
    public async Task Duplicate_payment_callback_credits_wallet_only_once()
    {
        await LoginAsync();
        var before = await client.GetFromJsonAsync<JsonObject>("/api/v1/wallet");
        var topupResponse = await client.PostAsJsonAsync("/api/v1/wallet/topups", new { amount = 50m, paymentMethod = "wechat" });
        topupResponse.EnsureSuccessStatusCode();
        var topup = await topupResponse.Content.ReadFromJsonAsync<JsonObject>();
        var orderNo = topup!["orderNo"]!.GetValue<string>();
        var callback = new { orderNo, callbackId = $"TEST-{Guid.NewGuid():N}", providerTransactionId = $"WX-{Guid.NewGuid():N}", rawPayload = "signed-payload" };

        (await client.PostAsJsonAsync("/api/v1/payments/wechat/notify", callback)).EnsureSuccessStatusCode();
        var duplicateResponse = await client.PostAsJsonAsync("/api/v1/payments/wechat/notify", callback);
        duplicateResponse.EnsureSuccessStatusCode();
        var duplicate = await duplicateResponse.Content.ReadFromJsonAsync<JsonObject>();
        duplicate!["duplicate"]!.GetValue<bool>().Should().BeTrue();

        var after = await client.GetFromJsonAsync<JsonObject>("/api/v1/wallet");
        after!["balance"]!.GetValue<decimal>().Should().Be(before!["balance"]!.GetValue<decimal>() + 50m);
    }

    private async Task<JsonObject> FirstPaidArticleAsync()
    {
        var list = await client.GetFromJsonAsync<JsonObject>("/api/v1/content/articles?page=1&pageSize=20");
        return list!["items"]!.AsArray().Select(x => x!.AsObject()).First(x => x["price"]!.GetValue<decimal>() > 0);
    }

    private async Task LoginAsync()
    {
        var response = await client.PostAsJsonAsync("/api/v1/auth/dev-login", new { nickname = $"测试用户-{Guid.NewGuid():N}" });
        response.EnsureSuccessStatusCode();
        var body = await response.Content.ReadFromJsonAsync<JsonObject>();
        client.DefaultRequestHeaders.Authorization = new AuthenticationHeaderValue("Bearer", body!["accessToken"]!.GetValue<string>());
    }
}
