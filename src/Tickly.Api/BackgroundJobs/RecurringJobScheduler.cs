using Quartz;

namespace Tickly.Api.BackgroundJobs;

internal sealed class RecurringJobScheduler(
    ISchedulerFactory schedulerFactory,
    ILogger<RecurringJobScheduler> logger) : BackgroundService
{
    private const double WorkerStaggerSeconds = 3.33;
    private const int RepeatIndefinitely = -1;

    private static readonly AddJobOptions AddJobOptions = new()
    {
        Replace = true
    };

    protected override async Task ExecuteAsync(CancellationToken stoppingToken)
    {
        var scheduler = await schedulerFactory.GetScheduler(stoppingToken);

        await AddOrUpdateRecurringJobAsync<ProcessOutboxMessagesJob>(
            scheduler,
            "outbox-job",
            "outbox-trigger",
            TimeSpan.FromSeconds(10),
            workersCount: 3,
            cancellationToken: stoppingToken);

        await AddOrUpdateRecurringJobAsync<ProcessDueSoonTodosJob>(
            scheduler,
            "duesoon-job",
            "duesoon-trigger",
            TimeSpan.FromSeconds(20),
            workersCount: 1,
            cancellationToken: stoppingToken);

        await AddOrUpdateRecurringJobAsync<ProcessOverdueTodosJob>(
            scheduler,
            "overdue-job",
            "overdue_trigger",
            TimeSpan.FromSeconds(20),
            workersCount: 1,
            cancellationToken: stoppingToken);

        await AddOrUpdateRecurringJobAsync<ProcessStaleRefreshTokensJob>(
            scheduler,
            "stale-refresh-tokens-job",
            "stale-refresh-tokens-trigger",
            TimeSpan.FromDays(2),
            workersCount: 1,
            cancellationToken: stoppingToken);

        await AddOrUpdateRecurringJobAsync<ProcessStaleEmailVerificationTokensJob>(
            scheduler,
            "stale-email-verification-tokens-job",
            "stale-email-verification-tokens-trigger",
            TimeSpan.FromMinutes(1),
            workersCount: 1,
            cancellationToken: stoppingToken);

        await AddOrUpdateRecurringJobAsync<ProcessStalePasswordResetTokensJob>(
            scheduler,
            "stale-password-reset-tokens-job",
            "stale-password-reset-tokens-trigger",
            TimeSpan.FromDays(2),
            workersCount: 1,
            cancellationToken: stoppingToken);

        await AddOrUpdateRecurringJobAsync<ProcessPomodoroSessionsJob>(
            scheduler,
            "pomodoro-sessions-job",
            "pomodoro-sessions-trigger",
            TimeSpan.FromMinutes(1),
            workersCount: 1,
            cancellationToken: stoppingToken);

        await AddOrUpdateRecurringJobAsync<ProcessStaleOutboxMessagesJob>(
            scheduler,
            "stale-outbox-job",
            "stale-outbox-trigger",
            TimeSpan.FromDays(2),
            workersCount: 1,
            cancellationToken: stoppingToken);
    }

    /// <summary>
    /// Hangfire-like AddOrUpdate:
    /// - creates missing workers
    /// - updates the job definition
    /// - reschedules the trigger if the interval changed OR the trigger is stuck
    ///   (Error / Paused / Complete), so restarts don't reset a healthy fire time
    ///   but do recover broken triggers
    /// - removes workers that exceed the new workersCount
    /// </summary>
    private async Task AddOrUpdateRecurringJobAsync<TJob>(
        IScheduler scheduler,
        string jobKeyName,
        string triggerKeyName,
        TimeSpan interval,
        int workersCount = 1,
        CancellationToken cancellationToken = default)
        where TJob : IJob
    {
        for (var i = 0; i < workersCount; i++)
        {
            var jobKey = new JobKey($"{jobKeyName}-{i + 1}");
            var triggerKey = new TriggerKey($"{triggerKeyName}-{i + 1}");

            // 1) Add or replace the job definition (type / durability changes are applied)
            var job = JobBuilder.Create<TJob>()
                .WithIdentity(jobKey)
                .StoreDurably()
                .Build();

            await scheduler.AddJob(job, AddJobOptions, cancellationToken);

            // 2) Build the desired trigger
            var desiredTrigger = TriggerBuilder.Create()
                .ForJob(jobKey)
                .WithIdentity(triggerKey)
                .StartAt(DateTimeOffset.UtcNow.AddSeconds(i * WorkerStaggerSeconds))
                .WithSimpleSchedule(s => s
                    .WithInterval(interval)
                    .RepeatForever()
                    .WithMisfireInstruction(SimpleTriggerMisfireInstruction.SmartPolicy))
                .Build();

            var existingTrigger = await scheduler.GetTrigger(triggerKey, cancellationToken);

            if (existingTrigger is null)
            {
                await scheduler.ScheduleJob(desiredTrigger, cancellationToken: cancellationToken);
                continue;
            }

            // 3) Interval unchanged -> keep the current next-fire-time,
            //    unless the trigger is stuck in a bad state
            if (existingTrigger is ISimpleTrigger simple &&
                simple.RepeatInterval == interval &&
                simple.RepeatCount == RepeatIndefinitely)
            {
                var state = await scheduler.GetTriggerState(triggerKey, cancellationToken);

                if (state is not (TriggerState.Error or TriggerState.Paused or TriggerState.Complete))
                {
                    continue;
                }

                logger.LogWarning(
                    "Trigger '{TriggerKey}' was in state {State}, rescheduling it",
                    triggerKey,
                    state);
            }

            // 4) Interval changed, trigger type changed, or trigger stuck -> replace the trigger
            await scheduler.RescheduleJob(triggerKey, desiredTrigger, cancellationToken);
        }

        await RemoveExtraWorkersAsync(scheduler, jobKeyName, workersCount, cancellationToken);
    }

    /// <summary>
    /// If workersCount was reduced (e.g. 3 -> 2), delete the leftover jobs.
    /// DeleteJob also removes the job's triggers.
    /// </summary>
    private static async Task RemoveExtraWorkersAsync(
        IScheduler scheduler,
        string jobKeyName,
        int workersCount,
        CancellationToken cancellationToken)
    {
        var prefix = $"{jobKeyName}-";
        var allJobKeys = await scheduler.GetJobKeys(GroupMatcher<JobKey>.AnyGroup(), cancellationToken);

        foreach (var key in allJobKeys)
        {
            if (!key.Name.StartsWith(prefix, StringComparison.Ordinal))
            {
                continue;
            }

            if (int.TryParse(key.Name.AsSpan(prefix.Length), out var workerNumber) &&
                workerNumber > workersCount)
            {
                await scheduler.DeleteJob(key, cancellationToken);
            }
        }
    }
}