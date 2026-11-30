using Tickly.Api.Database;
using Tickly.Api.Notifications;
using Tickly.Api.Notifications.Features;
using Tickly.Api.Users;

namespace Tickly.UnitTests.Notifications;

public sealed class ClearHandlerTests : BaseHandlerTest
{
    [Fact]
    public async Task Handle_Should_DeleteAllNotifications_ForTheUserAndReturnCount()
    {
        // Arrange
        await using var context = CreateDbContext();
        var userId = await SeedUserAsync(context);
        await SeedNotificationAsync(context, userId);
        await SeedNotificationAsync(context, userId);
        await SeedNotificationAsync(context, userId);

        var handler = new Clear.Handler(context);

        // Act
        var result = await handler.Handle(new Clear.Command(userId), CancellationToken.None);

        // Assert
        result.IsSuccess.ShouldBeTrue();
        result.Value.ClearedCount.ShouldBe(3);
        (await context.Notifications.CountAsync()).ShouldBe(0);
    }

    [Fact]
    public async Task Handle_Should_NotDeleteNotificationsOfOtherUsers()
    {
        // Arrange
        await using var context = CreateDbContext();
        var userId = await SeedUserAsync(context, "user-a@test.com");
        var otherUserId = await SeedUserAsync(context, "user-b@test.com");
        await SeedNotificationAsync(context, userId);
        await SeedNotificationAsync(context, otherUserId);

        var handler = new Clear.Handler(context);

        // Act
        var result = await handler.Handle(new Clear.Command(userId), CancellationToken.None);

        // Assert
        result.IsSuccess.ShouldBeTrue();
        result.Value.ClearedCount.ShouldBe(1);
        (await context.Notifications.CountAsync()).ShouldBe(1);
    }

    [Fact]
    public async Task Handle_Should_ReturnZero_WhenUserHasNoNotifications()
    {
        // Arrange
        await using var context = CreateDbContext();
        var userId = await SeedUserAsync(context);
        var handler = new Clear.Handler(context);

        // Act
        var result = await handler.Handle(new Clear.Command(userId), CancellationToken.None);

        // Assert
        result.IsSuccess.ShouldBeTrue();
        result.Value.ClearedCount.ShouldBe(0);
    }

    private static async Task<Guid> SeedUserAsync(ApplicationDbContext context, string email = "test@test.com")
    {
        var user = User.Create("test", "user", email, "hashed-password");
        context.Users.Add(user);
        await context.SaveChangesAsync();
        return user.Id;
    }

    private static async Task<Notification> SeedNotificationAsync(
        ApplicationDbContext context,
        Guid userId)
    {
        var notification = Notification.Create(
            userId,
            "type",
            "title",
            null,
            null,
            null,
            null,
            DateTime.UtcNow);

        context.Notifications.Add(notification);
        await context.SaveChangesAsync();
        return notification;
    }
}
