using Microsoft.Extensions.Options;
using Tickly.Api.Authentication;
using Tickly.Api.Common;
using Tickly.Api.Database;
using Tickly.Api.Users;
using Tickly.Api.Users.Features.Auth;

namespace Tickly.UnitTests.Users.Auth;

public sealed class RefreshHandlerTests : BaseHandlerTest
{
    private const string Token = "refresh-token";

    [Fact]
    public async Task Handle_Should_ReturnFailure_WhenTokenDoesNotExists()
    {
        // Arrange
        await using var context = CreateDbContext();
        var handler = new Refresh.Handler(
            context,
            Substitute.For<IDateTimeProvider>(),
            Substitute.For<ITokenProvider>(),
            Substitute.For<IOptions<RefreshTokenSettings>>(),
            Substitute.For<IClientInfo>());

        // Act
        var result = await handler.Handle(
            new Refresh.Command(Token),
            CancellationToken.None);

        // Assert
        result.IsFailure.ShouldBeTrue();
        result.Errors.ShouldContainThatItem(UserErrors.InvalidRefreshToken);
    }

    [Fact]
    public async Task Handle_Should_ReturnFailure_WhenTokenIsExpired()
    {
        // Arrange
        var utcNow = DateTime.UtcNow;

        await using var context = CreateDbContext();
        var user = SeedUser(context);
        SeedRefreshToken(context, user.Id, utcNow.AddDays(-1));
        await context.SaveChangesAsync();

        IDateTimeProvider dateTimeProvider = Substitute.For<IDateTimeProvider>();
        dateTimeProvider.UtcNow.Returns(utcNow);

        IOptions<RefreshTokenSettings> settings = Substitute.For<IOptions<RefreshTokenSettings>>();
        settings.Value.Returns(new RefreshTokenSettings
        {
            ExpirationInDays = 7
        });

        var handler = new Refresh.Handler(
            context,
            dateTimeProvider,
            Substitute.For<ITokenProvider>(),
            settings,
            Substitute.For<IClientInfo>());

        // Act
        var result = await handler.Handle(
            new Refresh.Command(Token),
            CancellationToken.None);

        // Assert
        result.IsFailure.ShouldBeTrue();
        result.Errors.ShouldContainThatItem(UserErrors.InvalidRefreshToken);
    }

    [Fact]
    public async Task Handle_Should_ReturnSuccess_WhenTokenIsValid()
    {
        // Arrange
        var utcNow = DateTime.UtcNow;

        await using var context = CreateDbContext();
        var user = SeedUser(context);
        SeedRefreshToken(context, user.Id, utcNow.AddDays(7));
        await context.SaveChangesAsync();

        ITokenProvider tokenProvider = Substitute.For<ITokenProvider>();
        tokenProvider.Create(Arg.Any<User>(), Arg.Any<Guid>()).Returns("access-token");
        tokenProvider.GenerateRefreshToken().Returns("new-refresh-token");

        IDateTimeProvider dateTimeProvider = Substitute.For<IDateTimeProvider>();
        dateTimeProvider.UtcNow.Returns(utcNow);

        IOptions<RefreshTokenSettings> options = Substitute.For<IOptions<RefreshTokenSettings>>();
        options.Value.Returns(new RefreshTokenSettings
        {
            ExpirationInDays = 7
        });

        IClientInfo clientInfo = Substitute.For<IClientInfo>();
        clientInfo.DeviceName.Returns("Firefox on Linux");
        clientInfo.IpAddress.Returns("198.51.100.4");

        var handler = new Refresh.Handler(
            context,
            dateTimeProvider,
            tokenProvider,
            options,
            clientInfo);

        // Act
        var result = await handler.Handle(
            new Refresh.Command(Token),
            CancellationToken.None);

        // Assert
        result.IsSuccess.ShouldBeTrue();
        result.Value.AccessToken.ShouldBe("access-token");
        result.Value.RefreshToken.ShouldBe("new-refresh-token");

        var refreshToken = await context.RefreshTokens.SingleAsync();
        refreshToken.Token.ShouldBe(result.Value.RefreshToken);
        refreshToken.ExpiresOnUtc.ShouldBe(result.Value.RefreshTokenExpiration);
        refreshToken.DeviceName.ShouldBe("Firefox on Linux");
        refreshToken.IpAddress.ShouldBe("198.51.100.4");
        refreshToken.LastUsedOnUtc.ShouldBe(utcNow);
        tokenProvider.Received(1).Create(Arg.Any<User>(), refreshToken.Id);
    }

    private static void SeedRefreshToken(ApplicationDbContext context, Guid userId, DateTime expiration)
    {
        context.RefreshTokens.Add(new RefreshToken
        {
            Id = Guid.NewGuid(),
            Token = Token,
            UserId = userId,
            ExpiresOnUtc = expiration
        });
    }

    private static User SeedUser(ApplicationDbContext context)
    {
        var user = User.Create(
            "test",
            "user",
            "test@test.com",
            "hashed-password");

        context.Users.Add(user);
        return user;
    }
}
