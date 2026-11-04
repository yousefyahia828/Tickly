using Tickly.Api.Todos.Features;

namespace Tickly.Api.Todos;

internal static class Mappings
{
    public static Create.Command ToCommand(
        this Create.Request request,
        Guid userId)
    {
        return new(
            userId,
            request.Title,
            request.Description,
            request.Priority,
            request.DueOnUtc,
            request.IsScored);
    }

    public static Update.Command ToCommand(
        this Update.Request request,
        Guid userId,
        Guid todoItemId)
    {
        return new(
            userId,
            todoItemId,
            request.Title,
            request.Description,
            request.Priority);
    }

    public static Reschedule.Command ToCommand(
        this Reschedule.Request request,
        Guid userId,
        Guid todoItemId)
    {
        return new(
            userId,
            todoItemId,
            request.DueOnUtc);
    }

    public static Reopen.Command ToCommand(
       this Reopen.Request request,
       Guid userId,
       Guid todoItemId)
    {
        return new(
            userId,
            todoItemId,
            request.DueOnUtc);
    }
}
