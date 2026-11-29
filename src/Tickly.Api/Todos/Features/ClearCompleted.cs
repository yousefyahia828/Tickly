namespace Tickly.Api.Todos.Features;

public static class ClearCompleted
{
    internal sealed record Response(int DeletedCount, int SkippedCount);

    internal sealed record Command(Guid UserId) : ICommand<Response>;

    internal sealed class Handler(
        ApplicationDbContext dbContext,
        ITodoModificationGuard todoModificationGuard) : ICommandHandler<Command, Response>
    {
        public async Task<Result<Response>> Handle(
            Command command,
            CancellationToken cancellationToken)
        {
            var completed = dbContext.TodoItems
                .Where(t => t.UserId == command.UserId && t.IsCompleted);

            // A scored todo can only go once its completion points are recorded. The guard owns that
            // rule (Scoring implements it), so this module does not need to know about score events.
            // Score events have no foreign key to the todo, so the points a user already earned
            // are never touched by this.
            var deleted = await todoModificationGuard.ExcludeLocked(completed)
                .ExecuteDeleteAsync(cancellationToken);

            // Whatever is still completed is a scored todo whose points are still being recorded
            var skipped = await completed.CountAsync(cancellationToken);

            return new Response(deleted, skipped);
        }
    }

    public sealed class Endpoint : IEndpoint
    {
        public void MapEndpoint(IEndpointRouteBuilder app)
        {
            app.MapPost("todos/clear-completed", async (
                IUserContext userContext,
                ISender sender,
                CancellationToken cancellationToken) =>
            {
                var command = new Command(userContext.UserId);

                var result = await sender.Send(command, cancellationToken);

                return result.Match(Results.Ok, CustomResults.Problem);
            })
            .WithTags(Tags.Todos)
            .RequireAuthorization(Policies.EmailVerified)
            .Produces(StatusCodes.Status401Unauthorized)
            .Produces<Response>();
        }
    }
}
