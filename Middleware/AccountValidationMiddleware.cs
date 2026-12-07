using System.IdentityModel.Tokens.Jwt;
using System.Security.Claims;
using GuildManagement.Data;
using GuildManagement.Services;
using Microsoft.AspNetCore.Authorization;
using Microsoft.EntityFrameworkCore;

namespace GuildManagement.Middleware;

/// <summary>
/// Mỗi request đã xác thực đều đọc DB để kiểm tra: tài khoản còn tồn tại, không bị khóa,
/// security stamp còn khớp (đổi mật khẩu làm token cũ vô hiệu) và jti chưa bị thu hồi (đăng xuất).
/// </summary>
public class AccountValidationMiddleware
{
    private readonly RequestDelegate _next;

    public AccountValidationMiddleware(RequestDelegate next)
    {
        _next = next;
    }

    public async Task InvokeAsync(HttpContext context, AppDbContext db, TokenRevocationService revocation)
    {
        if (context.User.Identity?.IsAuthenticated != true
            || context.GetEndpoint()?.Metadata.GetMetadata<IAllowAnonymous>() != null)
        {
            await _next(context);
            return;
        }

        var idValue = context.User.FindFirstValue(ClaimTypes.NameIdentifier);
        if (!int.TryParse(idValue, out var playerId))
        {
            await WriteUnauthorizedAsync(context, "Phiên đăng nhập không hợp lệ");
            return;
        }

        var player = await db.Players
            .AsNoTracking()
            .Where(p => p.PlayerId == playerId)
            .Select(p => new { p.IsLocked, p.PasswordHash })
            .FirstOrDefaultAsync();

        if (player is null)
        {
            await WriteUnauthorizedAsync(context, "Phiên đăng nhập không hợp lệ");
            return;
        }

        if (player.IsLocked)
        {
            await WriteUnauthorizedAsync(context, "Tài khoản đã bị khóa");
            return;
        }

        var stamp = context.User.FindFirstValue("stamp");
        if (!string.Equals(stamp, TokenService.ComputeStamp(player.PasswordHash), StringComparison.Ordinal))
        {
            await WriteUnauthorizedAsync(context, "Phiên đăng nhập đã hết hiệu lực, vui lòng đăng nhập lại");
            return;
        }

        var jti = context.User.FindFirstValue(JwtRegisteredClaimNames.Jti);
        if (!string.IsNullOrEmpty(jti) && revocation.IsRevoked(jti))
        {
            await WriteUnauthorizedAsync(context, "Phiên đăng nhập đã bị thu hồi, vui lòng đăng nhập lại");
            return;
        }

        await _next(context);
    }

    private static async Task WriteUnauthorizedAsync(HttpContext context, string message)
    {
        context.Response.StatusCode = StatusCodes.Status401Unauthorized;
        context.Response.ContentType = "application/json; charset=utf-8";
        await context.Response.WriteAsJsonAsync(new { message });
    }
}
