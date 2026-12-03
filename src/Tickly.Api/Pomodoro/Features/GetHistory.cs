using FluentValidation;
using Microsoft.AspNetCore.Mvc;

namespace Tickly.Api.Pomodoro.Features;

public static class GetHistory
{
    public sealed record Response(
        Guid Id,
        Guid TodoItemId,
        string? TodoTitle,
        string Status,
        DateTime StartedOnUtc,
        DateTime? EndedOnUtc,
        int PlannedFocusMinutes);

    internal sealed record Query(
        Guid UserId,
        Guid? TodoItemId,
        int Page,
        int PageSize) : IQuery<PagedResult<Response>>;

    internal sealed class Validator : AbstractValidator<Query>
    {
        public const int MaxPageSize = 100;

        public Validator()
        {
            RuleFor(q => q.Page).GreaterThanOrEqualTo(1);
            RuleFor(q => q.PageSize).InclusiveBetween(1, MaxPageSize);
        }
    }

    internal sealed class Handler(ApplicationDbContext dbContext)
        : IQueryHandler<Query, PagedResult<Response>>
    {
        public async Task<Result<PagedResult<Response>>> Handle(
            Query query,
            CancellationToken cancellationToken)
        {
            var sessions = dbContext.PomodoroSessions
                .AsNoTracking()
                .Where(s => s.UserId == query.UserId);

            if (query.TodoItemId is { } todoItemId)
            {
                sessions = sessions.Where(s => s.TodoItemId == todoItemId);
            }

            var responses = sessions
                .OrderByDescending(s => s.StartedOnUtc)
                .ThenBy(s => s.Id)
                .Select(s => new Response(
                    s.Id,
                    s.TodoItemId,
                    dbContext.TodoItems
                        .Where(t => t.Id == s.TodoItemId)
                        .Select(t => t.Title)
                        .FirstOrDefault(),
                    s.Status.ToString(),
                    s.StartedOnUtc,
                    s.EndedOnUtc,
                    (int)s.FocusDuration.TotalMinutes));

            return await PagedResult<Response>.CreateAsync(
                responses, query.Page, query.PageSize, cancellationToken);
        }
    }

    public sealed class Endpoint : IEndpoint
    {
        public void MapEndpoint(IEndpointRouteBuilder app)
        {
            app.MapGet("pomodoro/sessions", async (
                [FromQuery] Guid? todoItemId,
                [FromQuery] int? page,
                [FromQuery] int? pageSize,
                IUserContext userContext,
                ISender sender,
                CancellationToken cancellationToken) =>
            {
                var query = new Query(
                    userContext.UserId,
                    todoItemId,
                    page ?? 1,
                    pageSize ?? 10);

                var result = await sender.Send(query, cancellationToken);

                return result.Value;
            })
            .WithTags(Tags.Pomodoro)
            .RequireAuthorization(Policies.EmailVerified)
            .ProducesProblem(StatusCodes.Status400BadRequest)
            .Produces(StatusCodes.Status403Forbidden)
            .Produces(StatusCodes.Status401Unauthorized)
            .Produces<PagedResult<Response>>();
        }
    }
}
