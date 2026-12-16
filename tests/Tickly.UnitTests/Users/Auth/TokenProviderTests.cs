using Microsoft.Extensions.Configuration;
using Microsoft.IdentityModel.JsonWebTokens;
using Tickly.Api.Authentication;
using Tickly.Api.Common;
using Tickly.Api.Users;

namespace Tickly.UnitTests.Users.Auth;

public sealed class TokenProviderTests
{
    [Fact]
    public void Create_Should_IncludeTheSessionIdClaim()
    {
        // Arrange
        var configuration = new ConfigurationBuilder()
            .AddInMemoryCollection(new Dictionary<string, string?>
            {
                ["Jwt:Secret"] = "super-secret-key-for-tests-0123456789-abcdefghij",
                ["Jwt:Issuer"] = "tickly-tests",
                ["Jwt:Audience"] = "tickly-tests",
                ["Jwt:ExpirationInMinutes"] = "15"
            })
            .Build();

        var dateTimeProvider = Substitute.For<IDateTimeProvider>();
        dateTimeProvider.UtcNow.Returns(DateTime.UtcNow);

        var tokenProvider = new TokenProvider(configuration, dateTimeProvider);
        var user = User.Create("test", "user", "test@test.com", "hashed-password");
        var sessionId = Guid.CreateVersion7();

        // Act
        var token = tokenProvider.Create(user, sessionId);

        // Assert
        var jwt = new JsonWebTokenHandler().ReadJsonWebToken(token);
        jwt.GetClaim(ClaimsPrincipalExtensions.SessionIdClaimType).Value.ShouldBe(sessionId.ToString());
    }
}
