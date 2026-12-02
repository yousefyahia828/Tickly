using Tickly.Api.Common;
using Tickly.Api.Database;
using Tickly.Api.Scoring;
using Tickly.Api.Scoring.Features;
using Tickly.Api.Users;

namespace Tickly.UnitTests.Scoring;

public sealed class ClearHistoryByDayHandlerTests : BaseHandlerTest
{
    [Fact]
    public async Task Handle_Should_HideScoreEvents_ForTheGivenUtcDay()
    {
        // Arrange
        await using var context = CreateDbContext();
        var userId = await SeedUserAsync(context);

        var day = new DateOnly(2026, 6, 15);
        var startOfDay = day.ToDateTime(TimeOnly.MinValue);
        var endOfDay = startOfDay.AddDays(1);

        var inDay = await SeedScoreEventAsync(
            context, userId, "in-day", startOfDay.AddHours(10));
        var alsoInDay = await SeedScoreEventAsync(
            context, userId, "also-in-day", endOfDay.AddHours(-1));
        var beforeDay = await SeedScoreEventAsync(
            context, userId, "before-day", startOfDay.AddDays(-1));
        var afterDay = await SeedScoreEventAsync(
            context, userId, "after-day", endOfDay.AddDays(1));

        var handler = new ClearHistoryByDay.Handler(context, Clock());

        // Act
        var result = await handler.Handle(
            new ClearHistoryByDay.Command(userId, day), CancellationToken.None);

        context.ChangeTracker.Clear();

        // Assert
        result.IsSuccess.ShouldBeTrue();
        result.Value.ClearedCount.ShouldBe(2);
        (await context.ScoreEvents.FindAsync(inDay.Id))!.HiddenOnUtc.ShouldNotBeNull();
        (await context.ScoreEvents.FindAsync(alsoInDay.Id))!.HiddenOnUtc.ShouldNotBeNull();
        (await context.ScoreEvents.FindAsync(beforeDay.Id))!.HiddenOnUtc.ShouldBeNull();
        (await context.ScoreEvents.FindAsync(afterDay.Id))!.HiddenOnUtc.ShouldBeNull();
    }

    [Fact]
    public async Task Handle_Should_NotHideScoreEventsOfOtherUsers()
    {
        // Arrange
        await using var context = CreateDbContext();
        var userId = await SeedUserAsync(context, "user-a@test.com");
        var otherUserId = await SeedUserAsync(context, "user-b@test.com");

        var day = new DateOnly(2026, 6, 15);
        var startOfDay = day.ToDateTime(TimeOnly.MinValue);
        var inDay = await SeedScoreEventAsync(
            context, userId, "in-day", startOfDay.AddHours(10));
        var othersInDay = await SeedScoreEventAsync(
            context, otherUserId, "others-in-day", startOfDay.AddHours(10));

        var handler = new ClearHistoryByDay.Handler(context, Clock());

        // Act
        var result = await handler.Handle(
            new ClearHistoryByDay.Command(userId, day), CancellationToken.None);

        context.ChangeTracker.Clear();

        // Assert
        result.IsSuccess.ShouldBeTrue();
        result.Value.ClearedCount.ShouldBe(1);
        (await context.ScoreEvents.FindAsync(inDay.Id))!.HiddenOnUtc.ShouldNotBeNull();
        (await context.ScoreEvents.FindAsync(othersInDay.Id))!.HiddenOnUtc.ShouldBeNull();
    }

    [Fact]
    public async Task Handle_Should_ReturnZero_WhenNoScoreEventsMatchTheDay()
    {
        // Arrange
        await using var context = CreateDbContext();
        var userId = await SeedUserAsync(context);
        var day = new DateOnly(2026, 6, 15);
        var handler = new ClearHistoryByDay.Handler(context, Clock());

        // Act
        var result = await handler.Handle(
            new ClearHistoryByDay.Command(userId, day), CancellationToken.None);

        context.ChangeTracker.Clear();

        // Assert
        result.IsSuccess.ShouldBeTrue();
        result.Value.ClearedCount.ShouldBe(0);
    }

    private static IDateTimeProvider Clock()
    {
        var clock = Substitute.For<IDateTimeProvider>();
        clock.UtcNow.Returns(DateTime.UtcNow);
        return clock;
    }

    private static async Task<Guid> SeedUserAsync(ApplicationDbContext context, string email = "test@test.com")
    {
        var user = User.Create("test", "user", email, "hashed-password");
        context.Users.Add(user);
        await context.SaveChangesAsync();
        return user.Id;
    }

    // ScoreEvent is append-only with private setters, so the ledger row is built by reflection
    private static async Task<ScoreEvent> SeedScoreEventAsync(
        ApplicationDbContext context,
        Guid userId,
        string description,
        DateTime createdOnUtc)
    {
        var scoreEvent = (ScoreEvent)Activator.CreateInstance(typeof(ScoreEvent), nonPublic: true)!;
        scoreEvent.GetType().GetProperty(nameof(ScoreEvent.Id))!.SetValue(scoreEvent, Guid.CreateVersion7());
        scoreEvent.GetType().GetProperty(nameof(ScoreEvent.UserId))!.SetValue(scoreEvent, userId);
        scoreEvent.GetType().GetProperty(nameof(ScoreEvent.TodoItemId))!.SetValue(scoreEvent, Guid.CreateVersion7());
        scoreEvent.GetType().GetProperty(nameof(ScoreEvent.Type))!.SetValue(scoreEvent, ScoreEventTypes.TodoCompleted);
        scoreEvent.GetType().GetProperty(nameof(ScoreEvent.Points))!.SetValue(scoreEvent, 10);
        scoreEvent.GetType().GetProperty(nameof(ScoreEvent.Description))!.SetValue(scoreEvent, description);
        scoreEvent.GetType().GetProperty(nameof(ScoreEvent.CreatedOnUtc))!.SetValue(scoreEvent, createdOnUtc);

        context.ScoreEvents.Add(scoreEvent);
        await context.SaveChangesAsync();
        return scoreEvent;
    }
}
