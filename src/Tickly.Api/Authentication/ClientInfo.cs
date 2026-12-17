namespace Tickly.Api.Authentication;

internal sealed class ClientInfo(
    IHttpContextAccessor httpContextAccessor) : IClientInfo
{
    public string? DeviceName
    {
        get
        {
            var httpContext = httpContextAccessor.HttpContext;

            return httpContext is null
                ? null
                : DeviceNameParser.Parse(httpContext.Request.Headers.UserAgent.ToString());
        }
    }

    public Guid? DeviceId
    {
        get
        {
            var httpContext = httpContextAccessor.HttpContext;

            var deviceIdCookie = httpContext?.Request.Cookies[CookieHelpers.DeviceIdCookieName];

            if (string.IsNullOrWhiteSpace(deviceIdCookie) ||
                !Guid.TryParse(deviceIdCookie, out var deviceId) ||
                deviceId == Guid.Empty)
            {
                return null;
            }

            return deviceId;
        }
    }
}
