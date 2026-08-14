using System.Net.Http.Json;
using System.Text.Json.Serialization;
using Microsoft.AspNetCore.Identity;
using Microsoft.EntityFrameworkCore;
using QuanYouLiao.Api.Domain;
using QuanYouLiao.Api.Infrastructure;

namespace QuanYouLiao.Api.Modules.Identity;

public static class IdentityEndpoints
{
    public static IEndpointRouteBuilder MapIdentityEndpoints(this IEndpointRouteBuilder app)
    {
        var group = app.MapGroup("/api/v1/auth").WithTags("Identity");

        group.MapGet("/wechat/start", (IConfiguration config, string? returnUrl) =>
        {
            var appId = config["WeChat:AppId"];
            var redirectUri = config["WeChat:OAuthRedirectUri"];
            if (string.IsNullOrWhiteSpace(appId) || string.IsNullOrWhiteSpace(redirectUri))
            {
                return Results.Problem(
                    "微信公众号配置未完成。本地开发请使用 /api/v1/auth/dev-login。",
                    statusCode: StatusCodes.Status503ServiceUnavailable);
            }

            var state = Convert.ToBase64String(System.Text.Encoding.UTF8.GetBytes(returnUrl ?? "/"));
            var url = "https://open.weixin.qq.com/connect/oauth2/authorize" +
                      $"?appid={Uri.EscapeDataString(appId)}" +
                      $"&redirect_uri={Uri.EscapeDataString(redirectUri)}" +
                      "&response_type=code&scope=snsapi_userinfo" +
                      $"&state={Uri.EscapeDataString(state)}#wechat_redirect";
            return Results.Redirect(url);
        }).WithName("StartWeChatOAuth");

        group.MapGet("/wechat/callback", async (
            string code,
            AppDbContext db,
            IConfiguration config,
            IHttpClientFactory httpClientFactory,
            JwtService jwt,
            CancellationToken cancellationToken) =>
        {
            var appId = config["WeChat:AppId"];
            var secret = config["WeChat:AppSecret"];
            if (string.IsNullOrWhiteSpace(appId) || string.IsNullOrWhiteSpace(secret))
            {
                return Results.Problem("微信公众号配置未完成。", statusCode: StatusCodes.Status503ServiceUnavailable);
            }

            var client = httpClientFactory.CreateClient();
            var tokenUrl = "https://api.weixin.qq.com/sns/oauth2/access_token" +
                           $"?appid={Uri.EscapeDataString(appId)}" +
                           $"&secret={Uri.EscapeDataString(secret)}" +
                           $"&code={Uri.EscapeDataString(code)}&grant_type=authorization_code";
            var wxToken = await client.GetFromJsonAsync<WeChatTokenResponse>(tokenUrl, cancellationToken);
            if (wxToken is null || string.IsNullOrWhiteSpace(wxToken.OpenId) || string.IsNullOrWhiteSpace(wxToken.AccessToken))
            {
                return Results.Problem("微信授权失败。", statusCode: StatusCodes.Status502BadGateway);
            }

            var infoUrl = "https://api.weixin.qq.com/sns/userinfo" +
                          $"?access_token={Uri.EscapeDataString(wxToken.AccessToken)}" +
                          $"&openid={Uri.EscapeDataString(wxToken.OpenId)}&lang=zh_CN";
            var info = await client.GetFromJsonAsync<WeChatUserResponse>(infoUrl, cancellationToken);

            var identity = await db.OAuthIdentities
                .FirstOrDefaultAsync(x => x.Provider == "wechat" && x.ProviderUserId == wxToken.OpenId, cancellationToken);
            User user;
            if (identity is null)
            {
                user = new User
                {
                    Nickname = info?.Nickname ?? "微信用户",
                    AvatarUrl = info?.HeadImageUrl ?? string.Empty,
                    ReferralCode = $"QL{Random.Shared.Next(100000, 999999)}"
                };
                db.Users.Add(user);
                db.OAuthIdentities.Add(new OAuthIdentity
                {
                    UserId = user.Id,
                    Provider = "wechat",
                    ProviderUserId = wxToken.OpenId,
                    UnionId = wxToken.UnionId
                });
                db.WalletAccounts.Add(new WalletAccount { UserId = user.Id });
            }
            else
            {
                user = await db.Users.FirstAsync(x => x.Id == identity.UserId, cancellationToken);
                user.Nickname = info?.Nickname ?? user.Nickname;
                user.AvatarUrl = info?.HeadImageUrl ?? user.AvatarUrl;
                user.UpdatedAtUtc = DateTime.UtcNow;
            }

            var tokens = jwt.CreateUserTokens(user);
            db.RefreshTokens.Add(ToRefreshToken(user.Id, tokens.RefreshToken, config));
            await db.SaveChangesAsync(cancellationToken);
            return Results.Ok(tokens);
        }).WithName("CompleteWeChatOAuth");

        group.MapPost("/dev-login", async (DevLoginRequest request, AppDbContext db, JwtService jwt, IConfiguration config, CancellationToken cancellationToken) =>
        {
            var user = await db.Users.FirstAsync(x => x.Id == SeedData.DemoUserId, cancellationToken);
            if (!string.IsNullOrWhiteSpace(request.Nickname))
            {
                user.Nickname = request.Nickname.Trim();
            }
            var tokens = jwt.CreateUserTokens(user);
            db.RefreshTokens.Add(ToRefreshToken(user.Id, tokens.RefreshToken, config));
            await db.SaveChangesAsync(cancellationToken);
            return Results.Ok(tokens);
        }).WithName("DevelopmentLogin");

        group.MapPost("/refresh", async (RefreshRequest request, AppDbContext db, JwtService jwt, IConfiguration config, CancellationToken cancellationToken) =>
        {
            var hash = JwtService.HashToken(request.RefreshToken);
            var stored = await db.RefreshTokens.FirstOrDefaultAsync(
                x => x.TokenHash == hash && x.RevokedAtUtc == null && x.ExpiresAtUtc > DateTime.UtcNow,
                cancellationToken);
            if (stored is null)
            {
                return Results.Unauthorized();
            }

            var user = await db.Users.FindAsync([stored.UserId], cancellationToken);
            if (user is null || !user.IsEnabled)
            {
                return Results.Unauthorized();
            }

            var tokens = jwt.CreateUserTokens(user);
            stored.RevokedAtUtc = DateTime.UtcNow;
            stored.ReplacedByTokenHash = JwtService.HashToken(tokens.RefreshToken);
            db.RefreshTokens.Add(ToRefreshToken(user.Id, tokens.RefreshToken, config));
            await db.SaveChangesAsync(cancellationToken);
            return Results.Ok(tokens);
        });

        group.MapPost("/logout", async (RefreshRequest request, AppDbContext db, CancellationToken cancellationToken) =>
        {
            var hash = JwtService.HashToken(request.RefreshToken);
            var stored = await db.RefreshTokens.FirstOrDefaultAsync(x => x.TokenHash == hash, cancellationToken);
            if (stored is not null)
            {
                stored.RevokedAtUtc = DateTime.UtcNow;
                await db.SaveChangesAsync(cancellationToken);
            }
            return Results.NoContent();
        });

        app.MapGet("/api/v1/me", async (HttpContext context, AppDbContext db, CancellationToken cancellationToken) =>
        {
            var userId = context.RequireUserId();
            var user = await db.Users.FindAsync([userId], cancellationToken);
            var wallet = await db.WalletAccounts.FirstAsync(x => x.UserId == userId, cancellationToken);
            return Results.Ok(new
            {
                user!.Id,
                user.Nickname,
                user.AvatarUrl,
                user.ReferralCode,
                wallet.Balance,
                wallet.PromotionBalance
            });
        }).RequireAuthorization().WithTags("Identity");

        return app;
    }

