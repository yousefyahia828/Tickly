using Tickly.Api.Common;
using Tickly.Api.Database;
using Tickly.Api.Notifications;
using Tickly.Api.Notifications.Features;
using Tickly.Api.Users;

namespace Tickly.UnitTests.Notifications;

public sealed class ReadAllHandlerTests : BaseHandlerTest
{
    [Fact]
    public async Task Handle_Should_MarkAllUnreadNotificationsAsReadAndReturnCount()
    {
        // Arrange
        await using var context = CreateDbContext();
        var userId = await SeedUserAsync(context);
        await SeedNotificationAsync(context, userId, read: false);
        await SeedNotificationAsync(context, userId, read: false);
        await SeedNotificationAsync(context, userId, read: true);

        var dateTimeProvider = Substitute.For<IDateTimeProvider>();
        var now = DateTime.UtcNow;
        dateTimeProvider.UtcNow.Returns(now);

        var handler = new ReadAll.Handler(context, dateTimeProvider);

        // Act
        var result = await handler.Handle(new ReadAll.Command(userId), CancellationToken.None);

        // Assert
        result.IsSuccess.ShouldBeTrue();
        result.Value.ReadCount.ShouldBe(2);

        context.ChangeTracker.Clear();
        var unreadCount = await context.Notifications
            .CountAsync(n => n.UserId == userId && n.ReadOnUtc == null);
        unreadCount.ShouldBe(0);

        var readNotification = await context.Notifications
            .Where(n => n.UserId == userId && n.ReadOnUtc != null)
            .CountAsync();
        readNotification.ShouldBe(3);
    }

    [Fact]
    public async Task Handle_Should_ReturnZero_WhenAllNotificationsAreAlreadyRead()
    {
        // Arrange
        await using var context = CreateDbContext();
        var userId = await SeedUserAsync(context);
        await SeedNotificationAsync(context, userId, read: true);
        await SeedNotificationAsync(context, userId, read: true);

        var handler = new ReadAll.Handler(context, Substitute.For<IDateTimeProvider>());

        // Act
        var result = await handler.Handle(new ReadAll.Command(userId), CancellationToken.None);

        // Assert
        result.IsSuccess.ShouldBeTrue();
        result.Value.ReadCount.ShouldBe(0);
    }

    [Fact]
    public async Task Handle_Should_NotTouchNotificationsOfOtherUsers()
    {
        // Arrange
        await using var context = CreateDbContext();
        var userId = await SeedUserAsync(context, "user-a@test.com");
        var otherUserId = await SeedUserAsync(context, "user-b@test.com");
        await SeedNotificationAsync(context, userId, read: false);
        await SeedNotificationAsync(context, otherUserId, read: false);

        var handler = new ReadAll.Handler(context, Substitute.For<IDateTimeProvider>());

        // Act
        var result = await handler.Handle(new ReadAll.Command(userId), CancellationToken.None);

        // Assert
        result.IsSuccess.ShouldBeTrue();
        result.Value.ReadCount.ShouldBe(1);

        var othersUnread = await context.Notifications
            .CountAsync(n => n.UserId == otherUserId && n.ReadOnUtc == null);
        othersUnread.ShouldBe(1);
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
