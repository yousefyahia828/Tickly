using Tickly.Api.Common;
using Tickly.Api.Database;
using Tickly.Api.Scoring;
using Tickly.Api.Scoring.Features;
using Tickly.Api.Users;

namespace Tickly.UnitTests.Scoring;

public sealed class ClearHistoryByDayHandlerTests : BaseHandlerTest
{
    // A local day expressed as UTC instants (here: a UTC+3 day), the way the client sends it
    private static readonly DateTime From = new(2026, 6, 14, 21, 0, 0, DateTimeKind.Utc);
    private static readonly DateTime To = From.AddDays(1);

    [Fact]
    public async Task Handle_Should_HideScoreEvents_InsideTheGivenRange()
    {
        // Arrange
        await using var context = CreateDbContext();
        var userId = await SeedUserAsync(context);

        var atStart = await SeedScoreEventAsync(context, userId, "at-start", From);
        var inDay = await SeedScoreEventAsync(context, userId, "in-day", From.AddHours(10));
        var justBeforeEnd = await SeedScoreEventAsync(context, userId, "before-end", To.AddSeconds(-1));
        var beforeDay = await SeedScoreEventAsync(context, userId, "before-day", From.AddSeconds(-1));
        var atEnd = await SeedScoreEventAsync(context, userId, "at-end", To);
        var afterDay = await SeedScoreEventAsync(context, userId, "after-day", To.AddDays(1));

        var handler = new ClearHistoryByDay.Handler(context, Clock());

        // Act
        var result = await handler.Handle(
            new ClearHistoryByDay.Command(userId, From, To), CancellationToken.None);

        context.ChangeTracker.Clear();

        // Assert: the start is included, the end is not
        result.IsSuccess.ShouldBeTrue();
        result.Value.ClearedCount.ShouldBe(3);
        (await context.ScoreEvents.FindAsync(atStart.Id))!.HiddenOnUtc.ShouldNotBeNull();
        (await context.ScoreEvents.FindAsync(inDay.Id))!.HiddenOnUtc.ShouldNotBeNull();
        (await context.ScoreEvents.FindAsync(justBeforeEnd.Id))!.HiddenOnUtc.ShouldNotBeNull();
        (await context.ScoreEvents.FindAsync(beforeDay.Id))!.HiddenOnUtc.ShouldBeNull();
        (await context.ScoreEvents.FindAsync(atEnd.Id))!.HiddenOnUtc.ShouldBeNull();
        (await context.ScoreEvents.FindAsync(afterDay.Id))!.HiddenOnUtc.ShouldBeNull();
    }

    [Fact]
    public async Task Handle_Should_NotHideScoreEventsOfOtherUsers()
    {
        // Arrange
        await using var context = CreateDbContext();
        var userId = await SeedUserAsync(context, "user-a@test.com");
        var otherUserId = await SeedUserAsync(context, "user-b@test.com");

        var inDay = await SeedScoreEventAsync(context, userId, "in-day", From.AddHours(10));
        var othersInDay = await SeedScoreEventAsync(context, otherUserId, "others-in-day", From.AddHours(10));

        var handler = new ClearHistoryByDay.Handler(context, Clock());

        // Act
        var result = await handler.Handle(
            new ClearHistoryByDay.Command(userId, From, To), CancellationToken.None);

        context.ChangeTracker.Clear();

        // Assert
        result.IsSuccess.ShouldBeTrue();
        result.Value.ClearedCount.ShouldBe(1);
        (await context.ScoreEvents.FindAsync(inDay.Id))!.HiddenOnUtc.ShouldNotBeNull();
        (await context.ScoreEvents.FindAsync(othersInDay.Id))!.HiddenOnUtc.ShouldBeNull();
    }

    [Fact]
    public async Task Handle_Should_ReturnZero_WhenNoScoreEventsMatchTheRange()
    {
        // Arrange
        await using var context = CreateDbContext();
        var userId = await SeedUserAsync(context);
        var handler = new ClearHistoryByDay.Handler(context, Clock());

        // Act
        var result = await handler.Handle(
            new ClearHistoryByDay.Command(userId, From, To), CancellationToken.None);

        context.ChangeTracker.Clear();

        // Assert
        result.IsSuccess.ShouldBeTrue();
        result.Value.ClearedCount.ShouldBe(0);
    }

    [Fact]
    public async Task Handle_Should_NotCountEventsThatAreAlreadyHidden()
    {
        // Arrange
        await using var context = CreateDbContext();
        var userId = await SeedUserAsync(context);
        await SeedScoreEventAsync(context, userId, "in-day", From.AddHours(10));
        var handler = new ClearHistoryByDay.Handler(context, Clock());
        var command = new ClearHistoryByDay.Command(userId, From, To);

        // Act
        var first = await handler.Handle(command, CancellationToken.None);
        var second = await handler.Handle(command, CancellationToken.None);

        // Assert
        first.Value.ClearedCount.ShouldBe(1);
        second.Value.ClearedCount.ShouldBe(0);
    }

    // ---------- Validator

    [Theory]
    [InlineData(24)]
    [InlineData(23)] // a daylight saving day
    [InlineData(25)]
    [InlineData(1)]
    public void Validator_Should_AcceptARangeOfUpToOneDay(int hours)
    {
        var result = new ClearHistoryByDay.Validator().Validate(
            new ClearHistoryByDay.Command(Guid.NewGuid(), From, From.AddHours(hours)));

        result.IsValid.ShouldBeTrue();
    }

    [Theory]
    [InlineData(0)]   // an empty range
    [InlineData(-24)] // the end before the start
    public void Validator_Should_RejectARangeThatDoesNotEndAfterItStarts(int hours)
    {
        var result = new ClearHistoryByDay.Validator().Validate(
            new ClearHistoryByDay.Command(Guid.NewGuid(), From, From.AddHours(hours)));

        result.IsValid.ShouldBeFalse();
        result.Errors.Single().ErrorMessage.ShouldBe("The end of the day must be after its start.");
    }

    [Fact]
    public void Validator_Should_RejectARangeLongerThanOneDay()
    {
        var result = new ClearHistoryByDay.Validator().Validate(
            new ClearHistoryByDay.Command(Guid.NewGuid(), From, From.AddHours(25).AddSeconds(1)));

        result.IsValid.ShouldBeFalse();
        result.Errors.Single().ErrorMessage.ShouldBe("The range can't be longer than one day.");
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
