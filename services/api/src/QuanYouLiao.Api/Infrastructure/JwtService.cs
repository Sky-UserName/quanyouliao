using System.IdentityModel.Tokens.Jwt;
using System.Security.Claims;
using System.Security.Cryptography;
using System.Text;
using Microsoft.IdentityModel.Tokens;
using QuanYouLiao.Api.Domain;

namespace QuanYouLiao.Api.Infrastructure;

public sealed class JwtOptions
{
    public string Issuer { get; set; } = "QuanYouLiao";
    public string Audience { get; set; } = "QuanYouLiao.Clients";
    public string SigningKey { get; set; } = "LOCAL_DEVELOPMENT_ONLY_CHANGE_THIS_SIGNING_KEY_1234567890";
    public int AccessTokenMinutes { get; set; } = 30;
    public int RefreshTokenDays { get; set; } = 30;
}

public sealed record TokenResponse(
    string AccessToken,
    string RefreshToken,
    DateTime ExpiresAtUtc,
    object User);

public sealed class JwtService(JwtOptions options)
{
    public TokenResponse CreateUserTokens(User user)
    {
        var claims = new[]
        {
            new Claim(JwtRegisteredClaimNames.Sub, user.Id.ToString()),
            new Claim(ClaimTypes.NameIdentifier, user.Id.ToString()),
            new Claim(ClaimTypes.Name, user.Nickname),
            new Claim(ClaimTypes.Role, "user")
        };

        var expires = DateTime.UtcNow.AddMinutes(options.AccessTokenMinutes);
        var accessToken = WriteToken(claims, expires);
        var refreshToken = Convert.ToBase64String(RandomNumberGenerator.GetBytes(48));
        return new TokenResponse(
            accessToken,
            refreshToken,
            expires,
            new { user.Id, user.Nickname, user.AvatarUrl, user.ReferralCode });
    }

    public TokenResponse CreateAdminTokens(AdminUser user)
    {
        var claims = new[]
        {
            new Claim(JwtRegisteredClaimNames.Sub, user.Id.ToString()),
            new Claim(ClaimTypes.NameIdentifier, user.Id.ToString()),
            new Claim(ClaimTypes.Name, user.DisplayName),
            new Claim(ClaimTypes.Role, user.RoleCode),
            new Claim("user_type", "admin")
        };

        var expires = DateTime.UtcNow.AddMinutes(options.AccessTokenMinutes);
        var accessToken = WriteToken(claims, expires);
        var refreshToken = Convert.ToBase64String(RandomNumberGenerator.GetBytes(48));
        return new TokenResponse(
            accessToken,
            refreshToken,
            expires,
            new { user.Id, Username = user.Username, RealName = user.DisplayName, Roles = new[] { user.RoleCode } });
    }

    public static string HashToken(string token)
    {
        return Convert.ToHexString(SHA256.HashData(Encoding.UTF8.GetBytes(token)));
    }

    private string WriteToken(IEnumerable<Claim> claims, DateTime expires)
    {
        var credentials = new SigningCredentials(
            new SymmetricSecurityKey(Encoding.UTF8.GetBytes(options.SigningKey)),
            SecurityAlgorithms.HmacSha256);

        var token = new JwtSecurityToken(
            options.Issuer,
            options.Audience,
            claims,
            expires: expires,
            signingCredentials: credentials);

        return new JwtSecurityTokenHandler().WriteToken(token);
    }
}

