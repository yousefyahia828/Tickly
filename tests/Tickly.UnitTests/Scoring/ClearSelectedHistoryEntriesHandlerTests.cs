using Tickly.Api.Common;
using Tickly.Api.Database;
using Tickly.Api.Scoring;
using Tickly.Api.Scoring.Features;
using Tickly.Api.Users;

namespace Tickly.UnitTests.Scoring;

public sealed class ClearSelectedHistoryEntriesHandlerTests : BaseHandlerTest
{
    [Fact]
    public async Task Handle_Should_HideSelectedScoreEvents_ForTheUser()
    {
        // Arrange
        await using var context = CreateDbContext();
        var userId = await SeedUserAsync(context);
        var kept = await SeedScoreEventAsync(context, userId, "kept-event");
        var deleted1 = await SeedScoreEventAsync(context, userId, "deleted-1");
        var deleted2 = await SeedScoreEventAsync(context, userId, "deleted-2");

        var handler = new ClearSelectedHistoryEntries.Handler(context, Clock());

        // Act
        var result = await handler.Handle(
            new ClearSelectedHistoryEntries.Command(userId, [deleted1.Id, deleted2.Id]),
            CancellationToken.None);

        context.ChangeTracker.Clear();

        // Assert
        result.IsSuccess.ShouldBeTrue();
        result.Value.ClearedCount.ShouldBe(2);
        (await context.ScoreEvents.FindAsync(deleted1.Id))!.HiddenOnUtc.ShouldNotBeNull();
        (await context.ScoreEvents.FindAsync(deleted2.Id))!.HiddenOnUtc.ShouldNotBeNull();
        (await context.ScoreEvents.FindAsync(kept.Id))!.HiddenOnUtc.ShouldBeNull();
    }

    [Fact]
    public async Task Handle_Should_IgnoreScoreEventsOfOtherUsers()
    {
        // Arrange
        await using var context = CreateDbContext();
        var userId = await SeedUserAsync(context, "user-a@test.com");
        var otherUserId = await SeedUserAsync(context, "user-b@test.com");
        var othersEvent = await SeedScoreEventAsync(context, otherUserId, "others-event");
        var ownEvent = await SeedScoreEventAsync(context, userId, "own-event");

        var handler = new ClearSelectedHistoryEntries.Handler(context, Clock());

        // Act
        var result = await handler.Handle(
            new ClearSelectedHistoryEntries.Command(userId, [othersEvent.Id, ownEvent.Id]),
            CancellationToken.None);

        context.ChangeTracker.Clear();

        // Assert
        result.IsSuccess.ShouldBeTrue();
        result.Value.ClearedCount.ShouldBe(1);
        (await context.ScoreEvents.FindAsync(othersEvent.Id))!.HiddenOnUtc.ShouldBeNull();
        (await context.ScoreEvents.FindAsync(ownEvent.Id))!.HiddenOnUtc.ShouldNotBeNull();
    }

    [Fact]
    public async Task Handle_Should_Succeed_WithEmptyIds()
    {
        // Arrange
        await using var context = CreateDbContext();
        var userId = await SeedUserAsync(context);
        var handler = new ClearSelectedHistoryEntries.Handler(context, Clock());

        // Act
        var result = await handler.Handle(
            new ClearSelectedHistoryEntries.Command(userId, []), CancellationToken.None);

        // Assert
        result.IsSuccess.ShouldBeTrue();
        result.Value.ClearedCount.ShouldBe(0);
    }

    [Fact]
    public async Task Handle_Should_IgnoreNotFoundIds()
    {
        // Arrange
        await using var context = CreateDbContext();
        var userId = await SeedUserAsync(context);
        var handler = new ClearSelectedHistoryEntries.Handler(context, Clock());

        // Act
        var result = await handler.Handle(
            new ClearSelectedHistoryEntries.Command(userId, [Guid.NewGuid()]),
            CancellationToken.None);

        // Assert
        result.IsSuccess.ShouldBeTrue();
        result.Value.ClearedCount.ShouldBe(0);
    }

    [Fact]
    public async Task Handle_Should_NotCountEntriesThatAreAlreadyHidden()
    {
        // Arrange
        await using var context = CreateDbContext();
        var userId = await SeedUserAsync(context);
        var entry = await SeedScoreEventAsync(context, userId, "entry");
        var handler = new ClearSelectedHistoryEntries.Handler(context, Clock());
        var command = new ClearSelectedHistoryEntries.Command(userId, [entry.Id]);

        // Act
        var first = await handler.Handle(command, CancellationToken.None);
        var second = await handler.Handle(command, CancellationToken.None);

        // Assert
        first.Value.ClearedCount.ShouldBe(1);
        second.Value.ClearedCount.ShouldBe(0);
    }

    [Fact]
    public async Task Handle_Should_CountARepeatedIdOnce()
    {
        // Arrange
        await using var context = CreateDbContext();
        var userId = await SeedUserAsync(context);
        var entry = await SeedScoreEventAsync(context, userId, "entry");
        var handler = new ClearSelectedHistoryEntries.Handler(context, Clock());

        // Act
        var result = await handler.Handle(
            new ClearSelectedHistoryEntries.Command(userId, [entry.Id, entry.Id]),
            CancellationToken.None);

        // Assert
        result.Value.ClearedCount.ShouldBe(1);
    }

    [Fact]
    public async Task Handle_Should_IgnoreAnEmptyGuid()
    {
        // Arrange
        await using var context = CreateDbContext();
        var userId = await SeedUserAsync(context);
        await SeedScoreEventAsync(context, userId, "entry");
        var handler = new ClearSelectedHistoryEntries.Handler(context, Clock());

        // Act
        var result = await handler.Handle(
            new ClearSelectedHistoryEntries.Command(userId, [Guid.Empty]),
            CancellationToken.None);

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
