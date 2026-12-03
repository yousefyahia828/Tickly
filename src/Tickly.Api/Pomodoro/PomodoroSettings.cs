using System.ComponentModel.DataAnnotations;

namespace Tickly.Api.Pomodoro;

public sealed class PomodoroSettings
{
    public const string SectionName = "Pomodoro";

    [Range(1, 180)]
    public int DefaultFocusMinutes { get; init; }

    [Range(1, 180)]
    public int MinimumFocusMinutes { get; init; }

    [Range(1, 180)]
    public int MaximumFocusMinutes { get; init; }

    [Range(1, 60)]
    public int BreakMinutes { get; init; }

    // A session is "finished" once its focus time is over. It is only called abandoned
    // when it is still running this long after that.
    [Range(1, 1440)]
    public int AbandonAfterMinutes { get; init; }

    // How early a client may call Complete, to absorb clock drift
    [Range(0, 60)]
    public int CompleteToleranceInSeconds { get; init; }
}
