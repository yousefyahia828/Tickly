using Tickly.Api.Authentication;
using Tickly.Api.Common;
using Tickly.Api.Database;
using Tickly.Api.Users;
using Tickly.Api.Users.Features.Auth;

namespace Tickly.UnitTests.Users.Auth;

public sealed class ResetPasswordHadlerTests : BaseHandlerTest
{
    [Fact]
    public async Task Handle_Should_ReturenFailure_WhenTokenIsInvalid()
    {
        // Arrange
        var context = CreateDbContext();

        var handler = new ResetPassword.Handler(
            context,
            Substitute.For<IDateTimeProvider>(),
            Substitute.For<IPasswordHasher>());

        var commmand = new ResetPassword.Command(Guid.NewGuid(), Guid.NewGuid(), "", "");

        // Act
        var result = await handler.Handle(commmand, CancellationToken.None);

        // Assert
        result.IsFailure.ShouldBeTrue();
        result.Errors.ShouldContainThatItem(UserErrors.InvalidPasswordResetToken);
    }

    [Fact]
    public async Task Handle_Should_ReturenFailure_WhenTokenIsExpired()
    {
        // Arrange
        var context = CreateDbContext();

        var utcNow = DateTime.UtcNow;
        var tokenId = Guid.NewGuid();

        var user = SeedUser(context);
        SeedPasswordResetToken(context, user.Id, tokenId, utcNow.AddDays(-1));
        await context.SaveChangesAsync();

        var dataTimeProvider = Substitute.For<IDateTimeProvider>();
        dataTimeProvider.UtcNow.Returns(utcNow);

        var handler = new ResetPassword.Handler(
            context,
            dataTimeProvider,
            Substitute.For<IPasswordHasher>());

        var commmand = new ResetPassword.Command(user.Id, tokenId, "", "");

        // Act
        var result = await handler.Handle(commmand, CancellationToken.None);

        // Assert
        result.IsFailure.ShouldBeTrue();
        result.Errors.ShouldContainThatItem(UserErrors.InvalidPasswordResetToken);
    }

    [Fact]
    public async Task Handle_Should_ReturnFailure_WhenNewPasswordIsTheSame()
    {
        // Arrange
        await using var context = CreateDbContext();

        const string newPassword = "conflicting-password";

        var utcNow = DateTime.UtcNow;
        var tokenId = Guid.NewGuid();

        var user = SeedUser(context);
        SeedPasswordResetToken(context, user.Id, tokenId, utcNow.AddDays(1));
        await context.SaveChangesAsync();

        var dateTimeProvider = Substitute.For<IDateTimeProvider>();
        dateTimeProvider.UtcNow.Returns(utcNow);

        var passwordHasher = Substitute.For<IPasswordHasher>();
        passwordHasher.Verify(Arg.Any<string>(), Arg.Any<string>()).Returns(true);

        var handler = new ResetPassword.Handler(context, dateTimeProvider, passwordHasher);
        var command = new ResetPassword.Command(user.Id, tokenId, newPassword, newPassword);

        // Act
        var result = await handler.Handle(command, CancellationToken.None);

        // Assert
        result.IsFailure.ShouldBeTrue();
        result.Errors.ShouldContainThatItem(UserErrors.SamePassword);
    }

    [Fact]
    public async Task Handle_Should_ReturnFailure_WhenCommandIsValid()
    {
        // Arrange
        await using var context = CreateDbContext();

        const string newPassword = "different-password";
        const string newPasswordHash = "new-password-hash";

        var utcNow = DateTime.UtcNow;
        var tokenId = Guid.NewGuid();

        var user = SeedUser(context);
        SeedPasswordResetToken(context, user.Id, tokenId, utcNow.AddDays(1));
        await context.SaveChangesAsync();

        var dateTimeProvider = Substitute.For<IDateTimeProvider>();
        dateTimeProvider.UtcNow.Returns(utcNow);

        var passwordHasher = Substitute.For<IPasswordHasher>();
        passwordHasher.Verify(Arg.Any<string>(), Arg.Any<string>()).Returns(false);
        passwordHasher.Hash(Arg.Any<string>()).Returns(newPasswordHash);

        var handler = new ResetPassword.Handler(context, dateTimeProvider, passwordHasher);
        var command = new ResetPassword.Command(user.Id, tokenId, newPassword, newPassword);

        // Act
        var result = await handler.Handle(command, CancellationToken.None);

        // Assert
        result.IsSuccess.ShouldBeTrue();

        var persistedUser = await context.Users.SingleAsync();
        persistedUser.PasswordHash.ShouldBe(newPasswordHash);

        (await context.PasswordResetTokens.CountAsync()).ShouldBe(0);
    }

    private static void SeedPasswordResetToken(
        ApplicationDbContext context,
        Guid userId,
        Guid tokenId,
        DateTime expiresOnUtc)
    {
        context.PasswordResetTokens.Add(new PasswordResetToken
        {
            Id = tokenId,
            UserId = userId,
            CreatedOnUtc = DateTime.UtcNow,
            ExpiresOnUtc = expiresOnUtc,
        });
    }

    private static User SeedUser(ApplicationDbContext context)
    {
        var user = User.Create("test", "user", "test@test.com", "hashed-password");
        user.ClearDomainEvents();
        context.Users.Add(user);
        return user;
    }
}
