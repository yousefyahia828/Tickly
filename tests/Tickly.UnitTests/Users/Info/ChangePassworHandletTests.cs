using Microsoft.Extensions.Options;
using Tickly.Api.Authentication;
using Tickly.Api.Common;
using Tickly.Api.Database;
using Tickly.Api.Users;
using Tickly.Api.Users.Features.Info;
using Tickly.Api.Settings;

namespace Tickly.UnitTests.Users.Info;

public sealed class ChangePasswordHandlerTests : BaseHandlerTest
{
    private const string CurrentPassword = "Current@123";
    private const string NewPassword = "New@12345";
    private const string CurrentHash = "current-hash";
    private const string NewHash = "new-hash";

    [Fact]
    public async Task Handle_Should_ReturnNotFound_WhenUserDoesNotExist()
    {
        // Arrange
        var userId = Guid.NewGuid();
        using var context = CreateDbContext();
        var passwordHasher = Substitute.For<IPasswordHasher>();
        var handler = new ChangePassword.Handler(
            context, passwordHasher,
            Substitute.For<ITokenProvider>(),
            Substitute.For<IDateTimeProvider>(),
            Substitute.For<IOptions<RefreshTokenSettings>>());

        // Act
        var result = await handler.Handle(new ChangePassword.Command(userId, CurrentPassword, NewPassword, NewPassword), CancellationToken.None);

        // Assert
        result.IsFailure.ShouldBeTrue();
        result.Errors.ShouldContainThatItem(UserErrors.NotFound(userId));

        passwordHasher.DidNotReceiveWithAnyArgs().Verify(default!, default!);
        passwordHasher.DidNotReceiveWithAnyArgs().Hash(default!);
    }

    [Fact]
    public async Task Handle_Should_ReturnInvalidPassword_WhenCurrentPasswordIsIncorrect()
    {
        // Arrange
        using var context = CreateDbContext();
        var userId = await SeedUserAsync(context, CurrentHash);

        var passwordHasher = Substitute.For<IPasswordHasher>();
        passwordHasher.Verify(CurrentPassword, CurrentHash).Returns(false);
        var handler = new ChangePassword.Handler(
            context, passwordHasher,
            Substitute.For<ITokenProvider>(),
            Substitute.For<IDateTimeProvider>(),
            Substitute.For<IOptions<RefreshTokenSettings>>());

        // Act
        var result = await handler.Handle(new ChangePassword.Command(userId, CurrentPassword, NewPassword, NewPassword), CancellationToken.None);

        // Assert
        result.IsFailure.ShouldBeTrue();
        result.Errors.ShouldContainThatItem(UserErrors.InvalidPassword);

        passwordHasher.DidNotReceive().Hash(Arg.Any<string>());

        var user = await context.Users.FindAsync(userId);
        user!.PasswordHash.ShouldBe(CurrentHash);
    }

    [Fact]
    public async Task Handle_Should_ReturnSamePassword_WhenNewPasswordMatchesCurrent()
    {
        // Arrange
        using var context = CreateDbContext();
        var userId = await SeedUserAsync(context, CurrentHash);

        var passwordHasher = Substitute.For<IPasswordHasher>();
        passwordHasher.Verify(CurrentPassword, CurrentHash).Returns(true);
        passwordHasher.Verify(CurrentPassword, CurrentHash).Returns(true);
        var handler = new ChangePassword.Handler(
            context, passwordHasher,
            Substitute.For<ITokenProvider>(),
            Substitute.For<IDateTimeProvider>(),
            Substitute.For<IOptions<RefreshTokenSettings>>());

        // Act
        var result = await handler.Handle(
            new ChangePassword.Command(userId, CurrentPassword, CurrentPassword, CurrentPassword), CancellationToken.None);

        // Assert
        result.IsFailure.ShouldBeTrue();
        result.Errors.ShouldContainThatItem(UserErrors.SamePassword);

        passwordHasher.DidNotReceive().Hash(Arg.Any<string>());

        var user = await context.Users.FindAsync(userId);
        user!.PasswordHash.ShouldBe(CurrentHash);
    }

    [Fact]
    public async Task Handle_Should_ChangePassword_WhenRequestIsValid()
    {
        // Arrange
        using var context = CreateDbContext();
        var userId = await SeedUserAsync(context, CurrentHash);

        var passwordHasher = Substitute.For<IPasswordHasher>();
        passwordHasher.Verify(CurrentPassword, CurrentHash).Returns(true);
        passwordHasher.Verify(NewPassword, CurrentHash).Returns(false);
        passwordHasher.Hash(NewPassword).Returns(NewHash);
        var handler = new ChangePassword.Handler(
            context, passwordHasher,
            Substitute.For<ITokenProvider>(),
            Substitute.For<IDateTimeProvider>(),
            Substitute.For<IOptions<RefreshTokenSettings>>());

        // Act
        var result = await handler.Handle(new ChangePassword.Command(userId, CurrentPassword, NewPassword, NewPassword), CancellationToken.None);

        // Assert
        result.IsSuccess.ShouldBeTrue();

        passwordHasher.Received(1).Hash(NewPassword);

        var user = await context.Users.AsNoTracking().FirstAsync(u => u.Id == userId);
        user.PasswordHash.ShouldBe(NewHash);
    }

    private static async Task<Guid> SeedUserAsync(
        ApplicationDbContext dbContext,
        string passwordHash)
    {
        User user = User.Create(
            "fname",
            "lname",
            "test@test.com",
            passwordHash);

        dbContext.Users.Add(user);

        await dbContext.SaveChangesAsync();

        return user.Id;
    }
}
