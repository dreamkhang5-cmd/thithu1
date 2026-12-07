using System.Net;
using GuildManagement.Exceptions;
using Microsoft.AspNetCore.Http;
using MySqlConnector;

namespace GuildManagement.Middleware;

/// <summary>Bắt mọi exception và trả JSON {"message": "..."} tiếng Việt, không lộ stack trace/SQL.</summary>
public class ExceptionHandlingMiddleware
{
    private readonly RequestDelegate _next;
    private readonly ILogger<ExceptionHandlingMiddleware> _logger;

    public ExceptionHandlingMiddleware(RequestDelegate next, ILogger<ExceptionHandlingMiddleware> logger)
    {
        _next = next;
        _logger = logger;
    }

    public async Task InvokeAsync(HttpContext context)
    {
        try
        {
            await _next(context);
        }
        catch (AppException ex)
        {
            _logger.LogWarning(ex, "Lỗi nghiệp vụ: {Message}", ex.Message);
            await WriteMessageAsync(context, ex.StatusCode, ex.Message);
        }
        catch (MySqlException ex) when (ex.Number == 1062)
        {
            _logger.LogWarning(ex, "Vi phạm ràng buộc duy nhất");
            await WriteMessageAsync(context, StatusCodes.Status409Conflict, "Dữ liệu đã tồn tại");
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Lỗi hệ thống không xác định");
            await WriteMessageAsync(context, StatusCodes.Status500InternalServerError, "Đã xảy ra lỗi hệ thống");
        }
    }

    private static async Task WriteMessageAsync(HttpContext context, int statusCode, string message)
    {
        if (context.Response.HasStarted)
        {
            return;
        }

        context.Response.Clear();
        context.Response.StatusCode = statusCode;
        context.Response.ContentType = "application/json; charset=utf-8";
        await context.Response.WriteAsJsonAsync(new { message });
    }
}
