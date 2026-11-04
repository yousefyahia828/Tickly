namespace Tickly.Api.Scoring;

public static class ScoreEventTypes
{
    public const string TodoCompleted = "todo.completed";
    public const string TodoOverdue = "todo.overdue";
}

/// <summary>
/// Append-only ledger. A todo has at most one row per type, which makes awarding idempotent.
/// </summary>
public sealed class ScoreEvent : Entity
{
    private ScoreEvent() { }

    public Guid UserId { get; private set; }
    public Guid TodoItemId { get; private set; }
    public string Type { get; private set; } = null!;
    public int Points { get; private set; }
    public string Description { get; private set; } = null!;
    public DateTime CreatedOnUtc { get; private set; }
}
