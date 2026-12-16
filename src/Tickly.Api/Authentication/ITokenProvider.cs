using Tickly.Api.Users;

namespace Tickly.Api.Authentication;

public interface ITokenProvider
{
    string Create(User user, Guid sessionId);

    string GenerateRefreshToken();
}
