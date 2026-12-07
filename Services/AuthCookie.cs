namespace GuildManagement.Services;

/// <summary>Cookie chứa JWT. HttpOnly, SameSite=Lax, Secure=SameAsRequest (để chạy HTTP localhost).</summary>
public static class AuthCookie
{
    public const string Name = "auth_token";

    public static void Append(HttpResponse response, string token, DateTimeOffset expiresAt)
    {
        response.Cookies.Append(Name, token, new CookieOptions
        {
            HttpOnly = true,
            SameSite = SameSiteMode.Lax,
            Secure = response.HttpContext.Request.IsHttps,
            Path = "/",
            Expires = expiresAt
        });
    }

    public static void Delete(HttpResponse response)
    {
        response.Cookies.Delete(Name, new CookieOptions
        {
            HttpOnly = true,
            SameSite = SameSiteMode.Lax,
            Secure = response.HttpContext.Request.IsHttps,
            Path = "/"
        });
    }
}
