namespace Tickly.Api.Todos;

public static class TodoItemErrors
{
    public static Error NotFound(Guid id) =>
        Error.NotFound("TodoItem.NotFound", $"Todo item with id `{id}` was not found");

    public static readonly Error AlreadyCompleted = Error.Conflict(
        "TodoItem.AlreadyCompleted", "Todo item is already completed");

    public static readonly Error NotCompleted = Error.Forbidden(
        "Todo.NotCompleted", "Todo must be completed to perform this action");

    public static readonly Error ScoredTodoIsLocked = Error.Forbidden(
        "Todo.ScoredTodoIsLocked",
        "Scored todos are locked: they cannot be edited, rescheduled, reopened, or deleted");

    public static readonly Error LimitReached = Error.Conflict(
        "Todo.LimitReached",
        "You have reached the active todo limit for your level. Complete scored todos to earn points and level up");
}
