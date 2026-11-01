using System.ComponentModel.DataAnnotations;

namespace Tickly.Api.Todos;

public sealed class TodoSettings
{
    public const string SectionName = "Todos";

    [Range(5, int.MaxValue)]
    public int MinimumOverdueIntervalInMinutes { get; init; }

    [Range(0, 120)]
    public int DueDateToleranceInSeconds { get; init; }

    [Range(0.5, 0.95)]
    public double ReminderThreshold { get; init; }
}
