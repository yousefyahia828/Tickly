namespace Tickly.Api.Todos.Features;

public static class GetById
{
    public sealed record Response(
        Guid Id,
        string Title,
        string? Description,
        string Priority,
        string Status,
        DateTime CreatedOnUtc,
        DateTime DueOnUtc,
        bool IsCompleted,
        DateTime? CompletedOnUtc,
        bool IsScored);

    public sealed record Query(Guid UserId, Guid TodoItemId) : IQuery<Response>;

    internal sealed class Handler(
        ApplicationDbContext dbContext,
        IDateTimeProvider dateTimeProvider) : IQueryHandler<Query, Response>
    {
        public async Task<Result<Response>> Handle(
            Query query,
            CancellationToken cancellationToken)
        {
            var now = dateTimeProvider.UtcNow;

            var todoItem = await dbContext.TodoItems
                .AsNoTracking()
                .Where(t => t.Id == query.TodoItemId && t.UserId == query.UserId)
                .Select(t => new Response(
                    t.Id,
                    t.Title,
                    t.Description,
                    t.Priority.ToString(),
                    t.IsCompleted ? nameof(TodoStatus.Completed)
                        : t.DueOnUtc <= now ? nameof(TodoStatus.Overdue)
                        : t.ReminderOnUtc <= now ? nameof(TodoStatus.DueSoon)
                        : nameof(TodoStatus.Pending),
                    t.CreatedOnUtc,
                    t.DueOnUtc,
                    t.IsCompleted,
                    t.CompletedOnUtc,
                    t.IsScored))
                .FirstOrDefaultAsync(cancellationToken);

            return todoItem is null ?
                TodoItemErrors.NotFound(query.TodoItemId)
                : todoItem;
        }
    }

    public sealed class Endpoint : IEndpoint
    {
        public const string RouteName = nameof(GetById);

        public void MapEndpoint(IEndpointRouteBuilder app)
        {
            app.MapGet("todos/{id:guid}", async (
                Guid id,
                IUserContext userContext,
                ISender sender,
                CancellationToken cancellationToken) =>
            {
                var query = new Query(userContext.UserId, id);

                var result = await sender.Send(query, cancellationToken);

                return result.Match(Results.Ok, CustomResults.Problem);
            })
            .WithTags(Tags.Todos)
            .WithName(RouteName)
            .RequireAuthorization(Policies.EmailVerified)
            .ProducesProblem(StatusCodes.Status404NotFound)
            .Produces<Response>(StatusCodes.Status200OK);
        }
    }
}
