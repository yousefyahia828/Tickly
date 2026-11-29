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
        "This scored todo is locked until it is completed and its points are recorded");

    public static readonly Error PointsNotRecordedYet = Error.Conflict(
        "Todo.PointsNotRecordedYet",
        "The points for this todo are still being recorded. Try again in a moment");

    public static readonly Error CompletedUseReopen = Error.Conflict(
        "Todo.CompletedUseReopen",
        "This todo is completed. Reopen it to give it a new due date");

    public static Error LockedFor(TodoItem todo) =>
        todo.IsCompleted ? PointsNotRecordedYet : ScoredTodoIsLocked;

    public static readonly Error LimitReached = Error.Conflict(
        "Todo.LimitReached",
        "You have reached the active todo limit for your level. Complete scored todos to earn points and level up");
}
