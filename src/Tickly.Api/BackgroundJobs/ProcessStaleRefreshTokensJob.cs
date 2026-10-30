using Quartz;
using Tickly.Api.Common.Extensions;

namespace Tickly.Api.BackgroundJobs;

[DisallowConcurrentExecution]
internal sealed class ProcessStaleRefreshTokensJob(
    ApplicationDbContext dbContext,
    IDateTimeProvider dateTimeProvider,
    ILogger<ProcessStaleRefreshTokensJob> logger) : TokenCleanupJob, IJob
{
    public async ValueTask Execute(
        IJobExecutionContext context,
        CancellationToken cancellationToken = default)
    {
        var count = await dbContext.RefreshTokens
            .Where(t => t.ExpiresOnUtc <= dateTimeProvider.UtcNow)
            .ExecuteDeleteAsync(cancellationToken);

        logger.LogInformation(
            "Stale refresh tokens processing completed - {Count} cleaned",
            TokenUnit.Pluralize(count));
    }
}
