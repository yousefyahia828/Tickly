namespace Tickly.Api.Todos.Features;

public static class Delete
{
    internal sealed record Command(Guid UserId, Guid TodoItemId) : ICommand;

    internal sealed class Handler(
        ApplicationDbContext dbContext,
        ITodoModificationGuard todoModificationGuard) : ICommandHandler<Command>
    {
        public async Task<Result> Handle(
            Command command,
            CancellationToken cancellationToken)
        {
            var todoItem = await dbContext.TodoItems.FirstOrDefaultAsync(
                t => t.Id == command.TodoItemId && t.UserId == command.UserId,
                cancellationToken);

            if (todoItem is null)
            {
                return TodoItemErrors.NotFound(command.TodoItemId);
            }

            if (todoItem.IsScored &&
                await todoModificationGuard.IsLockedAsync(todoItem, cancellationToken))
            {
                return TodoItemErrors.LockedFor(todoItem);
            }

            dbContext.TodoItems.Remove(todoItem); ;

            await dbContext.SaveChangesAsync(cancellationToken);

            return Unit.Value;
        }
    }

    public sealed class Endpoint : IEndpoint
    {
        public void MapEndpoint(IEndpointRouteBuilder app)
        {
            app.MapDelete("todos/{id:guid}", async (
                Guid id,
                IUserContext userContext,
                ISender sender,
                CancellationToken cancellationToken) =>
            {
                var command = new Command(userContext.UserId, id);

                var result = await sender.Send(command, cancellationToken);

                return result.Match(Results.NoContent, CustomResults.Problem);
            })
            .WithTags(Tags.Todos)
            .RequireAuthorization(Policies.EmailVerified)
            .ProducesProblem(StatusCodes.Status404NotFound)
            .Produces(StatusCodes.Status403Forbidden)
            .Produces(StatusCodes.Status401Unauthorized)
            .Produces(StatusCodes.Status204NoContent);
        }
    }
}
