using Quartz;
using Tickly.Api.Common.Extensions;
using Tickly.Api.Users;

namespace Tickly.Api.BackgroundJobs;

[DisallowConcurrentExecution]
internal sealed class ProcessStaleEmailVerificationTokensJob(
    IServiceScopeFactory serviceScopeFactory,
    ILogger<ProcessStaleEmailVerificationTokensJob> logger) : TokenCleanupJob, IJob
{
    public async ValueTask Execute(
        IJobExecutionContext context,
        CancellationToken cancellationToken = default)
    {
        await using var scope = serviceScopeFactory.CreateAsyncScope();
        var dbContext = scope.ServiceProvider.GetRequiredService<ApplicationDbContext>();
        var dateTimeProvider = scope.ServiceProvider.GetRequiredService<IDateTimeProvider>();

        var count = await dbContext.Database
            .ExecuteSqlInterpolatedAsync(
                $"""
                WITH deleted AS (
                    DELETE FROM identity.email_verification_tokens t
                    WHERE t.expires_on_utc <= {dateTimeProvider.UtcNow}
                    RETURNING t.user_id, t.type
                )
                UPDATE identity.users u
                SET pending_email = NULL
                FROM deleted d
                WHERE d.user_id = u.id
                      AND d.type = {nameof(EmailVerificationTokenType.EmailChangeVerification)}
                """,
                cancellationToken);

        logger.LogInformation(
            "Stale email verification tokens processing completed - {Count} cleaned",
            TokenUnit.Pluralize(count));
    }
}