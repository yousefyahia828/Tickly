using Tickly.Api.Database;
using Tickly.Api.Users;
using Tickly.Api.Users.Features.Info;

namespace Tickly.UnitTests.Users.Info;

public sealed class CancelEmailChangeHandlerTests : BaseHandlerTest
{
    [Fact]
    public async Task Handle_Should_ReturnNotFound_WhenUserDoesNotExist()
    {
        // Arrange
        var userId = Guid.NewGuid();
        await using var context = CreateDbContext();
        var handler = new CancelEmailChange.Handler(context);

        // Act
        var result = await handler.Handle(
            new CancelEmailChange.Command(userId), CancellationToken.None);

        // Assert
        result.IsFailure.ShouldBeTrue();
        result.Errors.ShouldContainThatItem(UserErrors.NotFound(userId));
    }

    [Fact]
    public async Task Handle_Should_ReturnNoPendingEmailFound_WhenNoPendingEmail()
    {
        // Arrange
        await using var context = CreateDbContext();
        var user = await SeedUserAsync(context);
        var handler = new CancelEmailChange.Handler(context);

        // Act
        var result = await handler.Handle(
            new CancelEmailChange.Command(user.Id), CancellationToken.None);

        // Assert
        result.IsFailure.ShouldBeTrue();
        result.Errors.ShouldContainThatItem(UserErrors.NoPendingEmailFound);
    }

    [Fact]
    public async Task Handle_Should_CancelPendingEmailAndDeleteTokens_WhenPendingEmailExists()
    {
        // Arrange
        await using var context = CreateDbContext();
        var user = await SeedUserAsync(context, pendingEmail: "new@test.com");
        await SeedTokenAsync(context, user.Id);

        var handler = new CancelEmailChange.Handler(context);

        // Act
        var result = await handler.Handle(
            new CancelEmailChange.Command(user.Id), CancellationToken.None);

        // Assert
        result.IsSuccess.ShouldBeTrue();

        context.ChangeTracker.Clear();
        var persistedUser = await context.Users.FindAsync(user.Id);
        persistedUser!.PendingEmail.ShouldBeNull();
        (await context.EmailVerificationTokens.CountAsync()).ShouldBe(0);
    }

    private static async Task<User> SeedUserAsync(
        ApplicationDbContext context,
        string? pendingEmail = null)
    {
        var user = User.Create("test", "user", "test@test.com", "hashed-password");
        user.VerifyEmail();
        if (!string.IsNullOrWhiteSpace(pendingEmail)) user.RequestEmailChange(pendingEmail);
        user.ClearDomainEvents();
        context.Users.Add(user);
        await context.SaveChangesAsync();
        return user;
    }

    private static async Task SeedTokenAsync(ApplicationDbContext context, Guid userId)
    {
        context.EmailVerificationTokens.Add(new Tickly.Api.Users.EmailVerificationToken
        {
            Id = Guid.NewGuid(),
            UserId = userId,
            CreatedOnUtc = DateTime.UtcNow,
            ExpiresOnUtc = DateTime.UtcNow.AddDays(1),
            Type = Tickly.Api.Users.EmailVerificationTokenType.EmailChangeVerification
        });
        await context.SaveChangesAsync();
    }
}
