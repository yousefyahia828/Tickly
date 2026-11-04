using Tickly.Api.Scoring;

namespace Tickly.Api.Todos;

/// <summary>
/// A scored todo earns points exactly once: Complete rejects an already completed todo,
/// Reopen and Reschedule are rejected for scored todos, and the ledger allows one
/// "todo.completed" row per todo. So "a completed row exists" means the points are settled.
/// If scored todos ever become reopenable, this check must change with them.
/// </summary>
internal static class ScoredTodoLock
{
    /// Scored todos stay locked until they are completed and their points are recorded.
    public static async Task<bool> IsLockedAsync(
        ApplicationDbContext dbContext,
        TodoItem todo,
        CancellationToken cancellationToken)
    {
        if (!todo.IsScored) return false;
        if (!todo.IsCompleted) return true;

        var settled = await dbContext.ScoreEvents.AnyAsync(
            e => e.TodoItemId == todo.Id && e.Type == ScoreEventTypes.TodoCompleted,
            cancellationToken);

        return !settled;
    }
}