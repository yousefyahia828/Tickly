using System.Linq.Expressions;

namespace Tickly.Api.Todos;

public static class TodoItemFilters
{
    public static Expression<Func<TodoItem, bool>> Pending(DateTime now) =>
        t => !t.IsCompleted && t.ReminderOnUtc > now;

    public static Expression<Func<TodoItem, bool>> DueSoon(DateTime now) =>
        t => !t.IsCompleted && t.ReminderOnUtc <= now && t.DueOnUtc > now;

    public static Expression<Func<TodoItem, bool>> Overdue(DateTime now) =>
        t => !t.IsCompleted && t.DueOnUtc <= now;
}