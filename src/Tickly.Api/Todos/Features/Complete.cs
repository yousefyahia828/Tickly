namespace Tickly.Api.Todos.Features;

public static class Complete
{
    internal sealed record Command(Guid UserId, Guid TodoItemId) : ICommand;

    internal sealed class Handler(
        ApplicationDbContext dbContext,
        IDateTimeProvider dateTimeProvider) : ICommandHandler<Command>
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

            if (todoItem.IsCompleted)
            {
                return TodoItemErrors.AlreadyCompleted;
            }

            todoItem.Complete(dateTimeProvider.UtcNow);

            await dbContext.SaveChangesAsync(cancellationToken);

            return Unit.Value;
        }
    }

    public sealed class Endpoint : IEndpoint
    {
        public void MapEndpoint(IEndpointRouteBuilder app)
        {
            app.MapPost("todos/{id:guid}/complete", async (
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
            .ProducesProblem(StatusCodes.Status409Conflict)
            .Produces(StatusCodes.Status403Forbidden)
            .Produces(StatusCodes.Status401Unauthorized)
            .Produces(StatusCodes.Status204NoContent);
        }
    }
}
