using Quartz;
using Tickly.Api.Common.Extensions;

namespace Tickly.Api.BackgroundJobs;

[DisallowConcurrentExecution]
internal sealed class ProcessStalePasswordResetTokensJob(
    ApplicationDbContext dbContext,
    IDateTimeProvider dateTimeProvider,
    ILogger<ProcessStalePasswordResetTokensJob> logger) : TokenCleanupJob, IJob
{
    public async ValueTask Execute(
        IJobExecutionContext context,
        CancellationToken cancellationToken = default)
    {
        var count = await dbContext.PasswordResetTokens
            .Where(t => t.ExpiresOnUtc <= dateTimeProvider.UtcNow)
            .ExecuteDeleteAsync(cancellationToken);

        logger.LogInformation(
            "Stale password reset tokens processing completed - {Count} cleaned",
            TokenUnit.Pluralize(count));
    }
}
