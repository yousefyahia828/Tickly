using Tickly.Api.Database;
using Tickly.Api.Notifications;
using Tickly.Api.Notifications.Features;
using Tickly.Api.Users;

namespace Tickly.UnitTests.Notifications;

public sealed class ClearSelectedNotificationsHandlerTests : BaseHandlerTest
{
    [Fact]
    public async Task Handle_Should_DeleteOnlyTheSelectedNotifications()
    {
        // Arrange
        await using var context = CreateDbContext();
        var userId = await SeedUserAsync(context);
        var kept = await SeedNotificationAsync(context, userId);
        var deleted1 = await SeedNotificationAsync(context, userId);
        var deleted2 = await SeedNotificationAsync(context, userId);

        var handler = new ClearSelectedNotifications.Handler(context);

        // Act
        var result = await handler.Handle(
            new ClearSelectedNotifications.Command(userId, [deleted1.Id, deleted2.Id]),
            CancellationToken.None);

        context.ChangeTracker.Clear();

        // Assert
        result.IsSuccess.ShouldBeTrue();
        result.Value.ClearedCount.ShouldBe(2);
        (await context.Notifications.SingleAsync()).Id.ShouldBe(kept.Id);
    }

    [Fact]
    public async Task Handle_Should_DeleteReadAndUnreadNotifications()
    {
        // Arrange
        await using var context = CreateDbContext();
        var userId = await SeedUserAsync(context);
        var read = await SeedNotificationAsync(context, userId);
        read.MarkAsRead(DateTime.UtcNow);
        await context.SaveChangesAsync();
        var unread = await SeedNotificationAsync(context, userId);

        var handler = new ClearSelectedNotifications.Handler(context);

        // Act
        var result = await handler.Handle(
            new ClearSelectedNotifications.Command(userId, [read.Id, unread.Id]),
            CancellationToken.None);

        // Assert
        result.IsSuccess.ShouldBeTrue();
        result.Value.ClearedCount.ShouldBe(2);
        (await context.Notifications.CountAsync()).ShouldBe(0);
    }

    [Fact]
    public async Task Handle_Should_IgnoreNotificationsOfOtherUsers()
    {
        // Arrange
        await using var context = CreateDbContext();
        var userId = await SeedUserAsync(context, "user-a@test.com");
        var otherUserId = await SeedUserAsync(context, "user-b@test.com");
        var own = await SeedNotificationAsync(context, userId);
        var others = await SeedNotificationAsync(context, otherUserId);

        var handler = new ClearSelectedNotifications.Handler(context);

        // Act
        var result = await handler.Handle(
            new ClearSelectedNotifications.Command(userId, [own.Id, others.Id]),
            CancellationToken.None);

        context.ChangeTracker.Clear();

        // Assert
        result.IsSuccess.ShouldBeTrue();
        result.Value.ClearedCount.ShouldBe(1);
        (await context.Notifications.SingleAsync()).Id.ShouldBe(others.Id);
    }

    [Fact]
    public async Task Handle_Should_IgnoreIdsThatDoNotExist()
    {
        // Arrange
        await using var context = CreateDbContext();
        var userId = await SeedUserAsync(context);
        var existing = await SeedNotificationAsync(context, userId);
        var handler = new ClearSelectedNotifications.Handler(context);

        // Act
        var result = await handler.Handle(
            new ClearSelectedNotifications.Command(userId, [Guid.NewGuid(), existing.Id, Guid.NewGuid()]),
            CancellationToken.None);

        // Assert
        result.IsSuccess.ShouldBeTrue();
        result.Value.ClearedCount.ShouldBe(1);
        (await context.Notifications.CountAsync()).ShouldBe(0);
    }

    [Fact]
    public async Task Handle_Should_CountARepeatedIdOnce()
    {
        // Arrange
        await using var context = CreateDbContext();
        var userId = await SeedUserAsync(context);
        var notification = await SeedNotificationAsync(context, userId);
        var handler = new ClearSelectedNotifications.Handler(context);

        // Act
        var result = await handler.Handle(
            new ClearSelectedNotifications.Command(
                userId, [notification.Id, notification.Id, notification.Id]),
            CancellationToken.None);

        // Assert
        result.IsSuccess.ShouldBeTrue();
        result.Value.ClearedCount.ShouldBe(1);
    }

    [Fact]
    public async Task Handle_Should_IgnoreAnEmptyGuid()
    {
        // Arrange
        await using var context = CreateDbContext();
        var userId = await SeedUserAsync(context);
        await SeedNotificationAsync(context, userId);
        var handler = new ClearSelectedNotifications.Handler(context);

        // Act
        var result = await handler.Handle(
            new ClearSelectedNotifications.Command(userId, [Guid.Empty]),
            CancellationToken.None);

        // Assert
        result.IsSuccess.ShouldBeTrue();
        result.Value.ClearedCount.ShouldBe(0);
        (await context.Notifications.CountAsync()).ShouldBe(1);
    }

    [Fact]
    public async Task Handle_Should_ReturnZero_WhenNoIdsAreGiven()
    {
        // Arrange
        await using var context = CreateDbContext();
        var userId = await SeedUserAsync(context);
        await SeedNotificationAsync(context, userId);
        var handler = new ClearSelectedNotifications.Handler(context);

        // Act
        var result = await handler.Handle(
            new ClearSelectedNotifications.Command(userId, []),
            CancellationToken.None);

        // Assert
        result.IsSuccess.ShouldBeTrue();
        result.Value.ClearedCount.ShouldBe(0);
        (await context.Notifications.CountAsync()).ShouldBe(1);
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
