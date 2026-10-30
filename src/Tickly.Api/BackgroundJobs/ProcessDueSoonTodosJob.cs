using Dapper;
using Npgsql;
using Quartz;
using System.Text.Json;
using System.Text.Json.Serialization;
using Tickly.Api.Common.Extensions;
using Tickly.Api.Notifications;
using Tickly.Api.Todos;

namespace Tickly.Api.BackgroundJobs;

internal sealed record TodoItemDueSoonResponse(
    Guid Id,
    Guid UserId,
    string Title,
    string? Description,
    Priority Priority,
    bool IsCompleted,
    DateTime CreatedOnUtc,
    DateTime DueOnUtc);

[DisallowConcurrentExecution]
internal sealed class ProcessDueSoonTodosJob(
    NpgsqlDataSource dataSource,
    IDateTimeProvider dateTimeProvider,
    INotificationService notificationService,
    ILogger<ProcessDueSoonTodosJob> logger) : IJob
{
    private const int BatchSize = 500;
    private const string NotificationType = "todo.duesoon";
    private const string EntityType = "todo";

    private static readonly JsonSerializerOptions JsonOptions = new()
    {
        Converters = { new JsonStringEnumConverter() }
    };

    public async ValueTask Execute(
        IJobExecutionContext context,
        CancellationToken cancellationToken = default)
    {
        // One timestamp per run: the query, the UPDATE and the titles all agree.
        var utcNow = dateTimeProvider.UtcNow;

        await using var connection = await dataSource.OpenConnectionAsync(cancellationToken);
        await using var transaction = await connection.BeginTransactionAsync(cancellationToken);

        try
        {
            var todos = await GetDueSoonTodosAsync(connection, transaction, utcNow, cancellationToken);
            if (todos.Count == 0)
            {
                logger.LogInformation("Due soon todos processing completed - no todos to process");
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
                "Due soon todos processing completed - {Succeeded} succeeded, {Failed} failed",
                succeeded,
                failed);
        }
        catch (Exception ex)
        {
            logger.LogError(ex, "Due soon todos batch processing failed");
            await transaction.RollbackAsync(CancellationToken.None);
        }
    }

    /// <returns>true if the todo was processed, false if it failed and was rolled back to its savepoint.</returns>
    private async Task<bool> ProcessTodoAsync(
        NpgsqlConnection connection,
        NpgsqlTransaction transaction,
        TodoItemDueSoonResponse todo,
        DateTime utcNow,
        CancellationToken cancellationToken)
    {
        // Savepoint per todo: one bad item doesn't poison the whole batch
        // and doesn't leave the transaction in an aborted state.
        const string savepoint = "process_due_soon_todo";
        await transaction.SaveAsync(savepoint, cancellationToken);

        try
        {
            // 1) Mark as sent first, so if the notification fails we roll back this update.
            const string sql = """
                               UPDATE todos.todo_items
                               SET reminder_sent_on_utc = @UtcNow
                               WHERE id = @Id
                               """;

            await connection.ExecuteAsync(
                new CommandDefinition(
                    sql,
                    new { UtcNow = utcNow, todo.Id },
                    transaction,
                    cancellationToken: cancellationToken));

            // 2) Create the notification.
            var request = new CreateNotificationRequest(
                todo.UserId,
                NotificationType,
                BuildDueSoonTitle(todo, utcNow),
                JsonSerializer.Serialize(todo, JsonOptions),
                EntityType,
                todo.Id,
                BuildDeduplicationKey(todo));

            await notificationService.CreateAsync(request, cancellationToken);

            await transaction.ReleaseAsync(savepoint, cancellationToken);
            return true;
        }
        catch (OperationCanceledException)
        {
            throw; // let the outer catch roll back everything
        }
        catch (Exception ex)
        {
            logger.LogError(ex, "Exception while processing due soon todo '{TodoId}'", todo.Id);
            await transaction.RollbackAsync(savepoint, CancellationToken.None);
            return false;
        }
    }

    // Due soon fires once per due date, so the due date alone makes the key unique.
    private static string BuildDeduplicationKey(TodoItemDueSoonResponse todo) =>
        $"{NotificationType}:{todo.Id}:{todo.DueOnUtc:O}";

    private static string BuildDueSoonTitle(TodoItemDueSoonResponse todo, DateTime utcNow)
    {
        var dueIn = todo.DueOnUtc - utcNow;

        var when = dueIn switch
        {
            { TotalMinutes: <= 1 } => "in less than a minute",
            { TotalMinutes: < 60 } t => $"in {TextExtensions.Pluralize((int)t.TotalMinutes, "minute")}",
            { TotalHours: < 24 } t => $"in {TextExtensions.Pluralize((int)t.TotalHours, "hour")}",
            _ => $"on {todo.DueOnUtc:MMM dd, HH:mm} UTC"
        };

        return $"\"{todo.Title}\" is due {when}";
    }

    private static async Task<IReadOnlyList<TodoItemDueSoonResponse>> GetDueSoonTodosAsync(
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
                               due_on_utc AS "DueOnUtc"
                           FROM todos.todo_items
                           WHERE is_completed = false
                             AND reminder_sent_on_utc IS NULL
                             AND reminder_on_utc <= @UtcNow
                             AND @UtcNow < due_on_utc
                           ORDER BY due_on_utc
                           LIMIT @BatchSize
                           FOR UPDATE SKIP LOCKED
                           """;

        var todos = await connection.QueryAsync<TodoItemDueSoonResponse>(
            new CommandDefinition(
                sql,
                new { UtcNow = utcNow, BatchSize },
                transaction,
                cancellationToken: cancellationToken));

        return todos.AsList();
    }
}