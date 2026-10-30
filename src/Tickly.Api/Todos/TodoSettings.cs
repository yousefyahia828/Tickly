using System.ComponentModel.DataAnnotations;

namespace Tickly.Api.Todos;

public sealed class TodoSettings
{
    public const string SectionName = "Todos";

    [Range(5, int.MaxValue)]
    public int MinimumOverdueIntervalInMinutes { get; init; }
}
