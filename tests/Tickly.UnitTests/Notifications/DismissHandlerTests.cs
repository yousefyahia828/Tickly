using Tickly.Api.Database;
using Tickly.Api.Notifications;
using Tickly.Api.Notifications.Features;
using Tickly.Api.Users;

namespace Tickly.UnitTests.Notifications;

public sealed class DismissHandlerTests : BaseHandlerTest
{
    [Fact]
    public async Task Handle_Should_DeleteNotification_WhenItBelongsToTheUser()
    {
        // Arrange
        await using var context = CreateDbContext();
        var userId = await SeedUserAsync(context);
        var notification = await SeedNotificationAsync(context, userId);

        var handler = new Dismiss.Handler(context);

        // Act
        var result = await handler.Handle(
            new Dismiss.Command(userId, notification.Id), CancellationToken.None);

        context.ChangeTracker.Clear();

        // Assert
        result.IsSuccess.ShouldBeTrue();
        (await context.Notifications.FindAsync(notification.Id)).ShouldBeNull();
    }

    [Fact]
    public async Task Handle_Should_ReturnNotFound_WhenNotificationBelongsToAnotherUser()
    {
        // Arrange
        await using var context = CreateDbContext();
        var userId = await SeedUserAsync(context, "user-a@test.com");
        var otherUserId = await SeedUserAsync(context, "user-b@test.com");
        var notification = await SeedNotificationAsync(context, otherUserId);

        var handler = new Dismiss.Handler(context);

        // Act
        var result = await handler.Handle(
            new Dismiss.Command(userId, notification.Id), CancellationToken.None);

        // Assert
        result.IsFailure.ShouldBeTrue();
        result.Errors.ShouldContainThatItem(NotificationErrors.NotFound(notification.Id));
        (await context.Notifications.FindAsync(notification.Id)).ShouldNotBeNull();
    }

    [Fact]
    public async Task Handle_Should_ReturnNotFound_WhenNotificationDoesNotExist()
    {
        // Arrange
        await using var context = CreateDbContext();
        var userId = await SeedUserAsync(context);
        var handler = new Dismiss.Handler(context);
        var missingId = Guid.NewGuid();

        // Act
        var result = await handler.Handle(
            new Dismiss.Command(userId, missingId), CancellationToken.None);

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
        Guid userId)
    {
        var notification = Notification.Create(
            userId,
            "type",
            "title",
            "body",
            "subject-type",
            Guid.NewGuid(),
            null,
            DateTime.UtcNow);

        context.Notifications.Add(notification);
        await context.SaveChangesAsync();
        return notification;
    }
}
