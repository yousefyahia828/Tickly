using Josephan.CQRS;
using Tickly.Api.Database;
using Tickly.Api.Users;
using Tickly.Api.Users.Features.Auth;

namespace Tickly.UnitTests.Users.Auth;

public sealed class RequestPasswordResetHandlerTests : BaseHandlerTest
{
    private const string Email = "test@test.com";

    [Fact]
    public async Task Handle_Should_ReturnSuccess_AndEnqueueOutboxMessage_WhenUserExists()
    {
        // Arrange
        await using ApplicationDbContext context = CreateDbContext();
        await SeedUserAsync(context, Email);
        var handler = new RequestPasswordReset.Handler(context);

        // Act
        var result = await handler.Handle(
            new RequestPasswordReset.Command(Email),
            CancellationToken.None);

        // Assert
        result.IsSuccess.ShouldBeTrue();
        (await context.OutboxMessages.CountAsync()).ShouldBe(1);
    }

    [Fact]
    public async Task Handle_Should_ReturnSuccess_AndNotEnqueueOutboxMessage_WhenUserDoesNotExist()
    {
        // Arrange
        await using ApplicationDbContext context = CreateDbContext();
        var handler = new RequestPasswordReset.Handler(context);

        // Act
        Result result = await handler.Handle(
            new RequestPasswordReset.Command("unknown@test.com"),
            CancellationToken.None);

        // Assert (same outcome as an existing user, so the endpoint can't be used to probe emails)
        result.IsSuccess.ShouldBeTrue();
        (await context.OutboxMessages.CountAsync()).ShouldBe(0);
    }

    [Fact]
    public async Task Handle_Should_NotEnqueueOutboxMessage_WhenOnlyOtherUsersExist()
    {
        // Arrange
        await using ApplicationDbContext context = CreateDbContext();
        await SeedUserAsync(context, "other@test.com");
        var handler = new RequestPasswordReset.Handler(context);

        // Act
        await handler.Handle(
            new RequestPasswordReset.Command(Email),
            CancellationToken.None);

        // Assert
        (await context.OutboxMessages.CountAsync()).ShouldBe(0);
    }

    private static async Task SeedUserAsync(ApplicationDbContext context, string email)
    {
        var user = User.Create("test", "user", email, "hashed-password");
        user.ClearDomainEvents();
        context.Users.Add(user);
        await context.SaveChangesAsync();
    }
}