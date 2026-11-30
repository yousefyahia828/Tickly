using Tickly.Api.Common;
using Tickly.Api.Database;
using Tickly.Api.Notifications;
using Tickly.Api.Notifications.Features;
using Tickly.Api.Users;

namespace Tickly.UnitTests.Notifications;

public sealed class ReadHandlerTests : BaseHandlerTest
{
    [Fact]
    public async Task Handle_Should_MarkNotificationAsRead_WhenItBelongsToTheUser()
    {
        // Arrange
        await using var context = CreateDbContext();
        var userId = await SeedUserAsync(context);
        var notification = await SeedNotificationAsync(context, userId, read: false);

        var dateTimeProvider = Substitute.For<IDateTimeProvider>();
        var now = DateTime.UtcNow;
        dateTimeProvider.UtcNow.Returns(now);

        var handler = new Read.Handler(context, dateTimeProvider);

        // Act
        var result = await handler.Handle(
            new Read.Command(userId, notification.Id), CancellationToken.None);

        // Assert
        result.IsSuccess.ShouldBeTrue();

        context.ChangeTracker.Clear();
        var persisted = await context.Notifications.FindAsync(notification.Id);
        persisted.ShouldNotBeNull();
        persisted.ReadOnUtc.ShouldBe(now);
    }

    [Fact]
    public async Task Handle_Should_ReturnNotFound_WhenNotificationBelongsToAnotherUser()
    {
        // Arrange
        await using var context = CreateDbContext();
        var userId = await SeedUserAsync(context, "user-a@test.com");
        var otherUserId = await SeedUserAsync(context, "user-b@test.com");
        var notification = await SeedNotificationAsync(context, otherUserId, read: false);

        var handler = new Read.Handler(context, Substitute.For<IDateTimeProvider>());

        // Act
        var result = await handler.Handle(
            new Read.Command(userId, notification.Id), CancellationToken.None);

        // Assert
        result.IsFailure.ShouldBeTrue();
        result.Errors.ShouldContainThatItem(NotificationErrors.NotFound(notification.Id));

        context.ChangeTracker.Clear();
        var persisted = await context.Notifications.FindAsync(notification.Id);
        persisted!.ReadOnUtc.ShouldBeNull();
    }

    [Fact]
    public async Task Handle_Should_ReturnNotFound_WhenNotificationDoesNotExist()
    {
        // Arrange
        await using var context = CreateDbContext();
        var userId = await SeedUserAsync(context);
        var handler = new Read.Handler(context, Substitute.For<IDateTimeProvider>());
        var missingId = Guid.NewGuid();

        // Act
        var result = await handler.Handle(
            new Read.Command(userId, missingId), CancellationToken.None);

        // Assert
        result.IsFailure.ShouldBeTrue();
        result.Errors.ShouldContainThatItem(NotificationErrors.NotFound(missingId));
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
