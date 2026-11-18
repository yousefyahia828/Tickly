using Dapper;
using Microsoft.Extensions.Options;
using Npgsql;
using Quartz;
using System.Reflection;
using System.Text.Json;
using Tickly.Api.Outbox;

namespace Tickly.Api.BackgroundJobs;

internal sealed record OutboxResponse(Guid Id, string Type, string Content, int RetryCount);

internal sealed class ProcessOutboxMessagesJob(
    NpgsqlDataSource dataSource,
    ILogger<ProcessOutboxMessagesJob> logger,
    IOptions<OutboxSettings> outboxSettingOptions,
    IDateTimeProvider dateTimeProvider,
    INotificationPublisher publisher) : IJob
{
    private static readonly Dictionary<string, Type> DomainEventTypes = Assembly
        .GetExecutingAssembly()
        .GetTypes()
        .Where(t => t.IsAssignableTo(typeof(IDomainEvent)))
        .ToDictionary(t => t.Name); // Key

    private readonly OutboxSettings _outboxSettings = outboxSettingOptions.Value;


    public async ValueTask Execute(
        IJobExecutionContext context,
        CancellationToken cancellationToken = new CancellationToken())
    {
        await using var connection = await dataSource.OpenConnectionAsync(cancellationToken);
        await using var transaction = await connection.BeginTransactionAsync(cancellationToken);

        var messages = await GetOutboxMessagesAsync(connection, transaction, cancellationToken);
        if (messages.Count == 0)
        {
            logger.LogInformation("No outbox messages found");
            await transaction.CommitAsync(cancellationToken);
            await Task.Delay(1000, cancellationToken);
            return;
        }

        try
        {
            foreach (var message in messages)
            {
                await ProcessOutboxMessageAsync(connection, transaction, message, cancellationToken);
            }

            logger.LogInformation("Outbox processing completed - {Count} message(s)", messages.Count);

            await transaction.CommitAsync(cancellationToken);
        }
        catch (Exception ex)
        {
            logger.LogError(ex, "Outbox batch processing failed");
            await transaction.RollbackAsync(cancellationToken);
        }
    }

    private async Task ProcessOutboxMessageAsync(
        NpgsqlConnection connection,
        NpgsqlTransaction transaction,
        OutboxResponse message,
        CancellationToken cancellationToken)
    {
        try
        {
            if (!DomainEventTypes.TryGetValue(message.Type, out var domainEventType))
            {
                throw new InvalidOperationException($"Unknown domain event type {message.Type}");
            }

            var domainEvent = (IDomainEvent?)JsonSerializer.Deserialize(message.Content, domainEventType);
            if (domainEvent is null)
            {
                await MarkFailedAsync(
                    connection,
                    transaction,
                    message,
                    error: "Failed to deserialize domain event",
                    isDead: true);
                return;
            }

            await publisher.PublishAsync(domainEvent, cancellationToken);

            await MarkProcessedAsync(connection, transaction, message.Id);
        }
        catch (JsonException ex)
        {
            logger.LogError("Deserialization failed for outbox message {MessageId}", message.Id);

            await MarkFailedAsync(connection, transaction, message, error: ex.Message, isDead: true);
        }
        catch (BroadcastFailedException ex)
        {
            foreach (var typedException in ex.TypedExceptions)
            {
                logger.LogError(
                    typedException.Exception,
                    "Exception while processing outbox message {MessageId} from handler {HandlerType}",
                    message.Id,
                    typedException.Type);
            }

            var error = ConstructErrorMessage(ex);

            await MarkFailedAsync(connection, transaction, message, error: error);
        }
        catch (Exception ex)
        {
            logger.LogError(
                ex,
                "Exception while processing outbox message {MessageId}",
                message.Id);

            await MarkFailedAsync(connection, transaction, message, ex.Message);
        }
    }


    private async Task MarkProcessedAsync(
        NpgsqlConnection connection,
        NpgsqlTransaction transaction,
        Guid messageId)
    {
        const string sql = """
                           UPDATE messaging.outbox_messages
                           SET processed_on_utc = @ProcessedOnUtc,
                               error = NULL
                           WHERE id = @Id;
                           """;

        await connection.ExecuteAsync(
            sql,
            new
            {
                ProcessedOnUtc = dateTimeProvider.UtcNow,
                Id = messageId
            },
            transaction: transaction);
    }


    private async Task MarkFailedAsync(
        NpgsqlConnection connection,
        NpgsqlTransaction transaction,
        OutboxResponse message,
        string error,
        bool isDead = false)
    {
        var retryCount = message.RetryCount + 1;

        var shouldBeMarkedAsProcessed = isDead || retryCount >= _outboxSettings.MaxRetries;

        DateTime? processedOnUtc = shouldBeMarkedAsProcessed
            ? dateTimeProvider.UtcNow
            : null;

        const string sql = $"""
                            UPDATE messaging.outbox_messages
                            SET retry_count = @RetryCount,
                                error = @Error,
                                processed_on_utc = @ProcessedOnUtc
                            WHERE id = @Id;
                            """;

        await connection.ExecuteAsync(
            sql,
            new
            {
                RetryCount = retryCount,
                Error = error,
                ProcessedOnUtc = processedOnUtc,
                message.Id
            },
            transaction: transaction);
    }

    private async Task<IReadOnlyList<OutboxResponse>> GetOutboxMessagesAsync(
        NpgsqlConnection connection,
        NpgsqlTransaction transaction,
        CancellationToken cancellationToken = default)
    {
        const string sql = """
                           SELECT 
                               id AS "Id", 
                               type AS "Type", 
                               content AS "Content", 
                               retry_count AS "RetryCount"
                           FROM messaging.outbox_messages o
                           WHERE o.processed_on_utc IS NULL AND 
                                 o.retry_count < @MaxRetries
                           ORDER BY o.created_on_utc
                           LIMIT @BatchSize
                           FOR UPDATE SKIP LOCKED;  
                           """;

        return
        [
            .. await connection.QueryAsync<OutboxResponse>(
                new CommandDefinition(
                    sql,
                    new
                    { _outboxSettings.MaxRetries , _outboxSettings.BatchSize },
                    transaction: transaction,
                    cancellationToken: cancellationToken))

        ];
    }

    private static string ConstructErrorMessage(BroadcastFailedException ex)
    {
        var messages = ex.TypedExceptions.Select(t => $"[{t.Type.Name}]: {t.Exception.Message}");
        return string.Join(", ", messages);
    }
}