namespace Tickly.Api.Authentication;

public interface IClientInfo
{
    string? DeviceName { get; }
    Guid? DeviceId { get; }
}
