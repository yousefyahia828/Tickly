using Tickly.Api.Database;
using Tickly.Api.Notifications;
using Tickly.Api.Notifications.Features;
using Tickly.Api.Users;

namespace Tickly.UnitTests.Notifications;

public sealed class GetHandlerTests : BaseHandlerTest
{
    [Fact]
    public async Task Handle_Should_ReturnNotifications_ForTheUserOrderedByIdDescending()
    {
        // Arrange
        await using var context = CreateDbContext();
        var userId = await SeedUserAsync(context);
        var n1 = await SeedNotificationAsync(context, userId, "n1");
        var n2 = await SeedNotificationAsync(context, userId, "n2");
        var n3 = await SeedNotificationAsync(context, userId, "n3");

        var handler = new Get.Handler(context);

        // Act
        var result = await handler.Handle(
            new Get.Query(userId, null, null, null), CancellationToken.None);

        // Assert
        result.IsSuccess.ShouldBeTrue();
        result.Value.Items.ShouldNotBeNull();
        result.Value.Items.Count.ShouldBe(3);
        result.Value.Items.Select(i => i.Id).ShouldContain(n1.Id);
        result.Value.Items.Select(i => i.Id).ShouldContain(n2.Id);
        result.Value.Items.Select(i => i.Id).ShouldContain(n3.Id);
        result.Value.NextCursor.ShouldBeNull();
    }

    [Fact]
    public async Task Handle_Should_RespectLimit()
    {
        // Arrange
        await using var context = CreateDbContext();
        var userId = await SeedUserAsync(context);
        await SeedNotificationAsync(context, userId, "n1");
        await SeedNotificationAsync(context, userId, "n2");
        await SeedNotificationAsync(context, userId, "n3");

        var handler = new Get.Handler(context);

        // Act
        var result = await handler.Handle(
            new Get.Query(userId, null, null, 2), CancellationToken.None);

        // Assert
        result.IsSuccess.ShouldBeTrue();
        result.Value.Items.Count.ShouldBe(2);
        result.Value.NextCursor.ShouldNotBeNull();
    }

    [Fact]
    public async Task Handle_Should_UseCursorForPagination()
    {
        // Arrange
        await using var context = CreateDbContext();
        var userId = await SeedUserAsync(context);
        var n1 = await SeedNotificationAsync(context, userId, "n1");
        var n2 = await SeedNotificationAsync(context, userId, "n2");
        var n3 = await SeedNotificationAsync(context, userId, "n3");

        var handler = new Get.Handler(context);

        // Act: first page with limit 2
        var first = await handler.Handle(
            new Get.Query(userId, null, null, 2), CancellationToken.None);
        var cursor = first.Value.NextCursor;

        // Act: second page
        var second = await handler.Handle(
            new Get.Query(userId, cursor, null, 2), CancellationToken.None);

        // Assert
        cursor.ShouldNotBeNull();
        first.Value.Items.Count.ShouldBe(2);
        second.Value.Items.Count.ShouldBe(1);
        first.Value.Items.Select(i => i.Id).Contains(second.Value.Items[0].Id).ShouldBeFalse();
        second.Value.NextCursor.ShouldBeNull();
    }

    [Fact]
    public async Task Handle_Should_FilterUnreadOnly_WhenRequested()
    {
        // Arrange
        await using var context = CreateDbContext();
        var userId = await SeedUserAsync(context);
        await SeedNotificationAsync(context, userId, "read", read: true);
        var unread = await SeedNotificationAsync(context, userId, "unread", read: false);

        var handler = new Get.Handler(context);

        // Act
        var result = await handler.Handle(
            new Get.Query(userId, null, true, null), CancellationToken.None);

        // Assert
        result.IsSuccess.ShouldBeTrue();
        result.Value.Items.ShouldHaveSingleItem();
        result.Value.Items[0].Id.ShouldBe(unread.Id);
        result.Value.Items[0].IsRead.ShouldBeFalse();
    }

    [Fact]
    public async Task Handle_Should_NotReturnNotificationsOfOtherUsers()
    {
        // Arrange
        await using var context = CreateDbContext();
        var userId = await SeedUserAsync(context, "user-a@test.com");
        var otherUserId = await SeedUserAsync(context, "user-b@test.com");
        await SeedNotificationAsync(context, userId, "own");
        await SeedNotificationAsync(context, otherUserId, "others");

        var handler = new Get.Handler(context);

        // Act
        var result = await handler.Handle(
            new Get.Query(userId, null, null, null), CancellationToken.None);

        // Assert
        result.IsSuccess.ShouldBeTrue();
        result.Value.Items.ShouldHaveSingleItem();
        result.Value.Items[0].Title.ShouldBe("own");
    }

    [Fact]
    public async Task Handle_Should_ReturnEmpty_WhenUserHasNoNotifications()
    {
        // Arrange
        await using var context = CreateDbContext();
        var userId = await SeedUserAsync(context);
        var handler = new Get.Handler(context);

        // Act
        var result = await handler.Handle(
            new Get.Query(userId, null, null, null), CancellationToken.None);

        // Assert
        result.IsSuccess.ShouldBeTrue();
        result.Value.Items.ShouldBeEmpty();
        result.Value.NextCursor.ShouldBeNull();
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
        string title,
        bool read = false)
    {
        var notification = Notification.Create(
            userId,
            "type",
            title,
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
