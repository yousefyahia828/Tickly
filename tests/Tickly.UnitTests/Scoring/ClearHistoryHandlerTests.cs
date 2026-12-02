using Tickly.Api.Common;
using Tickly.Api.Database;
using Tickly.Api.Scoring;
using Tickly.Api.Scoring.Features;
using Tickly.Api.Users;

namespace Tickly.UnitTests.Scoring;

public sealed class ClearHistoryHandlerTests : BaseHandlerTest
{
    [Fact]
    public async Task Handle_Should_HideAllScoreEvents_ForTheUserAndReturnCount()
    {
        // Arrange
        await using var context = CreateDbContext();
        var userId = await SeedUserAsync(context);
        await SeedScoreEventAsync(context, userId, "event-1");
        await SeedScoreEventAsync(context, userId, "event-2");
        await SeedScoreEventAsync(context, userId, "event-3");

        var handler = new ClearHistory.Handler(context, Clock());

        // Act
        var result = await handler.Handle(
            new ClearHistory.Command(userId), CancellationToken.None);

        // Assert
        result.IsSuccess.ShouldBeTrue();
        result.Value.ClearedCount.ShouldBe(3);
        (await context.ScoreEvents.CountAsync()).ShouldBe(3);
        (await context.ScoreEvents.CountAsync(e => e.HiddenOnUtc == null)).ShouldBe(0);
    }

    [Fact]
    public async Task Handle_Should_NotHideScoreEventsOfOtherUsers()
    {
        // Arrange
        await using var context = CreateDbContext();
        var userId = await SeedUserAsync(context, "user-a@test.com");
        var otherUserId = await SeedUserAsync(context, "user-b@test.com");
        await SeedScoreEventAsync(context, userId, "own-event");
        await SeedScoreEventAsync(context, otherUserId, "others-event");

        var handler = new ClearHistory.Handler(context, Clock());

        // Act
        var result = await handler.Handle(
            new ClearHistory.Command(userId), CancellationToken.None);

        context.ChangeTracker.Clear();

        // Assert
        result.IsSuccess.ShouldBeTrue();
        result.Value.ClearedCount.ShouldBe(1);
        (await context.ScoreEvents.CountAsync()).ShouldBe(2);
        (await context.ScoreEvents.CountAsync(e => e.HiddenOnUtc == null)).ShouldBe(1);
    }

    [Fact]
    public async Task Handle_Should_ReturnZero_WhenUserHasNoScoreEvents()
    {
        // Arrange
        await using var context = CreateDbContext();
        var userId = await SeedUserAsync(context);
        var handler = new ClearHistory.Handler(context, Clock());

        // Act
        var result = await handler.Handle(
            new ClearHistory.Command(userId), CancellationToken.None);

        // Assert
        result.IsSuccess.ShouldBeTrue();
        result.Value.ClearedCount.ShouldBe(0);
    }

    [Fact]
    public async Task Handle_Should_KeepTheRows_AndNotCountEntriesThatAreAlreadyHidden()
    {
        // Arrange
        await using var context = CreateDbContext();
        var userId = await SeedUserAsync(context);
        await SeedScoreEventAsync(context, userId, "event-1");
        await SeedScoreEventAsync(context, userId, "event-2");
        var handler = new ClearHistory.Handler(context, Clock());

        // Act
        var first = await handler.Handle(
            new ClearHistory.Command(userId), CancellationToken.None);
        var second = await handler.Handle(
            new ClearHistory.Command(userId), CancellationToken.None);

        // Assert: the ledger rows stay (they settle the todos), only the history hides them
        first.Value.ClearedCount.ShouldBe(2);
        second.Value.ClearedCount.ShouldBe(0);
        (await context.ScoreEvents.CountAsync()).ShouldBe(2);
        (await context.ScoreEvents.CountAsync(e => e.HiddenOnUtc != null)).ShouldBe(2);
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
        string description)
    {
        var scoreEvent = (ScoreEvent)Activator.CreateInstance(typeof(ScoreEvent), nonPublic: true)!;
        scoreEvent.GetType().GetProperty(nameof(ScoreEvent.Id))!.SetValue(scoreEvent, Guid.CreateVersion7());
        scoreEvent.GetType().GetProperty(nameof(ScoreEvent.UserId))!.SetValue(scoreEvent, userId);
        scoreEvent.GetType().GetProperty(nameof(ScoreEvent.TodoItemId))!.SetValue(scoreEvent, Guid.CreateVersion7());
        scoreEvent.GetType().GetProperty(nameof(ScoreEvent.Type))!.SetValue(scoreEvent, ScoreEventTypes.TodoCompleted);
        scoreEvent.GetType().GetProperty(nameof(ScoreEvent.Points))!.SetValue(scoreEvent, 10);
        scoreEvent.GetType().GetProperty(nameof(ScoreEvent.Description))!.SetValue(scoreEvent, description);
        scoreEvent.GetType().GetProperty(nameof(ScoreEvent.CreatedOnUtc))!.SetValue(scoreEvent, DateTime.UtcNow);

        context.ScoreEvents.Add(scoreEvent);
        await context.SaveChangesAsync();
        return scoreEvent;
    }
}
