using Tickly.Api.Database;
using Tickly.Api.Notifications;
using Tickly.Api.Notifications.Features;
using Tickly.Api.Users;

namespace Tickly.UnitTests.Notifications;

public sealed class GetUnreadCountHandlerTests : BaseHandlerTest
{
    [Fact]
    public async Task Handle_Should_ReturnCountOfUnreadNotifications()
    {
        // Arrange
        await using var context = CreateDbContext();
        var userId = await SeedUserAsync(context);
        await SeedNotificationAsync(context, userId, read: false);
        await SeedNotificationAsync(context, userId, read: false);
        await SeedNotificationAsync(context, userId, read: true);

        var handler = new GetUnreadCount.Handler(context);

        // Act
        var result = await handler.Handle(
            new GetUnreadCount.Query(userId), CancellationToken.None);

        // Assert
        result.IsSuccess.ShouldBeTrue();
        result.Value.UnreadNotificationsCount.ShouldBe(2);
    }

    [Fact]
    public async Task Handle_Should_ReturnZero_WhenAllNotificationsAreRead()
    {
        // Arrange
        await using var context = CreateDbContext();
        var userId = await SeedUserAsync(context);
        await SeedNotificationAsync(context, userId, read: true);
        await SeedNotificationAsync(context, userId, read: true);

        var handler = new GetUnreadCount.Handler(context);

        // Act
        var result = await handler.Handle(
            new GetUnreadCount.Query(userId), CancellationToken.None);

        // Assert
        result.IsSuccess.ShouldBeTrue();
        result.Value.UnreadNotificationsCount.ShouldBe(0);
    }

    [Fact]
    public async Task Handle_Should_ReturnZero_WhenUserHasNoNotifications()
    {
        // Arrange
        await using var context = CreateDbContext();
        var userId = await SeedUserAsync(context);
        var handler = new GetUnreadCount.Handler(context);

        // Act
        var result = await handler.Handle(
            new GetUnreadCount.Query(userId), CancellationToken.None);

        // Assert
        result.IsSuccess.ShouldBeTrue();
        result.Value.UnreadNotificationsCount.ShouldBe(0);
    }

    [Fact]
    public async Task Handle_Should_NotCountNotificationsOfOtherUsers()
    {
        // Arrange
        await using var context = CreateDbContext();
        var userId = await SeedUserAsync(context, "user-a@test.com");
        var otherUserId = await SeedUserAsync(context, "user-b@test.com");
        await SeedNotificationAsync(context, userId, read: false);
        await SeedNotificationAsync(context, otherUserId, read: false);
        await SeedNotificationAsync(context, otherUserId, read: false);

        var handler = new GetUnreadCount.Handler(context);

        // Act
        var result = await handler.Handle(
            new GetUnreadCount.Query(userId), CancellationToken.None);

        // Assert
        result.IsSuccess.ShouldBeTrue();
        result.Value.UnreadNotificationsCount.ShouldBe(1);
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
        Guid userId,
        bool read)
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

        if (read)
        {
            notification.MarkAsRead(DateTime.UtcNow);
        }

        context.Notifications.Add(notification);
        await context.SaveChangesAsync();
        return notification;
    }
}
