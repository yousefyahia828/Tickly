using Tickly.Api.Database;
using Tickly.Api.Users;
using Tickly.Api.Users.Features.Info;

namespace Tickly.UnitTests.Users.Info;

public sealed class RequestPendingEmailVerificationHandlerTests : BaseHandlerTest
{
    [Fact]
    public async Task Handle_Should_ReturnNotFound_WhenUserDoesNotExist()
    {
        // Arrange
        var userId = Guid.NewGuid();
        await using var context = CreateDbContext();
        var handler = new RequestPendingEmailVerification.Handler(context);

        // Act
        var result = await handler.Handle(
            new RequestPendingEmailVerification.Command(userId), CancellationToken.None);

        // Assert
        result.IsFailure.ShouldBeTrue();
        result.Errors.ShouldContainThatItem(UserErrors.NotFound(userId));
    }

    [Fact]
    public async Task Handle_Should_ReturnEmailNotVerified_WhenUserEmailIsNotVerified()
    {
        // Arrange
        await using var context = CreateDbContext();
        var user = await SeedUserAsync(context, emailVerified: false);
        var handler = new RequestPendingEmailVerification.Handler(context);

        // Act
        var result = await handler.Handle(
            new RequestPendingEmailVerification.Command(user.Id), CancellationToken.None);

        // Assert
        result.IsFailure.ShouldBeTrue();
        result.Errors.ShouldContainThatItem(UserErrors.EmailNotVerified);
    }

    [Fact]
    public async Task Handle_Should_ReturnNoPendingEmailFound_WhenNoPendingEmail()
    {
        // Arrange
        await using var context = CreateDbContext();
        var user = await SeedUserAsync(context, emailVerified: true);
        var handler = new RequestPendingEmailVerification.Handler(context);

        // Act
        var result = await handler.Handle(
            new RequestPendingEmailVerification.Command(user.Id), CancellationToken.None);

        // Assert
        result.IsFailure.ShouldBeTrue();
        result.Errors.ShouldContainThatItem(UserErrors.NoPendingEmailFound);
    }

    [Fact]
    public async Task Handle_Should_RaiseDomainEvent_WhenUserHasPendingEmail()
    {
        // Arrange
        await using var context = CreateDbContext();
        var user = await SeedUserAsync(context, emailVerified: true, pendingEmail: "new@test.com");
        var handler = new RequestPendingEmailVerification.Handler(context);

        // Act
        var result = await handler.Handle(
            new RequestPendingEmailVerification.Command(user.Id), CancellationToken.None);

        // Assert
        result.IsSuccess.ShouldBeTrue();
        (await context.OutboxMessages.CountAsync()).ShouldBe(1);
    }

    private static async Task<User> SeedUserAsync(
        ApplicationDbContext context,
        bool emailVerified,
        string? pendingEmail = null)
    {
        var user = User.Create("test", "user", "test@test.com", "hashed-password");
        if (emailVerified) user.VerifyEmail();
        if (!string.IsNullOrWhiteSpace(pendingEmail)) user.RequestEmailChange(pendingEmail);
        user.ClearDomainEvents();
        context.Users.Add(user);
        await context.SaveChangesAsync();
        return user;
    }
}
