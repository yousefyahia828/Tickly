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

    // Set when the user clears the row from their history. The row itself is never deleted:
    // it is what settles the todo (ScoreService.IsSettledAsync / TodoModificationGuard),
    // so removing it would let the todo earn its points again or leave it locked forever.
    // Only the history query filters on this. Settlement checks must keep seeing hidden rows.
    public DateTime? HiddenOnUtc { get; private set; }
}
