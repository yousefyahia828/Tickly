namespace Tickly.Api.Authentication;

public static class CookieHelpers
{
    public const string RefreshTokenCookieName = "refresh_token";
    public const string AuthRoute = "/api/auth";

    public static void SetRefreshCookie(
        HttpContext httpContext,
        string refreshToken,
        DateTime expiresOn)
    {
        httpContext.Response.Cookies.Append(RefreshTokenCookieName, refreshToken, new CookieOptions()
        {
            Path = AuthRoute,
            HttpOnly = true,
            Secure = true,
            SameSite = SameSiteMode.None,
            Expires = expiresOn
        });
    }

    public static void RemoveRefreshCookie(HttpContext httpContext)
    {
        httpContext.Response.Cookies.Delete(RefreshTokenCookieName, new CookieOptions
        {
            Path = AuthRoute,
            HttpOnly = true,
            Secure = true,
            SameSite = SameSiteMode.None
        });
    }

    public static string? GetRefreshCookie(HttpContext httpContext)
    {
        return httpContext.Request.Cookies[RefreshTokenCookieName];
    }
}
