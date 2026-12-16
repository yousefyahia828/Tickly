using Microsoft.Extensions.Options;
using Tickly.Api.Authentication;
using Tickly.Api.Common;
using Tickly.Api.Database;
using Tickly.Api.Users;
using Tickly.Api.Users.Features.Auth;

namespace Tickly.UnitTests.Users.Auth;

public sealed class LoginHandlerTests : BaseHandlerTest
{
    private const string Email = "test@example.com";
    private const string Password = "invalid-password";

    [Fact]
    public async Task Handle_Should_ReturnFailure_WhenUserDoesNotExist()
    {
        // Arrange
        await using ApplicationDbContext context = CreateDbContext();
        var handler = new Login.Handler(
            context,
            Substitute.For<IPasswordHasher>(),
            Substitute.For<ITokenProvider>(),
            Substitute.For<IDateTimeProvider>(),
            Substitute.For<IOptions<RefreshTokenSettings>>(),
            Substitute.For<IClientInfo>());

        // Act
        var result = await handler.Handle(
            new Login.Command(Email, Password),
            CancellationToken.None);

        // Assert
        result.IsFailure.ShouldBeTrue();
        result.Errors.ShouldContainThatItem(UserErrors.InvalidCredentials);
    }

    [Fact]
    public async Task Handle_Should_ReturnFailure_WhenPasswordIsInvalid()
    {
        // Arrange
        await using ApplicationDbContext context = CreateDbContext();
        await SeedUserAsync(context);

        IPasswordHasher passwordHasher = Substitute.For<IPasswordHasher>();
        passwordHasher.Verify(Arg.Any<string>(), Arg.Any<string>()).Returns(false);

        var handler = new Login.Handler(
            context,
            passwordHasher,
            Substitute.For<ITokenProvider>(),
            Substitute.For<IDateTimeProvider>(),
            Substitute.For<IOptions<RefreshTokenSettings>>(),
            Substitute.For<IClientInfo>());

        // Act
        var result = await handler.Handle(
            new Login.Command(Email, Password),
            CancellationToken.None);

        // Assert
        result.IsFailure.ShouldBeTrue();
        result.Errors.ShouldContainThatItem(UserErrors.InvalidCredentials);
    }

    [Fact]
    public async Task Handle_Should_ReturnTokensAndPersistRefreshToken_WhenCredentialsAreValid()
    {
        // Arrange
        await using ApplicationDbContext context = CreateDbContext();
        await SeedUserAsync(context);

        IPasswordHasher passwordHasher = Substitute.For<IPasswordHasher>();
        passwordHasher.Verify(Arg.Any<string>(), Arg.Any<string>()).Returns(true);

        ITokenProvider tokenProvider = Substitute.For<ITokenProvider>();
        tokenProvider.Create(Arg.Any<User>(), Arg.Any<Guid>()).Returns("access-token");
        tokenProvider.GenerateRefreshToken().Returns("refresh-token");

        IDateTimeProvider dateTimeProvider = Substitute.For<IDateTimeProvider>();
        dateTimeProvider.UtcNow.Returns(DateTime.UtcNow);

        IOptions<RefreshTokenSettings> options = Substitute.For<IOptions<RefreshTokenSettings>>();
        options.Value.Returns(new RefreshTokenSettings
        {
            ExpirationInDays = 7
        });

        IClientInfo clientInfo = Substitute.For<IClientInfo>();
        clientInfo.DeviceName.Returns("Chrome on Windows");
        clientInfo.IpAddress.Returns("203.0.113.7");

        var handler = new Login.Handler(context, passwordHasher, tokenProvider, dateTimeProvider, options, clientInfo);

        // Act
        var result = await handler.Handle(
            new Login.Command(Email, Password),
            CancellationToken.None);

        // Assert
        result.IsSuccess.ShouldBeTrue();
        result.Value.AccessToken.ShouldBe("access-token");
        result.Value.RefreshToken.ShouldBe("refresh-token");

        RefreshToken refreshToken = await context.RefreshTokens.SingleAsync();
        refreshToken.Token.ShouldBe("refresh-token");
        refreshToken.ExpiresOnUtc.ShouldBeGreaterThan(dateTimeProvider.UtcNow);
        refreshToken.DeviceName.ShouldBe("Chrome on Windows");
        refreshToken.IpAddress.ShouldBe("203.0.113.7");
        refreshToken.LastUsedOnUtc.ShouldBe(dateTimeProvider.UtcNow);
        tokenProvider.Received(1).Create(Arg.Any<User>(), refreshToken.Id);
    }

    private static async Task SeedUserAsync(ApplicationDbContext context)
    {
        context.Users.Add(User.Create(
            "test",
            "user",
            Email,
            "hashed-password"));

        await context.SaveChangesAsync();
    }
}
