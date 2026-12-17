namespace Tickly.Api.Authentication;

public static class CookieHelpers
{
    public const string RefreshTokenCookieName = "refresh_token";
    public const string DeviceIdCookieName = "device_id";
    public const string RefreshPath = "/api/auth";
    public const string DeviceIdPath = "/api";

    public static void SetRefreshCookie(
        HttpContext httpContext,
        string refreshToken,
        DateTime expiresOn)
    {
        httpContext.Response.Cookies.Append(
            RefreshTokenCookieName,
            refreshToken, new CookieOptions()
            {
                Path = RefreshPath,
                HttpOnly = true,
                Secure = true,
                SameSite = SameSiteMode.None,
                Expires = expiresOn
            });
    }

    public static void RemoveRefreshCookie(HttpContext httpContext)
    {
        httpContext.Response.Cookies.Delete(
            RefreshTokenCookieName,
            new CookieOptions
            {
                Path = RefreshPath,
                HttpOnly = true,
                Secure = true,
                SameSite = SameSiteMode.None
            });
    }

    public static string? GetRefreshCookie(HttpContext httpContext)
    {
        return httpContext.Request.Cookies[RefreshTokenCookieName];
    }

    public static void SetDeviceIdCookie(
        HttpContext httpContext,
        string deviceIdCookie)
    {
        httpContext.Response.Cookies.Append(
            DeviceIdCookieName,
            deviceIdCookie, new CookieOptions
            {
                Path = DeviceIdPath,
                HttpOnly = true,
                Secure = true,
                SameSite = SameSiteMode.None,
                Expires = DateTimeOffset.UtcNow.AddYears(1)
            });
    }

    public static string? GetDeviceIdCookie(HttpContext httpContext)
    {
        return httpContext.Request.Cookies[DeviceIdCookieName];
    }
}
