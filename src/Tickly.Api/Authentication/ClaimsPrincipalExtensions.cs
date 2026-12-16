using System.Security.Claims;

namespace Tickly.Api.Authentication;

internal static class ClaimsPrincipalExtensions
{
    // The id of the session (the refresh token row) the access token was issued for.
    // Null for access tokens issued before session ids existed.
    public static Guid? GetSessionId(this ClaimsPrincipal? principal)
    {
        string? sessionId = principal?.FindFirstValue(CustomClaims.SessionId);

        return Guid.TryParse(sessionId, out Guid parsedSessionId) ?
            parsedSessionId
            : null;
    }

    public static Guid GetUserId(this ClaimsPrincipal? principal)
    {
        string? userId = principal?.FindFirstValue(ClaimTypes.NameIdentifier);

        return Guid.TryParse(userId, out Guid parsedUserId) ?
            parsedUserId :
            throw new ApplicationException("User id is unavailable");
    }
}
