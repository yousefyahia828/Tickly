using System.ComponentModel.DataAnnotations;

namespace Tickly.Api.Todos;

public sealed class TodoSettings
{
    public const string SectionName = "Todos";

    [Range(5, int.MaxValue)]
    public int MinimumOverdueIntervalInMinutes { get; init; }

    [Range(1, 5_256_000)]
    public int MaxDueInMinutes { get; init; }


    [Range(0, 120)]
    public int DueDateToleranceInSeconds { get; init; }

    /// <summary>
    /// Grace for the scored due window. The form is filled in over time and the date picker drops the seconds,
    /// so a due date picked exactly at the limit would otherwise always arrive a little too early.
    /// </summary>
    [Range(0, 3600)]
    public int ScoredDueDateToleranceInSeconds { get; init; }

    [Range(0.5, 0.95)]
    public double ReminderThreshold { get; init; }
}
