using Microsoft.Extensions.Options;
using Tickly.Api.Notifications;
using Tickly.Api.Realtime;
using Tickly.Api.Todos;

namespace Tickly.Api.Scoring;

internal sealed class ScoreService(
    IServiceScopeFactory serviceScopeFactory,
    INotificationService notificationService,
    IOptions<ScoringSettings> options) : IScoreService
{
    private readonly ScoringSettings _settings = options.Value;

    public async Task AwardCompletionAsync(
        Guid todoItemId,
        CancellationToken cancellationToken = default)
    {
        await using var scope = serviceScopeFactory.CreateAsyncScope();
        var dbContext = scope.ServiceProvider.GetRequiredService<ApplicationDbContext>();
        var progressNotifier = scope.ServiceProvider.GetRequiredService<IProgressNotifier>();
        var now = scope.ServiceProvider.GetRequiredService<IDateTimeProvider>().UtcNow;

        var todo = await dbContext.TodoItems
            .AsNoTracking()
            .FirstOrDefaultAsync(t => t.Id == todoItemId, cancellationToken);

        if (todo is not { IsScored: true, IsCompleted: true, CompletedOnUtc: { } completedOn })
        {
            return;
        }

        // Already settled (the todo was reopened and finished again): it never earns or loses points twice
        if (await IsSettledAsync(dbContext, todo.Id, cancellationToken))
        {
            return;
        }

        // Finishing after the due date: the overdue penalty applies exactly once,
        // whether the overdue job or this completion gets there first.
        if (completedOn > todo.DueOnUtc)
        {
            await RecordAsync(
                dbContext, progressNotifier, todo, ScoreEventTypes.TodoOverdue,
                ScoreCalculator.OverduePenalty(todo, _settings),
                "Became overdue", now, cancellationToken);
        }

        var points = ScoreCalculator.CompletionPoints(todo, _settings);
        var description = points == 0 ? "Completed too soon to earn points"
            : completedOn > todo.DueOnUtc ? "Completed after the due date"
            : "Completed before the due date";

        await RecordAsync(
            dbContext, progressNotifier, todo, ScoreEventTypes.TodoCompleted,
            points, description, now, cancellationToken,
            applyDailyReduction: true);
    }

    public async Task ApplyOverduePenaltyAsync(
        Guid todoItemId,
        CancellationToken cancellationToken = default)
    {
        await using var scope = serviceScopeFactory.CreateAsyncScope();
        var dbContext = scope.ServiceProvider.GetRequiredService<ApplicationDbContext>();
        var progressNotifier = scope.ServiceProvider.GetRequiredService<IProgressNotifier>();
        var now = scope.ServiceProvider.GetRequiredService<IDateTimeProvider>().UtcNow;

        var todo = await dbContext.TodoItems
            .AsNoTracking()
            .FirstOrDefaultAsync(t => t.Id == todoItemId, cancellationToken);

        if (todo is not { IsScored: true } || todo.DueOnUtc > now)
        {
            return;
        }

        // A reopened todo that already earned its points does not get an overdue penalty on top
        if (await IsSettledAsync(dbContext, todo.Id, cancellationToken))
        {
            return;
        }

        await RecordAsync(
            dbContext, progressNotifier, todo, ScoreEventTypes.TodoOverdue,
            ScoreCalculator.OverduePenalty(todo, _settings),
            "Became overdue", now, cancellationToken);
    }

    private static Task<bool> IsSettledAsync(
        ApplicationDbContext dbContext,
        Guid todoItemId,
        CancellationToken cancellationToken) =>
        dbContext.ScoreEvents.AnyAsync(
            e => e.TodoItemId == todoItemId && e.Type == ScoreEventTypes.TodoCompleted,
            cancellationToken);

    private async Task RecordAsync(
        ApplicationDbContext dbContext,
        IProgressNotifier progressNotifier,
        TodoItem todo,
        string type,
        int points,
        string description,
        DateTime now,
        CancellationToken cancellationToken,
        bool applyDailyReduction = false)
    {
        await using var transaction = await dbContext.Database.BeginTransactionAsync(cancellationToken);

        // 1) The progress row is created with the user's first scored todo
        await dbContext.Database.ExecuteSqlInterpolatedAsync($"""
            INSERT INTO scoring.user_progress (id, user_id, points, "level", updated_on_utc)
            VALUES ({Guid.CreateVersion7()}, {todo.UserId}, 0, 1, {now})
            ON CONFLICT (user_id) DO NOTHING
            """, cancellationToken);

        // 2) Lock the row first and read the points before the change, so the pushed
        //    difference is the real delta (the GREATEST(..., 0) clamp can absorb part of a penalty).
        //    The lock also serializes concurrent changes for the same user, which is what makes
        //    the daily count below safe: two completions processed at once cannot both see the same count.
        var previousPoints = await dbContext.Database
            .SqlQuery<int>($"""
                SELECT points AS "Value" FROM scoring.user_progress
                WHERE user_id = {todo.UserId} FOR UPDATE
                """)
            .SingleAsync(cancellationToken);

        // 3) Daily limit: the more completions already earned points today, the fewer points the next one earns.
        //    Penalties and zero-point completions are never reduced (and never counted).
        if (applyDailyReduction && points > 0 && _settings.DailyReductionTiers.Count > 0)
        {
            var completionsToday = await DailyCompletions.CountAsync(dbContext, todo.UserId, now, cancellationToken);
            var ratio = ScoreCalculator.DailyRatio(completionsToday, _settings.DailyReductionTiers);

            if (ratio < 1.0)
            {
                points = ScoreCalculator.ApplyDailyRatio(points, ratio);
                description = $"{description} (daily limit: {(int)Math.Round(ratio * 100)}% points)";
            }
        }

        // 4) One ledger row per (todo, type). Zero rows inserted means it was already recorded.
        var inserted = await dbContext.Database.ExecuteSqlInterpolatedAsync($"""
            INSERT INTO scoring.score_events (id, user_id, todo_item_id, "type", points, description, created_on_utc)
            VALUES ({Guid.CreateVersion7()}, {todo.UserId}, {todo.Id}, {type}, {points}, {description}, {now})
            ON CONFLICT (todo_item_id, "type") DO NOTHING
            """, cancellationToken);

        if (inserted == 0)
        {
            await transaction.CommitAsync(cancellationToken);
            return;
        }

        await dbContext.Database.ExecuteSqlInterpolatedAsync($"""
            UPDATE scoring.user_progress
            SET points = GREATEST(points + {points}, 0), updated_on_utc = {now}
            WHERE user_id = {todo.UserId}
            """, cancellationToken);

        var progress = await dbContext.UserProgresses
            .AsNoTracking()
            .Where(p => p.UserId == todo.UserId)
            .Select(p => new { p.Points, p.Level })
            .SingleAsync(cancellationToken);

        // The level only goes up, even when penalties bring the points down
        var newLevel = Math.Max(progress.Level, ScoreCalculator.LevelFor(progress.Points, _settings.Levels));

        if (newLevel > progress.Level)
        {
            await dbContext.Database.ExecuteSqlInterpolatedAsync($"""
                UPDATE scoring.user_progress SET "level" = {newLevel} WHERE user_id = {todo.UserId}
                """, cancellationToken);
        }

        await transaction.CommitAsync(cancellationToken);

        var difference = progress.Points - previousPoints;

        if (difference != 0 || newLevel > progress.Level)
        {
            await progressNotifier.ProgressChangedAsync(
                todo.UserId, progress.Points, newLevel, difference, cancellationToken);
        }

        if (newLevel > progress.Level)
        {
            var maxActive = ScoreCalculator.MaxActiveTodosFor(newLevel, _settings.Levels);

            await notificationService.CreateAsync(
                new CreateNotificationRequest(
                    todo.UserId,
                    ProgressNotificationEvents.LevelUp,
                    $"You reached level {newLevel}",
                    $"You can now have up to {maxActive} active todos.",
                    "progress",
                    null,
                    $"progress.levelup:{todo.UserId}:{newLevel}"),
                cancellationToken);
        }
    }
}