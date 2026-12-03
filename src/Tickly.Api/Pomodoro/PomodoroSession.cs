namespace Tickly.Api.Pomodoro;

public sealed class PomodoroSession : Entity
{
    private PomodoroSession() { }

    public Guid UserId { get; private init; }
    public Guid TodoItemId { get; private init; }
    public DateTime StartedOnUtc { get; private init; }
    public TimeSpan FocusDuration { get; private init; }
    public TimeSpan BreakDuration { get; private init; }
    public SessionStatus Status { get; private set; }
    public DateTime? EndedOnUtc { get; private set; }

    // Set only when the session completes. The next session cannot start before it.
    public DateTime? BreakEndsOnUtc { get; private set; }

    public DateTime FocusEndsOnUtc => StartedOnUtc + FocusDuration;

    public static PomodoroSession Start(
        Guid userId,
        Guid todoItemId,
        DateTime utcNow,
        TimeSpan focusDuration,
        TimeSpan breakDuration)
    {
        return new PomodoroSession
        {
            Id = Guid.CreateVersion7(),
            UserId = userId,
            TodoItemId = todoItemId,
            StartedOnUtc = utcNow,
            FocusDuration = focusDuration,
            BreakDuration = breakDuration,
            Status = SessionStatus.Running
        };
    }

    public bool IsFocusOver(DateTime utcNow) => utcNow >= FocusEndsOnUtc;

    // The break is counted from the end of the focus time, not from "now",
    // so a user who comes back late does not wait for a break they already had.
    public void Complete() => Finish(SessionStatus.Completed, FocusEndsOnUtc, withBreak: true);

    public void Cancel(DateTime utcNow) => Finish(SessionStatus.Cancelled, utcNow, withBreak: false);

    public void Abandon(DateTime utcNow) => Finish(SessionStatus.Abandoned, utcNow, withBreak: false);

    private void Finish(SessionStatus status, DateTime endedOnUtc, bool withBreak)
    {
        if (Status != SessionStatus.Running)
        {
            return;
        }

        Status = status;
        EndedOnUtc = endedOnUtc;
        BreakEndsOnUtc = withBreak ? endedOnUtc + BreakDuration : null;
    }
}
