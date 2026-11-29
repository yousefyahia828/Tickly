namespace Tickly.Api.Todos;

public interface ITodoModificationGuard
{
    public Task<bool> IsLockedAsync(TodoItem todo, CancellationToken cancellationToken);

    /// <summary>
    /// Keeps only the todos that are not locked right now. Same rule as <see cref="IsLockedAsync"/>,
    /// but as a query, so set-based operations (such as clearing completed todos) can use it.
    /// </summary>
    public IQueryable<TodoItem> ExcludeLocked(IQueryable<TodoItem> todos);
}
