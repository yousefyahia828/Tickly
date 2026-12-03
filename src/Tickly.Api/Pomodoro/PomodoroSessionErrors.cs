namespace Tickly.Api.Pomodoro;

public static class PomodoroSessionErrors
{
    public static Error NotFound(Guid id) =>
        Error.NotFound("PomodoroSession.NotFound", $"Pomodoro session with id `{id}` was not found");

    public static readonly Error AlreadyRunning = Error.Conflict(
        "PomodoroSession.AlreadyRunning",
        "You already have a running pomodoro session. Finish or cancel it first");

    public static Error BreakInProgress(DateTime breakEndsOnUtc, DateTime utcNow)
    {
        var remaining = breakEndsOnUtc - utcNow;
        var minutes = (int)Math.Ceiling(Math.Max(remaining.TotalMinutes, 0));

        return Error.Conflict(
            "PomodoroSession.BreakInProgress",
            $"Take a real break. You can start a new session in {minutes} minute(s)");
    }

    public static readonly Error TodoAlreadyCompleted = Error.Conflict(
        "PomodoroSession.TodoAlreadyCompleted",
        "You cannot focus on a todo that is already completed");

    public static readonly Error NotRunning = Error.Conflict(
        "PomodoroSession.NotRunning",
        "This pomodoro session is not running");

    public static readonly Error FocusNotOverYet = Error.Conflict(
        "PomodoroSession.FocusNotOverYet",
        "The focus time is not over yet. Cancel the session if you want to stop early");
}
