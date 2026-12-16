using System.Security.Claims;
using Tickly.Api.Authentication;

namespace Tickly.UnitTests.Users.Auth;

public sealed class ClaimsPrincipalExtensionsTests
{
    [Fact]
    public void GetSessionId_Should_ReturnTheSessionId_WhenTheClaimIsPresent()
    {
        // Arrange
        var sessionId = Guid.CreateVersion7();
        var principal = CreatePrincipal(sessionId.ToString());

        // Act
        var result = principal.GetSessionId();

        // Assert
        result.ShouldBe(sessionId);
    }

    [Theory]
    [InlineData(null)]
    [InlineData("not-a-guid")]
    public void GetSessionId_Should_ReturnNull_WhenTheClaimIsMissingOrInvalid(string? value)
    {
        // Arrange
        var principal = CreatePrincipal(value);

        // Act
        var result = principal.GetSessionId();

        // Assert
        result.ShouldBeNull();
    }

    private static ClaimsPrincipal CreatePrincipal(string? sessionId)
    {
        var claims = new List<Claim>();

        if (sessionId is not null)
        {
            claims.Add(new Claim(ClaimsPrincipalExtensions.SessionIdClaimType, sessionId));
        }

        return new ClaimsPrincipal(new ClaimsIdentity(claims, "test"));
    }
}
