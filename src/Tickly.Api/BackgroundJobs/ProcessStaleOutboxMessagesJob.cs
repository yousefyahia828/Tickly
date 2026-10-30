using Quartz;
using Tickly.Api.Common.Extensions;

namespace Tickly.Api.BackgroundJobs;

[DisallowConcurrentExecution]
internal sealed class ProcessStaleOutboxMessagesJob(
    ApplicationDbContext dbContext,
    IDateTimeProvider dateTimeProvider,
    ILogger<ProcessStaleOutboxMessagesJob> logger) : IJob
{
    private const string Unit = "message";

    public async ValueTask Execute(
        IJobExecutionContext context,
        CancellationToken cancellationToken = default)
    {
        // Cleans succeeded, dead and exceeding max retries
        var cutoff = dateTimeProvider.UtcNow.AddDays(-2);

        var count = await dbContext.OutboxMessages
            .Where(m => m.ProcessedOnUtc != null && m.Error == null) // Succeeded
            .Where(m => m.ProcessedOnUtc <= cutoff && m.Error != null) // Failed
            .ExecuteDeleteAsync(cancellationToken);

        logger.LogInformation(
            "Stale outbox messages completed - {Count} cleaned",
            Unit.Pluralize(count));
    }
}
