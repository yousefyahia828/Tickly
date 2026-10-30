namespace Tickly.Api.Users;

public sealed class RefreshToken : UserToken
{
    public string Token { get; set; } = string.Empty;
}
