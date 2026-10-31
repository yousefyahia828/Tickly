using Tickly.Api.Database;
using Tickly.Api.Users;
using Tickly.Api.Users.Features.Info;

namespace Tickly.UnitTests.Users.Info;

public sealed class RequestEmailChangeHandlerTests : BaseHandlerTest
{
    private const string Email = "test@test.com";
    private const string NewEmail = "new@test.com";

    [Fact]
    public async Task Handle_Should_ReturnNotFound_WhenUserDoesNotExist()
    {
        // Arrange
        var userId = Guid.NewGuid();

        await using var context = CreateDbContext();

        var command = new RequestEmailChange.Command(userId, NewEmail);
        var handler = new RequestEmailChange.Handler(context);

        // Act
        var result = await handler.Handle(command, CancellationToken.None);

        // Assert
        result.IsFailure.ShouldBeTrue();
        result.Errors.ShouldContainThatItem(UserErrors.NotFound(userId));
    }

    [Fact]
    public async Task Handle_Should_ReturnFailure_When_EmailNotVerified()
    {
        // Arrange
        await using var context = CreateDbContext();
        var user = await SeedUserAsync(context, Email, verifyEmail: false);

        var command = new RequestEmailChange.Command(user.Id, NewEmail);
        var handler = new RequestEmailChange.Handler(context);

        // Act
        var result = await handler.Handle(command, CancellationToken.None);
        context.ChangeTracker.Clear();

        // Assert
        result.IsFailure.ShouldBeTrue();
        result.Errors.ShouldContainThatItem(UserErrors.EmailNotVerified);

        var persistedUser = await context.Users.SingleAsync();
        persistedUser.PendingEmail.ShouldBeNull();

        (await context.OutboxMessages.CountAsync()).ShouldBe(0);
    }

    [Fact]
    public async Task Handle_Should_ReturnConflict_WhenNewEmailIsTheSameAsCurrent()
    {
        // Arrange
        await using var context = CreateDbContext();
        var user = await SeedUserAsync(context, Email);

        var command = new RequestEmailChange.Command(user.Id, Email);
        var handler = new RequestEmailChange.Handler(context);

        // Act
        var result = await handler.Handle(command, CancellationToken.None);
        context.ChangeTracker.Clear();

        // Assert
        result.IsFailure.ShouldBeTrue();
        result.Errors.ShouldContainThatItem(UserErrors.SameEmail);

        var persistedUser = await context.Users.SingleAsync();
        persistedUser.PendingEmail.ShouldBeNull();

        (await context.OutboxMessages.CountAsync()).ShouldBe(0);
    }

    [Fact]
    public async Task Handle_Should_SetPendingEmailAndPersistOutboxMessage_WhenCommandIsValid()
    {

        // Arrange
        await using var context = CreateDbContext();
        var user = await SeedUserAsync(context, Email);

        var command = new RequestEmailChange.Command(user.Id, NewEmail);
        var handler = new RequestEmailChange.Handler(context);

        // Act
        var result = await handler.Handle(command, CancellationToken.None);
        context.ChangeTracker.Clear();

        // Assert
        result.IsSuccess.ShouldBeTrue();

        var persistedUser = await context.Users.SingleAsync();
        persistedUser.PendingEmail.ShouldBe(NewEmail);
        persistedUser.Email.ShouldBe(Email);

        (await context.OutboxMessages.CountAsync()).ShouldBe(1);
    }

    private static async Task<User> SeedUserAsync(
        ApplicationDbContext dbContext,
        string email,
        bool verifyEmail = true)
    {
        var user = User.Create(
            "test",
            "user",
            email,
            "hashed-password");

        if (verifyEmail)
        {
            user.VerifyEmail();
        }

        user.ClearDomainEvents();

        dbContext.Users.Add(user);
        await dbContext.SaveChangesAsync();

        return user;
    }
}
