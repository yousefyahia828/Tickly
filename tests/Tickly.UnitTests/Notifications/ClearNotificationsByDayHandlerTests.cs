using Tickly.Api.Database;
using Tickly.Api.Notifications;
using Tickly.Api.Notifications.Features;
using Tickly.Api.Users;

namespace Tickly.UnitTests.Notifications;

public sealed class ClearNotificationsByDayHandlerTests : BaseHandlerTest
{
    // A local day expressed as UTC instants (here: a UTC+3 day), the way the client sends it
    private static readonly DateTime From = new(2026, 6, 14, 21, 0, 0, DateTimeKind.Utc);
    private static readonly DateTime To = From.AddDays(1);

    [Fact]
    public async Task Handle_Should_DeleteOnlyTheNotificationsInsideTheRange()
    {
        // Arrange
        await using var context = CreateDbContext();
        var userId = await SeedUserAsync(context);

        var justBefore = await SeedNotificationAsync(context, userId, From.AddSeconds(-1));
        var atStart = await SeedNotificationAsync(context, userId, From);
        var inside = await SeedNotificationAsync(context, userId, From.AddHours(10));
        var justBeforeEnd = await SeedNotificationAsync(context, userId, To.AddSeconds(-1));
        var atEnd = await SeedNotificationAsync(context, userId, To);
        var after = await SeedNotificationAsync(context, userId, To.AddDays(1));

        var handler = new ClearNotificationsByDay.Handler(context);

        // Act
        var result = await handler.Handle(
            new ClearNotificationsByDay.Command(userId, From, To), CancellationToken.None);

        context.ChangeTracker.Clear();

        // Assert: the start is included, the end is not
        result.IsSuccess.ShouldBeTrue();
        result.Value.ClearedCount.ShouldBe(3);

        var remaining = await context.Notifications.Select(n => n.Id).ToListAsync();
        remaining.Count.ShouldBe(3);
        remaining.ShouldContain(justBefore.Id);
        remaining.ShouldContain(atEnd.Id);
        remaining.ShouldContain(after.Id);
        remaining.ShouldNotContain(atStart.Id);
        remaining.ShouldNotContain(inside.Id);
        remaining.ShouldNotContain(justBeforeEnd.Id);
    }

    [Fact]
    public async Task Handle_Should_DeleteReadAndUnreadNotifications()
    {
        // Arrange
        await using var context = CreateDbContext();
        var userId = await SeedUserAsync(context);
        var read = await SeedNotificationAsync(context, userId, From.AddHours(1));
        read.MarkAsRead(From.AddHours(2));
        await context.SaveChangesAsync();
        await SeedNotificationAsync(context, userId, From.AddHours(3));

        var handler = new ClearNotificationsByDay.Handler(context);

        // Act
        var result = await handler.Handle(
            new ClearNotificationsByDay.Command(userId, From, To), CancellationToken.None);

        // Assert
        result.IsSuccess.ShouldBeTrue();
        result.Value.ClearedCount.ShouldBe(2);
        (await context.Notifications.CountAsync()).ShouldBe(0);
    }

    [Fact]
    public async Task Handle_Should_NotDeleteNotificationsOfOtherUsers()
    {
        // Arrange
        await using var context = CreateDbContext();
        var userId = await SeedUserAsync(context, "user-a@test.com");
        var otherUserId = await SeedUserAsync(context, "user-b@test.com");
        await SeedNotificationAsync(context, userId, From.AddHours(5));
        var others = await SeedNotificationAsync(context, otherUserId, From.AddHours(5));

        var handler = new ClearNotificationsByDay.Handler(context);

        // Act
        var result = await handler.Handle(
            new ClearNotificationsByDay.Command(userId, From, To), CancellationToken.None);

        context.ChangeTracker.Clear();

        // Assert
        result.IsSuccess.ShouldBeTrue();
        result.Value.ClearedCount.ShouldBe(1);
        (await context.Notifications.SingleAsync()).Id.ShouldBe(others.Id);
    }

    [Fact]
    public async Task Handle_Should_ReturnZero_WhenNothingMatchesTheRange()
    {
        // Arrange
        await using var context = CreateDbContext();
        var userId = await SeedUserAsync(context);
        await SeedNotificationAsync(context, userId, To.AddDays(3));
        var handler = new ClearNotificationsByDay.Handler(context);

        // Act
        var result = await handler.Handle(
            new ClearNotificationsByDay.Command(userId, From, To), CancellationToken.None);

        // Assert
        result.IsSuccess.ShouldBeTrue();
        result.Value.ClearedCount.ShouldBe(0);
        (await context.Notifications.CountAsync()).ShouldBe(1);
    }

    // ---------- Validator

    [Theory]
    [InlineData(24)]
    [InlineData(23)] // a daylight saving day
    [InlineData(25)]
    [InlineData(1)]
    public void Validator_Should_AcceptARangeOfUpToOneDay(int hours)
    {
        var result = new ClearNotificationsByDay.Validator().Validate(
            new ClearNotificationsByDay.Command(Guid.NewGuid(), From, From.AddHours(hours)));

        result.IsValid.ShouldBeTrue();
    }

    [Theory]
    [InlineData(0)]   // an empty range
    [InlineData(-24)] // the end before the start
    public void Validator_Should_RejectARangeThatDoesNotEndAfterItStarts(int hours)
    {
        var result = new ClearNotificationsByDay.Validator().Validate(
            new ClearNotificationsByDay.Command(Guid.NewGuid(), From, From.AddHours(hours)));

        result.IsValid.ShouldBeFalse();
        result.Errors.Single().ErrorMessage.ShouldBe("The end of the day must be after its start.");
    }

    [Fact]
    public void Validator_Should_RejectARangeLongerThanOneDay()
    {
        var result = new ClearNotificationsByDay.Validator().Validate(
            new ClearNotificationsByDay.Command(Guid.NewGuid(), From, From.AddHours(25).AddSeconds(1)));

        result.IsValid.ShouldBeFalse();
        result.Errors.Single().ErrorMessage.ShouldBe("The range can't be longer than one day.");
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
        DateTime createdOnUtc)
    {
        var notification = Notification.Create(
            userId,
            "type",
            "title",
            null,
            null,
            null,
            null,
            createdOnUtc);

        context.Notifications.Add(notification);
        await context.SaveChangesAsync();
        return notification;
    }
}
