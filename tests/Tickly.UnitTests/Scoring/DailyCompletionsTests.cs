using Tickly.Api.Database;
using Tickly.Api.Scoring;
using Tickly.Api.Users;

namespace Tickly.UnitTests.Scoring;

public sealed class DailyCompletionsTests : BaseHandlerTest
{
    private static readonly DateTime Now = new(2026, 12, 5, 15, 30, 0, DateTimeKind.Utc);
    private static readonly DateTime DayStart = new(2026, 12, 5, 0, 0, 0, DateTimeKind.Utc);

    [Fact]
    public void DayStartUtc_Should_BeMidnightUtc()
    {
        DailyCompletions.DayStartUtc(Now).ShouldBe(DayStart);
    }

    [Fact]
    public async Task CountAsync_Should_CountCompletionsThatEarnedPointsToday()
    {
        await using var context = CreateDbContext();
        var userId = await SeedUserAsync(context, "a@test.com");
        await SeedEventAsync(context, userId, points: 20, createdOnUtc: Now.AddHours(-5));
        await SeedEventAsync(context, userId, points: 8, createdOnUtc: Now.AddMinutes(-1)); // a reduced one still counts

        var count = await DailyCompletions.CountAsync(context, userId, Now, CancellationToken.None);

        count.ShouldBe(2);
    }

    [Fact]
    public async Task CountAsync_Should_CountHiddenEvents()
    {
        // Clearing the history must not reset the day
        await using var context = CreateDbContext();
        var userId = await SeedUserAsync(context, "a@test.com");
        await SeedEventAsync(context, userId, points: 20, createdOnUtc: Now.AddHours(-2));
        await SeedEventAsync(context, userId, points: 20, createdOnUtc: Now.AddHours(-1), hiddenOnUtc: Now);

        var count = await DailyCompletions.CountAsync(context, userId, Now, CancellationToken.None);

        count.ShouldBe(2);
    }

    [Fact]
    public async Task CountAsync_Should_IgnoreCompletionsWithoutPoints()
    {
        await using var context = CreateDbContext();
        var userId = await SeedUserAsync(context, "a@test.com");
        await SeedEventAsync(context, userId, points: 0, createdOnUtc: Now.AddHours(-1)); // "completed too soon"
        await SeedEventAsync(context, userId, points: 20, createdOnUtc: Now.AddHours(-1));

        var count = await DailyCompletions.CountAsync(context, userId, Now, CancellationToken.None);

        count.ShouldBe(1);
    }

    [Fact]
    public async Task CountAsync_Should_IgnoreOverduePenalties()
    {
        await using var context = CreateDbContext();
        var userId = await SeedUserAsync(context, "a@test.com");
        await SeedEventAsync(context, userId, points: -15, createdOnUtc: Now.AddHours(-1), type: ScoreEventTypes.TodoOverdue);
        await SeedEventAsync(context, userId, points: 20, createdOnUtc: Now.AddHours(-1));

        var count = await DailyCompletions.CountAsync(context, userId, Now, CancellationToken.None);

        count.ShouldBe(1);
    }

    [Fact]
    public async Task CountAsync_Should_OnlyCountTheUtcDayOfNow()
    {
        await using var context = CreateDbContext();
        var userId = await SeedUserAsync(context, "a@test.com");
        await SeedEventAsync(context, userId, points: 20, createdOnUtc: DayStart.AddSeconds(-1)); // yesterday
        await SeedEventAsync(context, userId, points: 20, createdOnUtc: DayStart);               // first moment of today
        await SeedEventAsync(context, userId, points: 20, createdOnUtc: DayStart.AddDays(1));    // first moment of tomorrow

        var count = await DailyCompletions.CountAsync(context, userId, Now, CancellationToken.None);

        count.ShouldBe(1);
    }

    [Fact]
    public async Task CountAsync_Should_NotCountOtherUsers()
    {
        await using var context = CreateDbContext();
        var userId = await SeedUserAsync(context, "a@test.com");
        var otherUserId = await SeedUserAsync(context, "b@test.com");
        await SeedEventAsync(context, userId, points: 20, createdOnUtc: Now.AddHours(-1));
        await SeedEventAsync(context, otherUserId, points: 20, createdOnUtc: Now.AddHours(-1));

        var count = await DailyCompletions.CountAsync(context, userId, Now, CancellationToken.None);

        count.ShouldBe(1);
    }

    private static async Task<Guid> SeedUserAsync(ApplicationDbContext context, string email)
    {
        var user = User.Create("test", "user", email, "hashed-password");
        user.VerifyEmail();
        user.ClearDomainEvents();

        context.Users.Add(user);
        await context.SaveChangesAsync();

        return user.Id;
    }

    // ScoreEvent is append-only with private setters, so the ledger row is built by reflection
    private static async Task SeedEventAsync(
        ApplicationDbContext context,
        Guid userId,
        int points,
        DateTime createdOnUtc,
        string type = ScoreEventTypes.TodoCompleted,
        DateTime? hiddenOnUtc = null)
    {
        var scoreEvent = (ScoreEvent)Activator.CreateInstance(typeof(ScoreEvent), nonPublic: true)!;
        Set(scoreEvent, nameof(ScoreEvent.Id), Guid.NewGuid());
        Set(scoreEvent, nameof(ScoreEvent.UserId), userId);
        Set(scoreEvent, nameof(ScoreEvent.TodoItemId), Guid.NewGuid());
        Set(scoreEvent, nameof(ScoreEvent.Type), type);
        Set(scoreEvent, nameof(ScoreEvent.Points), points);
        Set(scoreEvent, nameof(ScoreEvent.Description), "test");
        Set(scoreEvent, nameof(ScoreEvent.CreatedOnUtc), createdOnUtc);

        if (hiddenOnUtc is not null)
        {
            Set(scoreEvent, nameof(ScoreEvent.HiddenOnUtc), hiddenOnUtc.Value);
        }

        context.ScoreEvents.Add(scoreEvent);
        await context.SaveChangesAsync();
    }

    private static void Set(object target, string property, object value) =>
        target.GetType().GetProperty(property)!.SetValue(target, value);
}
