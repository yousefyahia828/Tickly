using Quartz;
using Tickly.Api.Common.Extensions;

namespace Tickly.Api.BackgroundJobs;

[DisallowConcurrentExecution]
internal sealed class ProcessStaleEmailVerificationTokensJob(
    ApplicationDbContext dbContext,
    IDateTimeProvider dateTimeProvider,
    ILogger<ProcessStaleEmailVerificationTokensJob> logger) : TokenCleanupJob, IJob
{
    public async ValueTask Execute(
        IJobExecutionContext context,
        CancellationToken cancellationToken = default)
    {
        var count = await dbContext.EmailVerificationTokens
            .Where(t => t.ExpiresOnUtc <= dateTimeProvider.UtcNow)
            .ExecuteDeleteAsync(cancellationToken);

        logger.LogInformation(
            "Stale email verification tokens processing completed - {Count} cleaned",
            TokenUnit.Pluralize(count));
    }
}