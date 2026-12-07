using System.Text.Json;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Authorization.Policy;

namespace GuildManagement.Authorization;

/// <summary>Trả 401/403 dạng JSON {"message": ...} khi policy authorization thất bại.</summary>
public class JsonAuthorizationMiddlewareResultHandler : IAuthorizationMiddlewareResultHandler
{
    private static readonly JsonSerializerOptions JsonOptions = new(JsonSerializerDefaults.Web);

    public async Task HandleAsync(RequestDelegate next, HttpContext context, AuthorizationPolicy policy,
        PolicyAuthorizationResult authorizeResult)
    {
        if (!authorizeResult.Challenged && !authorizeResult.Forbidden)
        {
            await next(context);
            return;
        }

        if (context.Response.HasStarted)
        {
            await next(context);
            return;
        }

        context.Response.StatusCode = authorizeResult.Challenged ? StatusCodes.Status401Unauthorized
            : StatusCodes.Status403Forbidden;
        context.Response.ContentType = "application/json; charset=utf-8";

        var message = authorizeResult.Challenged
            ? "Bạn cần đăng nhập để tiếp tục"
            : "Bạn không có quyền thực hiện chức năng này";

        await context.Response.WriteAsync(JsonSerializer.Serialize(new { message }, JsonOptions));
    }
}
