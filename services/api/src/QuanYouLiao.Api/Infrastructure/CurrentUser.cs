using System.Security.Claims;

namespace QuanYouLiao.Api.Infrastructure;

public static class CurrentUser
{
    public static Guid RequireUserId(this HttpContext context)
    {
        var value = context.User.FindFirstValue(ClaimTypes.NameIdentifier);
        return Guid.TryParse(value, out var id)
            ? id
            : throw new UnauthorizedAccessException("登录状态已失效");
    }

    public static Guid? TryGetUserId(this HttpContext context)
    {
        var value = context.User.FindFirstValue(ClaimTypes.NameIdentifier);
        return Guid.TryParse(value, out var id) ? id : null;
    }
}

