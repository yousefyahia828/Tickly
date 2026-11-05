using Tickly.Api.Todos;

namespace Tickly.Api.Scoring;

internal sealed class TodoModificationGuard(
    ApplicationDbContext dbContext) : ITodoModificationGuard
{
    public async Task<bool> IsLockedAsync(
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
