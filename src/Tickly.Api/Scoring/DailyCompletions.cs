namespace Tickly.Api.Scoring;

/// <summary>
/// How many scored completions already earned points today. Read from the ledger on purpose:
/// hidden rows (cleared history) still count, otherwise clearing the history would reset the day.
/// </summary>
internal static class DailyCompletions
{
    // The day is a UTC day for now. Everything that needs "today" goes through here,
    // so a per-user time zone later is a change in one place.
    public static DateTime DayStartUtc(DateTime now) => DateTime.SpecifyKind(now.Date, DateTimeKind.Utc);

    public static Task<int> CountAsync(
        ApplicationDbContext dbContext,
        Guid userId,
        DateTime now,
        CancellationToken cancellationToken)
    {
        var dayStart = DayStartUtc(now);
        var dayEnd = dayStart.AddDays(1);

        return dbContext.ScoreEvents.CountAsync(
            e => e.UserId == userId &&
                 e.Type == ScoreEventTypes.TodoCompleted &&
                 e.Points > 0 &&
                 e.CreatedOnUtc >= dayStart &&
                 e.CreatedOnUtc < dayEnd,
            cancellationToken);
    }
}
