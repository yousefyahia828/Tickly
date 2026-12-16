namespace Tickly.Api.Users;

public sealed class RefreshToken : UserToken
{
    public string Token { get; set; } = string.Empty;

    public string? DeviceName { get; set; }

    public string? IpAddress { get; set; }

    public DateTime? LastUsedOnUtc { get; set; }
}
