namespace Tickly.Api.Todos;

public interface ITodoModificationGuard
{
    public Task<bool> IsLockedAsync(TodoItem todo, CancellationToken cancellationToken);
}
