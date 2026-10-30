using Josephan.CQRS;
using Tickly.Api.Database;
using Tickly.Api.Users;
using Tickly.Api.Users.Features.Auth;

namespace Tickly.UnitTests.Users.Auth;

public sealed class RequestEmailVerificationHandlerTests : BaseHandlerTest
{
    [Fact]
    public async Task Handle_Should_ReturnSuccess_AndEnqueueOutboxMessage_WhenUserIsUnverified()
    {
        // Arrange
        await using ApplicationDbContext context = CreateDbContext();
        var user = await SeedUserAsync(context);
        var handler = new RequestEmailVerification.Handler(context);

        // Act
        Result result = await handler.Handle(
            new RequestEmailVerification.Command(user.Id),
            CancellationToken.None);

        // Assert
        result.IsSuccess.ShouldBeTrue();
        (await context.OutboxMessages.CountAsync()).ShouldBe(1);
    }

    [Fact]
    public async Task Handle_Should_ReturnNotFound_AndNotEnqueueOutboxMessage_WhenUserDoesNotExist()
    {
        // Arrange
        var userId = Guid.NewGuid();
        await using ApplicationDbContext context = CreateDbContext();
        var handler = new RequestEmailVerification.Handler(context);

        // Act
        Result result = await handler.Handle(
            new RequestEmailVerification.Command(userId),
            CancellationToken.None);

        // Assert
        result.IsFailure.ShouldBeTrue();
        result.Errors.ShouldContainThatItem(UserErrors.NotFound(userId));
        (await context.OutboxMessages.CountAsync()).ShouldBe(0);
    }

    [Fact]
    public async Task Handle_Should_ReturnEmailAlreadyVerified_AndNotEnqueueOutboxMessage_WhenEmailIsVerified()
    {
        // Arrange
        await using ApplicationDbContext context = CreateDbContext();
        var user = await SeedUserAsync(context, emailVerified: true);
        var handler = new RequestEmailVerification.Handler(context);

        // Act
        Result result = await handler.Handle(
            new RequestEmailVerification.Command(user.Id),
            CancellationToken.None);

        // Assert
        result.IsFailure.ShouldBeTrue();
        result.Errors.ShouldContainThatItem(UserErrors.EmailAlreadyVerified);
        (await context.OutboxMessages.CountAsync()).ShouldBe(0);
    }

    private static async Task<User> SeedUserAsync(
        ApplicationDbContext context,
        bool emailVerified = false)
    {
        var user = User.Create("test", "user", "test@test.com", "hashed-password");
        if (emailVerified) user.VerifyEmail();
        user.ClearDomainEvents();
        context.Users.Add(user);
        await context.SaveChangesAsync();
        return user;
    }
}