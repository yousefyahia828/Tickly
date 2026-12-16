namespace Tickly.Api.Authentication;

internal sealed class ClientInfo(
    IHttpContextAccessor httpContextAccessor) : IClientInfo
{
    private const int MaxIpLength = 45; // an IPv6 address written as text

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

    public string? IpAddress
    {
        get
        {
            var address = httpContextAccessor.HttpContext?.Connection.RemoteIpAddress;

            if (address is null)
            {
                return null;
            }

            if (address.IsIPv4MappedToIPv6)
            {
                address = address.MapToIPv4();
            }

            var text = address.ToString();

            return text.Length > MaxIpLength ? text[..MaxIpLength] : text;
        }
    }
}
