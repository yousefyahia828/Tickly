namespace Tickly.Api.Users;

public sealed class EmailVerificationToken : UserToken
{
    public EmailVerificationTokenType Type { get; init; }
}