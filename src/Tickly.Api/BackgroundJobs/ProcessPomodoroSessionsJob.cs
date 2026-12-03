using Microsoft.Extensions.Options;
using Quartz;
using Tickly.Api.Common.Extensions;
using Tickly.Api.Pomodoro;

namespace Tickly.Api.BackgroundJobs;

[DisallowConcurrentExecution]
internal sealed class ProcessPomodoroSessionsJob(
    ApplicationDbContext dbContext,
    IDateTimeProvider dateTimeProvider,
    IOptions<PomodoroSettings> settingsOptions,
    ILogger<ProcessPomodoroSessionsJob> logger) : IJob
{
    private const string Unit = "session";

    public async ValueTask Execute(
        IJobExecutionContext context,
        CancellationToken cancellationToken = default)
    {
        var now = dateTimeProvider.UtcNow;
        var abandonAfter = TimeSpan.FromMinutes(settingsOptions.Value.AbandonAfterMinutes);

        // Only when the job was down for a long time: nobody came back, so no credit
        var abandoned = await dbContext.PomodoroSessions
            .Where(s => s.Status == SessionStatus.Running &&
                        s.StartedOnUtc + s.FocusDuration + abandonAfter <= now)
            .ExecuteUpdateAsync(
                set => set
                    .SetProperty(s => s.Status, SessionStatus.Abandoned)
                    .SetProperty(s => s.EndedOnUtc, now),
                cancellationToken);

        // The timer ran out: it counts as completed, ended when the focus time ended
        // (not now), so the break is counted from the right moment.
        // Both updates only touch rows that are still Running, so a user calling
        // Complete or Cancel at the same time simply wins.
        var completed = await dbContext.PomodoroSessions
            .Where(s => s.Status == SessionStatus.Running &&
                        s.StartedOnUtc + s.FocusDuration <= now)
            .ExecuteUpdateAsync(
                set => set
                    .SetProperty(s => s.Status, SessionStatus.Completed)
                    .SetProperty(s => s.EndedOnUtc, s => s.StartedOnUtc + s.FocusDuration)
                    .SetProperty(s => s.BreakEndsOnUtc,
                        s => s.StartedOnUtc + s.FocusDuration + s.BreakDuration),
                cancellationToken);

        logger.LogInformation(
            "Pomodoro sessions processed - {Completed} completed, {Abandoned} abandoned",
            Unit.Pluralize(completed),
            Unit.Pluralize(abandoned));
    }
}
