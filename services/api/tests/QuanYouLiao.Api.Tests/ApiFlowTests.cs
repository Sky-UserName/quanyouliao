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
        unlocked["purchaseCount"]!.GetValue<int>().Should().BeGreaterThan(article["purchaseCount"]!.GetValue<int>());
    }

    [Fact]
    public async Task Paid_album_unlocks_its_articles_until_the_album_expires()
    {
        var albums = await client.GetFromJsonAsync<JsonArray>("/api/v1/content/albums");
        var albumId = albums![0]!["id"]!.GetValue<Guid>();
        var lockedAlbum = await client.GetFromJsonAsync<JsonObject>($"/api/v1/content/albums/{albumId}");
        var articleId = lockedAlbum!["articles"]!.AsArray()
            .Select(x => x!.AsObject())
            .First(x => x["price"]!.GetValue<decimal>() > 0)["id"]!.GetValue<Guid>();

        await LoginAsync();
        var lockedArticle = await client.GetFromJsonAsync<JsonObject>($"/api/v1/content/articles/{articleId}");
        lockedArticle!["isUnlocked"]!.GetValue<bool>().Should().BeFalse();

        var orderResponse = await client.PostAsJsonAsync("/api/v1/orders", new
        {
            productId = lockedAlbum["productId"]!.GetValue<Guid>(),
            paymentMethod = "wechat"
        });
        orderResponse.EnsureSuccessStatusCode();
        var order = await orderResponse.Content.ReadFromJsonAsync<JsonObject>();
        var orderNo = order!["orderNo"]!.GetValue<string>();

        (await client.PostAsJsonAsync($"/api/v1/orders/{orderNo}/pay", new { paymentMethod = "wechat" })).EnsureSuccessStatusCode();
        (await client.GetAsync($"/api/v1/payments/dev/complete/{orderNo}")).EnsureSuccessStatusCode();

        var unlockedAlbum = await client.GetFromJsonAsync<JsonObject>($"/api/v1/content/albums/{albumId}");
        unlockedAlbum!["isUnlocked"]!.GetValue<bool>().Should().BeTrue();
        unlockedAlbum["expiresAtUtc"].Should().NotBeNull();

        var unlockedArticle = await client.GetFromJsonAsync<JsonObject>($"/api/v1/content/articles/{articleId}");
        unlockedArticle!["isUnlocked"]!.GetValue<bool>().Should().BeTrue();
        unlockedArticle["contentHtml"]!.GetValue<string>().Should().NotBeNullOrWhiteSpace();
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

    [Fact]
    public async Task Channel_configuration_masks_secrets_preserves_blank_secret_and_validates_enable()
    {
        await AdminLoginAsync();

        var initial = await client.GetFromJsonAsync<JsonArray>("/api/v1/admin/channel-configurations");
        var wechatOAuth = initial!.Select(x => x!.AsObject())
            .First(x => x["code"]!.GetValue<string>() == "wechat-oauth");
        var secret = wechatOAuth["items"]!.AsArray().Select(x => x!.AsObject())
            .First(x => x["key"]!.GetValue<string>() == "appSecret");
        secret["value"]!.GetValue<string>().Should().BeEmpty();
        secret["hasValue"]!.GetValue<bool>().Should().BeTrue();
        secret["maskedValue"]!.GetValue<string>().Should().NotBeNullOrWhiteSpace();

        var incomplete = await client.PutAsJsonAsync("/api/v1/admin/channel-configurations/wechat-oauth", new
        {
            values = new { appId = "", appSecret = "", redirectUri = "" }
        });
        incomplete.EnsureSuccessStatusCode();

        var rejected = await client.PutAsJsonAsync("/api/v1/admin/channel-configurations/wechat-oauth/status", new { enabled = true });
        rejected.StatusCode.Should().Be(System.Net.HttpStatusCode.BadRequest);
        var rejectedBody = await rejected.Content.ReadFromJsonAsync<JsonObject>();
        rejectedBody!["missingFields"]!.AsArray().Select(x => x!.GetValue<string>())
            .Should().Contain(["AppID", "授权回调地址"]);

        var completed = await client.PutAsJsonAsync("/api/v1/admin/channel-configurations/wechat-oauth", new
        {
            values = new
            {
                appId = "configured-wechat-app-id",
                appSecret = "",
                redirectUri = "https://example.test/api/v1/auth/wechat/callback"
            }
        });
        completed.EnsureSuccessStatusCode();
        (await client.PutAsJsonAsync("/api/v1/admin/channel-configurations/wechat-oauth/status", new { enabled = true }))
            .EnsureSuccessStatusCode();

        var updated = await client.GetFromJsonAsync<JsonArray>("/api/v1/admin/channel-configurations");
        var updatedSecret = updated!.Select(x => x!.AsObject())
            .First(x => x["code"]!.GetValue<string>() == "wechat-oauth")["items"]!.AsArray()
            .Select(x => x!.AsObject()).First(x => x["key"]!.GetValue<string>() == "appSecret");
        updatedSecret["value"]!.GetValue<string>().Should().BeEmpty();
        updatedSecret["hasValue"]!.GetValue<bool>().Should().BeTrue();
    }

    [Fact]
    public async Task Admin_can_configure_article_purchase_guide_and_notice()
    {
        await AdminLoginAsync();
        var articles = await client.GetFromJsonAsync<JsonArray>("/api/v1/admin/articles");
        var article = articles![0]!.AsObject();
        var articleId = article["id"]!.GetValue<Guid>();

        var response = await client.PutAsJsonAsync($"/api/v1/admin/articles/{articleId}", new
        {
            categoryId = article["categoryId"]!.GetValue<Guid>(),
            title = article["title"]!.GetValue<string>(),
            slug = article["slug"]!.GetValue<string>(),
            summary = article["summary"]!.GetValue<string>(),
            previewHtml = article["previewHtml"]!.GetValue<string>(),
            contentHtml = article["contentHtml"]!.GetValue<string>(),
            purchaseGuide = "<p>测试购买指南</p>",
            purchaseNotice = "<p>测试购买须知</p>",
            price = article["price"]!.GetValue<decimal>(),
            status = article["status"]!.GetValue<string>(),
            isHot = article["isHot"]!.GetValue<bool>()
        });
        response.StatusCode.Should().Be(System.Net.HttpStatusCode.NoContent);

        var publicArticle = await client.GetFromJsonAsync<JsonObject>($"/api/v1/content/articles/{articleId}");
        publicArticle!["purchaseGuide"]!.GetValue<string>().Should().Be("<p>测试购买指南</p>");
        publicArticle["purchaseNotice"]!.GetValue<string>().Should().Be("<p>测试购买须知</p>");
    }

    [Fact]
    public async Task Withdrawal_profile_and_qr_upload_endpoints_are_available()
    {
        await LoginAsync();
        var profile = await client.GetFromJsonAsync<JsonObject>("/api/v1/promotion/withdrawal-profile");
        profile!["wechat"]!["realName"]!.GetValue<string>().Should().BeEmpty();
        profile["alipay"]!["account"]!.GetValue<string>().Should().BeEmpty();

        using var form = new MultipartFormDataContent();
        using var content = new ByteArrayContent([1, 2, 3]);
        content.Headers.ContentType = new MediaTypeHeaderValue("image/png");
        form.Add(content, "file", "qr-code.png");
        var upload = await client.PostAsync("/api/v1/promotion/uploads/qr-code", form);
        upload.EnsureSuccessStatusCode();
        var uploaded = await upload.Content.ReadFromJsonAsync<JsonObject>();
        uploaded!["url"]!.GetValue<string>().Should().Contain("/uploads/withdrawal/");

        var invalidMethod = await client.PostAsJsonAsync("/api/v1/promotion/withdrawals", new
        {
            amount = 100m,
            method = "bank",
            realName = "测试用户",
            qrCodeUrl = uploaded["url"]!.GetValue<string>(),
            account = ""
        });
        invalidMethod.StatusCode.Should().Be(System.Net.HttpStatusCode.BadRequest);

        var validRequest = new
        {
            amount = 100m,
            method = "wechat",
            realName = "测试用户",
            qrCodeUrl = uploaded["url"]!.GetValue<string>(),
            account = ""
        };
        (await client.PostAsJsonAsync("/api/v1/promotion/withdrawals", validRequest)).StatusCode
            .Should().Be(System.Net.HttpStatusCode.Created);
        (await client.PostAsJsonAsync("/api/v1/promotion/withdrawals", validRequest)).StatusCode
            .Should().Be(System.Net.HttpStatusCode.Conflict);
    }

    [Fact]
    public async Task Refresh_token_rotates_and_keeps_the_user_session_available()
    {
        var loginResponse = await client.PostAsJsonAsync("/api/v1/auth/dev-login", new { nickname = $"刷新用户-{Guid.NewGuid():N}" });
        loginResponse.EnsureSuccessStatusCode();
        var login = await loginResponse.Content.ReadFromJsonAsync<JsonObject>();
        var oldRefreshToken = login!["refreshToken"]!.GetValue<string>();

        var refreshResponse = await client.PostAsJsonAsync("/api/v1/auth/refresh", new { refreshToken = oldRefreshToken });
        refreshResponse.EnsureSuccessStatusCode();
        var refreshed = await refreshResponse.Content.ReadFromJsonAsync<JsonObject>();
        refreshed!["refreshToken"]!.GetValue<string>().Should().NotBe(oldRefreshToken);

        var reused = await client.PostAsJsonAsync("/api/v1/auth/refresh", new { refreshToken = oldRefreshToken });
        reused.StatusCode.Should().Be(System.Net.HttpStatusCode.Unauthorized);

        client.DefaultRequestHeaders.Authorization = new AuthenticationHeaderValue("Bearer", refreshed["accessToken"]!.GetValue<string>());
        (await client.GetAsync("/api/v1/me")).EnsureSuccessStatusCode();
    }

    [Fact]
    public async Task Single_admin_login_can_rotate_its_refresh_token()
    {
        var loginResponse = await client.PostAsJsonAsync("/api/v1/admin/auth/login", new { username = "admin", password = "Admin@123" });
        loginResponse.EnsureSuccessStatusCode();
        var login = await loginResponse.Content.ReadFromJsonAsync<JsonObject>();
        var refreshToken = login!["refreshToken"]!.GetValue<string>();
        var refreshResponse = await client.PostAsJsonAsync("/api/v1/admin/auth/refresh", new { refreshToken });
        refreshResponse.EnsureSuccessStatusCode();
        var refreshed = await refreshResponse.Content.ReadFromJsonAsync<JsonObject>();
        refreshed!["refreshToken"]!.GetValue<string>().Should().NotBe(refreshToken);
        refreshed["userInfo"]!["roles"]!.AsArray().Select(x => x!.GetValue<string>()).Should().Contain("super-admin");
    }

    [Fact]
    public async Task Invitation_code_creates_and_binds_a_distinct_invited_user()
    {
        var inviterLogin = await client.PostAsJsonAsync("/api/v1/auth/dev-login", new { nickname = $"邀请人-{Guid.NewGuid():N}" });
        inviterLogin.EnsureSuccessStatusCode();
        var inviter = await inviterLogin.Content.ReadFromJsonAsync<JsonObject>();
        var inviterToken = inviter!["accessToken"]!.GetValue<string>();
        client.DefaultRequestHeaders.Authorization = new AuthenticationHeaderValue("Bearer", inviterToken);
        var me = await client.GetFromJsonAsync<JsonObject>("/api/v1/me");
        var referralCode = me!["referralCode"]!.GetValue<string>();
        var inviteeName = $"受邀人-{Guid.NewGuid():N}";

        var inviteeLogin = await client.PostAsJsonAsync("/api/v1/auth/dev-login", new { nickname = inviteeName, referralCode });
        inviteeLogin.EnsureSuccessStatusCode();
        var invitee = await inviteeLogin.Content.ReadFromJsonAsync<JsonObject>();
        invitee!["user"]!["id"]!.GetValue<Guid>().Should().NotBe(me["id"]!.GetValue<Guid>());

        client.DefaultRequestHeaders.Authorization = new AuthenticationHeaderValue("Bearer", inviterToken);
        var invites = await client.GetFromJsonAsync<JsonArray>("/api/v1/promotion/invites");
        invites!.Select(x => x!["nickname"]!.GetValue<string>()).Should().Contain(inviteeName);
    }

    [Fact]
    public async Task Admin_album_create_accepts_an_omitted_article_list_and_rejects_unknown_articles()
    {
        await AdminLoginAsync();
        var name = $"空专辑-{Guid.NewGuid():N}";
        var createdResponse = await client.PostAsJsonAsync("/api/v1/admin/albums", new { name, description = "", coverUrl = "", price = 9m, validityDays = 30, status = "draft" });
        createdResponse.StatusCode.Should().Be(System.Net.HttpStatusCode.Created);
        var created = await createdResponse.Content.ReadFromJsonAsync<JsonObject>();

        var invalid = await client.PostAsJsonAsync("/api/v1/admin/albums", new { name = "无效专辑", description = "", coverUrl = "", price = 9m, validityDays = 30, status = "draft", articleIds = new[] { Guid.NewGuid() } });
        invalid.StatusCode.Should().Be(System.Net.HttpStatusCode.BadRequest);

        (await client.DeleteAsync($"/api/v1/admin/albums/{created!["id"]!.GetValue<Guid>()}")).StatusCode
            .Should().Be(System.Net.HttpStatusCode.NoContent);
    }

    [Fact]
    public async Task Admin_article_html_is_sanitized_before_it_reaches_the_public_page()
    {
        await AdminLoginAsync();
        var categories = await client.GetFromJsonAsync<JsonArray>("/api/v1/admin/categories");
        var categoryId = categories![0]!["id"]!.GetValue<Guid>();
        var slug = $"sanitized-{Guid.NewGuid():N}";
        var response = await client.PostAsJsonAsync("/api/v1/admin/articles", new
        {
            categoryId,
            title = "富文本过滤测试",
            slug,
            summary = "测试",
            previewHtml = "<p onclick=\"alert(1)\">安全预览</p><script>alert(1)</script>",
            contentHtml = "<p>安全正文</p><script>alert(2)</script>",
            purchaseGuide = "<p>购买指南</p>",
            purchaseNotice = "<p>购买须知</p>",
            price = 0,
            status = "published",
            isHot = false
        });
        response.StatusCode.Should().Be(System.Net.HttpStatusCode.Created);
        var created = await response.Content.ReadFromJsonAsync<JsonObject>();
        var articleId = created!["id"]!.GetValue<Guid>();

        client.DefaultRequestHeaders.Authorization = null;
        var article = await client.GetFromJsonAsync<JsonObject>($"/api/v1/content/articles/{articleId}");
        article!["previewHtml"]!.GetValue<string>().Should().Contain("安全预览").And.NotContain("onclick").And.NotContain("script");
        article["contentHtml"]!.GetValue<string>().Should().Contain("安全正文").And.NotContain("script");

        await AdminLoginAsync();
        (await client.DeleteAsync($"/api/v1/admin/articles/{articleId}")).StatusCode.Should().Be(System.Net.HttpStatusCode.NoContent);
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

    private async Task AdminLoginAsync()
    {
        var response = await client.PostAsJsonAsync("/api/v1/admin/auth/login", new { username = "admin", password = "Admin@123" });
        response.EnsureSuccessStatusCode();
        var body = await response.Content.ReadFromJsonAsync<JsonObject>();
        client.DefaultRequestHeaders.Authorization = new AuthenticationHeaderValue("Bearer", body!["accessToken"]!.GetValue<string>());
    }
}