    private static RefreshToken ToRefreshToken(Guid userId, string token, IConfiguration configuration)
    {
        return new RefreshToken
        {
            UserId = userId,
            TokenHash = JwtService.HashToken(token),
            ExpiresAtUtc = DateTime.UtcNow.AddDays(configuration.GetValue("Jwt:RefreshTokenDays", 30))
        };
    }

    public sealed record DevLoginRequest(string? Nickname);
    public sealed record RefreshRequest(string RefreshToken);

    private sealed record WeChatTokenResponse(
        [property: JsonPropertyName("access_token")] string? AccessToken,
        [property: JsonPropertyName("openid")] string? OpenId,
        [property: JsonPropertyName("unionid")] string? UnionId);

    private sealed record WeChatUserResponse(
        [property: JsonPropertyName("nickname")] string? Nickname,
        [property: JsonPropertyName("headimgurl")] string? HeadImageUrl);
}

public static class AdminIdentityEndpoints
{
    public static IEndpointRouteBuilder MapAdminIdentityEndpoints(this IEndpointRouteBuilder app)
    {
        var group = app.MapGroup("/api/v1/admin/auth").WithTags("Admin Identity");

        group.MapPost("/login", async (AdminLoginRequest request, AppDbContext db, JwtService jwt, CancellationToken cancellationToken) =>
        {
            var admin = await db.AdminUsers.FirstOrDefaultAsync(x => x.Username == request.Username, cancellationToken);
            if (admin is null || !admin.IsEnabled)
            {
                return Results.Unauthorized();
            }

            var result = new PasswordHasher<AdminUser>().VerifyHashedPassword(admin, admin.PasswordHash, request.Password);
            if (result == PasswordVerificationResult.Failed)
            {
                return Results.Unauthorized();
            }

            var tokens = jwt.CreateAdminTokens(admin);
            return Results.Ok(new
            {
                tokens.AccessToken,
                tokens.RefreshToken,
                tokens.ExpiresAtUtc,
                userInfo = tokens.User
            });
        });

        group.MapGet("/codes", (HttpContext context) =>
        {
            var role = context.User.FindFirst(System.Security.Claims.ClaimTypes.Role)?.Value ?? "operations";
            var codes = role == "super-admin"
                ? new[] { "*" }
                : new[] { "content:view", "content:edit", "order:view", "promotion:view", "withdrawal:review" };
            return Results.Ok(codes);
        }).RequireAuthorization();

        group.MapGet("/me", (HttpContext context) =>
        {
            var id = context.RequireUserId();
            var name = context.User.Identity?.Name ?? "管理员";
            var role = context.User.FindFirst(System.Security.Claims.ClaimTypes.Role)?.Value ?? "operations";
            return Results.Ok(new
            {
                id,
                username = role == "super-admin" ? "admin" : "operator",
                realName = name,
                avatar = "",
                roles = new[] { role },
                homePath = "/dashboard/overview"
            });
        }).RequireAuthorization();

        group.MapPost("/logout", () => Results.NoContent()).RequireAuthorization();

        return app;
    }

    public sealed record AdminLoginRequest(string Username, string Password);
}
