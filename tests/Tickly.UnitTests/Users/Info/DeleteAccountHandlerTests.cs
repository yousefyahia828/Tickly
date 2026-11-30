using Tickly.Api.Common;
using Tickly.Api.Authentication;
using Tickly.Api.Database;
using Tickly.Api.Users;
using Tickly.Api.Users.Features.Info;

namespace Tickly.UnitTests.Users.Info;

public sealed class DeleteAccountHandlerTests : BaseHandlerTest
{
    private const string Password = "password123";
    private const string PasswordHash = "hashed-password";

    [Fact]
    public async Task Handle_Should_ReturnNotFound_WhenUserDoesNotExist()
    {
        // Arrange
        var userId = Guid.NewGuid();
        await using var context = CreateDbContext();
        var passwordHasher = Substitute.For<IPasswordHasher>();
        var handler = new DeleteAccount.Handler(context, passwordHasher);

        // Act
        var result = await handler.Handle(
            new DeleteAccount.Command(userId, Password), CancellationToken.None);

        // Assert
        result.IsFailure.ShouldBeTrue();
        result.Errors.ShouldContainThatItem(UserErrors.NotFound(userId));
    }

    [Fact]
    public async Task Handle_Should_ReturnInvalidPassword_WhenPasswordIsIncorrect()
    {
        // Arrange
        await using var context = CreateDbContext();
        var userId = await SeedUserAsync(context, PasswordHash);

        var passwordHasher = Substitute.For<IPasswordHasher>();
        passwordHasher.Verify(Password, PasswordHash).Returns(false);

        var handler = new DeleteAccount.Handler(context, passwordHasher);

        // Act
        var result = await handler.Handle(
            new DeleteAccount.Command(userId, Password), CancellationToken.None);

        // Assert
        result.IsFailure.ShouldBeTrue();
        result.Errors.ShouldContainThatItem(UserErrors.InvalidPassword);

        // User must not be deleted
        var user = await context.Users.FindAsync(userId);
        user.ShouldNotBeNull();
    }

    [Fact]
    public async Task Handle_Should_DeleteUserAndRelatedData_WhenPasswordIsValid()
    {
        // Arrange
        await using var context = CreateDbContext();
        var userId = await SeedUserAsync(context, PasswordHash);

        var passwordHasher = Substitute.For<IPasswordHasher>();
        passwordHasher.Verify(Password, PasswordHash).Returns(true);

        var handler = new DeleteAccount.Handler(context, passwordHasher);

        // Act
        var result = await handler.Handle(
            new DeleteAccount.Command(userId, Password), CancellationToken.None);

        // Assert
        result.IsSuccess.ShouldBeTrue();
        (await context.Users.FindAsync(userId)).ShouldBeNull();
    }

    private static async Task<Guid> SeedUserAsync(ApplicationDbContext context, string passwordHash)
    {
        var user = User.Create("test", "user", "test@test.com", passwordHash);
        context.Users.Add(user);
        await context.SaveChangesAsync();
        return user.Id;
    }
}
