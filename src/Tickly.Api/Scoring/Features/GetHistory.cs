using Microsoft.AspNetCore.Mvc;

namespace Tickly.Api.Scoring.Features;

public static class GetHistory
{
    public sealed record Item(
        Guid Id,
        string Type,
        string Description,
        int Points,
        DateTime CreatedOnUtc,
        string? TodoTitle);

    public sealed record Response(IReadOnlyList<Item> Items, Guid? NextCursor);

    internal sealed record Query(
        Guid UserId,
        Guid? Cursor,
        int? Limit) : IQuery<Response>;

    internal sealed class Handler(
        ApplicationDbContext dbContext) : IQueryHandler<Query, Response>
    {
        public async Task<Result<Response>> Handle(
            Query query,
            CancellationToken cancellationToken)
        {
            var pageSize = Math.Clamp(query.Limit ?? 10, 1, 50);

            var historyQuery = dbContext.ScoreEvents
                .AsNoTracking()
                .Where(e => e.UserId == query.UserId && e.HiddenOnUtc == null);

            if (query.Cursor is { } cursor)
            {
                historyQuery = historyQuery.Where(e => e.Id < cursor);
            }

            var items = await historyQuery
                .OrderByDescending(e => e.Id)
                .Take(pageSize + 1)
                .LeftJoin(
                    dbContext.TodoItems.AsNoTracking(),
                    e => e.TodoItemId,
                    t => t.Id,
                    (e, t) => new Item(
                        e.Id,
                        e.Type,
                        e.Description,
                        e.Points,
                        e.CreatedOnUtc,
                        t!.Title))
                .ToListAsync(cancellationToken);

            var hasMore = items.Count > pageSize;
            if (hasMore)
            {
                items.RemoveAt(items.Count - 1);
            }

            return new Response(items, hasMore ? items[^1].Id : null);
        }
    }

    public sealed class Endpoint : IEndpoint
    {
        public void MapEndpoint(IEndpointRouteBuilder app)
        {
            app.MapGet("progress/history", async (
                [FromQuery] Guid? cursor,
                [FromQuery] int? limit,
                IUserContext userContext,
                ISender sender,
                CancellationToken cancellationToken) =>
            {
                var query = new Query(userContext.UserId, cursor, limit);

                var result = await sender.Send(query, cancellationToken);

                return result.Value;
            })
            .WithTags(Tags.Progress)
            .RequireAuthorization(Policies.EmailVerified)
            .Produces<Response>();
        }
    }
}
