namespace Tickly.Api.Pomodoro;

internal static class SessionRules
{
    // A running session whose focus time ended long ago is abandoned, not completed.
    // Normally the job completes it within a minute, so this is a safety net.
    public static bool IsAbandoned(
        PomodoroSession session,
        DateTime utcNow,
        PomodoroSettings settings) =>
        session.Status == SessionStatus.Running &&
        utcNow >= session.FocusEndsOnUtc.AddMinutes(settings.AbandonAfterMinutes);
}
