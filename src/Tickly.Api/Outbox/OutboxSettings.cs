using System.ComponentModel.DataAnnotations;

namespace Tickly.Api.Outbox;

public sealed class OutboxSettings
{
    public const string SectionName = "Outbox";

    [Range(1, 5)]
    public int MaxRetries { get; init; }

    [Range(1, 1000)]
    public int BatchSize { get; init; }
}
