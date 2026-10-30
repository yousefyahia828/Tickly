namespace Tickly.Api.Todos;

public static class TodoItemErrors
{
    public static Error NotFound(Guid id) =>
        Error.NotFound("TodoItem.NotFound", $"Todo item with id `{id}` was not found");

    public static readonly Error AlreadyCompleted = Error.Conflict(
        "TodoItem.AlreadyCompleted", "Todo item is already completed");

    public static readonly Error NotCompleted = Error.Forbidden(
        "Todo.NotCompleted", "Todo must be completed to perform this action");
}
