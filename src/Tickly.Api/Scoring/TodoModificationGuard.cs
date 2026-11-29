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

    // Keep in sync with IsLockedAsync: a scored todo is unlocked only once it is completed
    // and its completion points are recorded.
    public IQueryable<TodoItem> ExcludeLocked(IQueryable<TodoItem> todos) =>
        todos.Where(t => !t.IsScored || (t.IsCompleted && dbContext.ScoreEvents.Any(e =>
            e.TodoItemId == t.Id && e.Type == ScoreEventTypes.TodoCompleted)));
}
