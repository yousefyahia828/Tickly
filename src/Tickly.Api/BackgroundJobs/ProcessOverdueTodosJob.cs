using Dapper;
using Npgsql;
using Quartz;
using System.Text.Json;
using System.Text.Json.Serialization;
using Tickly.Api.Common.Extensions;
using Tickly.Api.Notifications;
using Tickly.Api.Scoring;
using Tickly.Api.Todos;

namespace Tickly.Api.BackgroundJobs;

internal sealed record TodoItemOverdueResponse(
    Guid Id,
    Guid UserId,
    string Title,
    string? Description,
    Priority Priority,
    bool IsCompleted,
    DateTime CreatedOnUtc,
    DateTime DueOnUtc,
    int OverdueReminderCount,
    bool IsScored);

[DisallowConcurrentExecution]
internal sealed class ProcessOverdueTodosJob(
    NpgsqlDataSource dataSource,
    IDateTimeProvider dateTimeProvider,
    INotificationService notificationService,
    IScoreService scoreService,
    ILogger<ProcessOverdueTodosJob> logger) : IJob
{
    private const int BatchSize = 500;
    private const string NotificationType = "todo.overdue";
    private const string EntityType = "todo";
    private const int NotificationIntervalInHours = 24;
    private const int MaxReminders = 15;

    private static readonly JsonSerializerOptions JsonOptions = new()
    {
        Converters = { new JsonStringEnumConverter() }
    };

    public async ValueTask Execute(
        IJobExecutionContext context,
        CancellationToken cancellationToken = default)
    {
        // One timestamp per run: the cutoff, the UPDATE and the titles all agree.
        var utcNow = dateTimeProvider.UtcNow;

        await using var connection = await dataSource.OpenConnectionAsync(cancellationToken);
        await using var transaction = await connection.BeginTransactionAsync(cancellationToken);

        try
        {
            var todos = await GetOverdueTodosAsync(connection, transaction, utcNow, cancellationToken);
            if (todos.Count == 0)
            {
                logger.LogInformation("Overdue todos processing completed - no todos to process");
                await transaction.CommitAsync(cancellationToken);
                return;
            }

            var succeeded = 0;
            var failed = 0;

            foreach (var todo in todos)
            {
                if (await ProcessTodoAsync(connection, transaction, todo, utcNow, cancellationToken))
                {
                    succeeded++;
                }
                else
                {
                    failed++;
                }
            }

            await transaction.CommitAsync(cancellationToken);

            logger.LogInformation(
                "Overdue todos processing completed - {Succeeded} succeeded, {Failed} failed",
                succeeded,
                failed);
        }
        catch (Exception ex)
        {
            logger.LogError(ex, "Overdue todos batch processing failed");
            await transaction.RollbackAsync(CancellationToken.None);
        }
    }

    /// <returns>true if the todo was processed, false if it failed and was rolled back to its savepoint.</returns>
    private async Task<bool> ProcessTodoAsync(
        NpgsqlConnection connection,
        NpgsqlTransaction transaction,
        TodoItemOverdueResponse todo,
        DateTime utcNow,
        CancellationToken cancellationToken)
    {
        // Savepoint per todo: one bad item doesn't poison the whole batch
        // and doesn't leave the transaction in an aborted state.
        const string savepoint = "process_overdue_todo";
        await transaction.SaveAsync(savepoint, cancellationToken);

        try
        {
            // 1) Mark as sent first, so if the notification fails we roll back this update.
            const string sql = """
                               UPDATE todos.todo_items
                               SET last_overdue_reminder_on_utc = @UtcNow,
                                   overdue_reminder_count = overdue_reminder_count + 1
                               WHERE id = @Id
                               """;

            await connection.ExecuteAsync(
                new CommandDefinition(
                    sql,
                    new { UtcNow = utcNow, todo.Id },
                    transaction: transaction,
                    cancellationToken: cancellationToken));

            // 2) Create the notification.
            var request = new CreateNotificationRequest(
                todo.UserId,
                NotificationType,
                BuildOverdueTitle(todo, utcNow),
                JsonSerializer.Serialize(todo, JsonOptions),
                EntityType,
                todo.Id,
                BuildDeduplicationKey(todo));

            await notificationService.CreateAsync(request, cancellationToken);

            // 3) A scored todo loses points once, the first time it becomes overdue.
            //    The ledger is idempotent, so a retry after a rollback is safe.
            if (todo.IsScored && todo.OverdueReminderCount == 0)
            {
                await scoreService.ApplyOverduePenaltyAsync(todo.Id, cancellationToken);
            }

            await transaction.ReleaseAsync(savepoint, cancellationToken);
            return true;
        }
        catch (OperationCanceledException)
        {
            throw; // let the outer catch roll back everything
        }
        catch (Exception ex)
        {
            logger.LogError(ex, "Exception while processing overdue todo '{TodoId}'", todo.Id);

            // Rollback (not Release): undo this todo's UPDATE and clear the aborted state.
            await transaction.RollbackAsync(savepoint, CancellationToken.None);
            return false;
        }
    }

    // Overdue repeats for the same task and due date, so the reminder number is part of the key.
    // OverdueReminderCount is the value before this run's increment, hence the + 1.
    private static string BuildDeduplicationKey(TodoItemOverdueResponse todo) =>
        $"{NotificationType}:{todo.Id}:{todo.DueOnUtc:O}:{todo.OverdueReminderCount + 1}";

    private static string BuildOverdueTitle(TodoItemOverdueResponse todo, DateTime utcNow)
    {
        var overdueFor = (utcNow - todo.DueOnUtc) switch
        {
            { TotalMinutes: < 1 } => "less than a minute",
            { TotalMinutes: < 60 } t => TextExtensions.Pluralize((int)t.TotalMinutes, "minute"),
            { TotalHours: < 24 } t => TextExtensions.Pluralize((int)t.TotalHours, "hour"),
            var t => TextExtensions.Pluralize((int)t.TotalDays, "day")
        };

        return $"\"{todo.Title}\" is overdue by {overdueFor}";
    }

    private static async Task<IReadOnlyList<TodoItemOverdueResponse>> GetOverdueTodosAsync(
        NpgsqlConnection connection,
        NpgsqlTransaction transaction,
        DateTime utcNow,
        CancellationToken cancellationToken)
    {
        const string sql = """
                           SELECT
                               id,
                               user_id AS "UserId",
                               title,
                               description,
                               priority,
                               is_completed AS "IsCompleted",
                               created_on_utc AS "CreatedOnUtc",
                               due_on_utc AS "DueOnUtc",
                               overdue_reminder_count AS "OverdueReminderCount",
                               is_scored AS "IsScored"
                           FROM todos.todo_items
                           WHERE is_completed = false
                             AND due_on_utc <= @UtcNow
                             AND overdue_reminder_count < @MaxReminders
                             AND (last_overdue_reminder_on_utc IS NULL
                                  OR last_overdue_reminder_on_utc <= @Cutoff)
                           ORDER BY due_on_utc
                           LIMIT @BatchSize
                           FOR UPDATE SKIP LOCKED
                           """;

        var cutoff = utcNow.AddHours(-NotificationIntervalInHours);

        var todos = await connection.QueryAsync<TodoItemOverdueResponse>(
            new CommandDefinition(
                sql,
                new { UtcNow = utcNow, MaxReminders, Cutoff = cutoff, BatchSize },
                transaction: transaction,
                cancellationToken: cancellationToken));

        return todos.AsList();
    }
}