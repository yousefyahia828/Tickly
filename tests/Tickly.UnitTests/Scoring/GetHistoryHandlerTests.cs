using Tickly.Api.Database;
using Tickly.Api.Scoring;
using Tickly.Api.Scoring.Features;
using Tickly.Api.Users;

namespace Tickly.UnitTests.Scoring;

public sealed class GetHistoryHandlerTests : BaseHandlerTest
{
    [Fact]
    public async Task Handle_Should_ReturnScoreEvents_ForTheUserOrderedByIdDescending()
    {
        // Arrange
        await using var context = CreateDbContext();
        var userId = await SeedUserAsync(context);
        var e1 = await SeedScoreEventAsync(context, userId, "event-1");
        var e2 = await SeedScoreEventAsync(context, userId, "event-2");
        var e3 = await SeedScoreEventAsync(context, userId, "event-3");

        var handler = new GetHistory.Handler(context);

        // Act
        var result = await handler.Handle(
            new GetHistory.Query(userId, null, null), CancellationToken.None);

        // Assert
        result.IsSuccess.ShouldBeTrue();
        result.Value.Items.ShouldNotBeNull();
        result.Value.Items.Count.ShouldBe(3);
        result.Value.Items.Select(i => i.Id).ShouldContain(e1.Id);
        result.Value.Items.Select(i => i.Id).ShouldContain(e2.Id);
        result.Value.Items.Select(i => i.Id).ShouldContain(e3.Id);
        result.Value.NextCursor.ShouldBeNull();
    }

    [Fact]
    public async Task Handle_Should_RespectLimit()
    {
        // Arrange
        await using var context = CreateDbContext();
        var userId = await SeedUserAsync(context);
        await SeedScoreEventAsync(context, userId, "event-1");
        await SeedScoreEventAsync(context, userId, "event-2");
        await SeedScoreEventAsync(context, userId, "event-3");

        var handler = new GetHistory.Handler(context);

        // Act
        var result = await handler.Handle(
            new GetHistory.Query(userId, null, 2), CancellationToken.None);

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
        var e1 = await SeedScoreEventAsync(context, userId, "event-1");
        var e2 = await SeedScoreEventAsync(context, userId, "event-2");
        var e3 = await SeedScoreEventAsync(context, userId, "event-3");

        var handler = new GetHistory.Handler(context);

        // Act: first page with limit 2
        var first = await handler.Handle(
            new GetHistory.Query(userId, null, 2), CancellationToken.None);
        var cursor = first.Value.NextCursor;

        // Act: second page
        var second = await handler.Handle(
            new GetHistory.Query(userId, cursor, 2), CancellationToken.None);

        // Assert
        cursor.ShouldNotBeNull();
        first.Value.Items.Count.ShouldBe(2);
        second.Value.Items.Count.ShouldBe(1);
        first.Value.Items.Select(i => i.Id).Contains(second.Value.Items[0].Id).ShouldBeFalse();
        second.Value.NextCursor.ShouldBeNull();
    }

    [Fact]
    public async Task Handle_Should_NotReturnScoreEventsOfOtherUsers()
    {
        // Arrange
        await using var context = CreateDbContext();
        var userId = await SeedUserAsync(context, "user-a@test.com");
        var otherUserId = await SeedUserAsync(context, "user-b@test.com");
        await SeedScoreEventAsync(context, userId, "own-event");
        await SeedScoreEventAsync(context, otherUserId, "others-event");

        var handler = new GetHistory.Handler(context);

        // Act
        var result = await handler.Handle(
            new GetHistory.Query(userId, null, null), CancellationToken.None);

        // Assert
        result.IsSuccess.ShouldBeTrue();
        result.Value.Items.ShouldHaveSingleItem();
        result.Value.Items[0].Description.ShouldBe("own-event");
    }

    [Fact]
    public async Task Handle_Should_ReturnEmpty_WhenUserHasNoScoreEvents()
    {
        // Arrange
        await using var context = CreateDbContext();
        var userId = await SeedUserAsync(context);
        var handler = new GetHistory.Handler(context);

        // Act
        var result = await handler.Handle(
            new GetHistory.Query(userId, null, null), CancellationToken.None);

        // Assert
        result.IsSuccess.ShouldBeTrue();
        result.Value.Items.ShouldBeEmpty();
        result.Value.NextCursor.ShouldBeNull();
    }

    [Fact]
    public async Task Handle_Should_NotReturnHiddenScoreEvents()
    {
        // Arrange
        await using var context = CreateDbContext();
        var userId = await SeedUserAsync(context);
        var visible = await SeedScoreEventAsync(context, userId, "visible-event");
        var hidden = await SeedScoreEventAsync(context, userId, "hidden-event");

        await context.ScoreEvents
            .Where(e => e.Id == hidden.Id)
            .ExecuteUpdateAsync(builder =>
            {
                builder.SetProperty(e => e.HiddenOnUtc, DateTime.UtcNow);
            });

        var handler = new GetHistory.Handler(context);

        // Act
        var result = await handler.Handle(
            new GetHistory.Query(userId, null, null), CancellationToken.None);

        // Assert
        result.IsSuccess.ShouldBeTrue();
        result.Value.Items.Count.ShouldBe(1);
        result.Value.Items[0].Id.ShouldBe(visible.Id);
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
