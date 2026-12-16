namespace Tickly.Api.Authentication;

public interface IClientInfo
{
    string? DeviceName { get; }

    string? IpAddress { get; }
}
