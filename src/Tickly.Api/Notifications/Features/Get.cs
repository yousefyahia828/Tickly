
using Microsoft.AspNetCore.Mvc;

namespace Tickly.Api.Notifications.Features;

public static class Get
{
    public sealed record Item(
        Guid Id,
        string Type,
        string Title,
        string? Body,
        Guid? SubjectId,
        string? SubjectType,
        DateTime CreatedOnUtc,
        bool IsRead,
        DateTime? ReadOnUtc);

    public sealed record Response(IReadOnlyList<Item> Items, Guid? NextCursor);

    internal sealed record Query(
        Guid UserId,
        Guid? Cursor,
        bool? UnreadOnly,
        int? Limit) : IQuery<Response>;

    internal sealed class Handler(
        ApplicationDbContext dbContext) : IQueryHandler<Query, Response>
    {
        public async Task<Result<Response>> Handle(
            Query query,
            CancellationToken cancellationToken)
        {
            var pageSize = Math.Clamp(query.Limit ?? 20, 1, 50);

            var notificationsQuery = dbContext.Notifications
                .AsNoTracking()
                .Where(n => n.UserId == query.UserId);

            if (query.UnreadOnly == true)
            {
                notificationsQuery = notificationsQuery.Where(n => n.ReadOnUtc == null);
            }

            if (query.Cursor.HasValue)
            {
                notificationsQuery = notificationsQuery.Where(n => n.Id < query.Cursor.Value);
            }

            var items = await notificationsQuery
                .OrderByDescending(n => n.Id)
                .Take(pageSize + 1)
                .Select(n => new Item(
                    n.Id,
                    n.Type,
                    n.Title,
                    n.Body,
                    n.SubjectId,
                    n.SubjectType,
                    n.CreatedOnUtc,
                    n.IsRead,
                    n.ReadOnUtc))
                .ToListAsync(cancellationToken);

            var hasMore = items.Count > pageSize;
            if (hasMore)
            {
                items.RemoveAt(items.Count - 1);
            }

            return new Response(items, hasMore ? items[^1].Id : null);
        }

        public sealed class Endpoint : IEndpoint
        {
            public void MapEndpoint(IEndpointRouteBuilder app)
            {
                app.MapGet("notifications", async (
                    [FromQuery] Guid? cursor,
                    [FromQuery] bool? unreadOnly,
                    [FromQuery] int? limit,
                    IUserContext userContext,
                    ISender sender,
                    CancellationToken cancellationToken) =>
                {
                    var query = new Query(userContext.UserId, cursor, unreadOnly, limit);

                    var result = await sender.Send(query, cancellationToken);

                    return result.Match(Results.Ok, CustomResults.Problem);
                })
                .WithTags(Tags.Notifications)
                .RequireAuthorization()
                .Produces<Response>();
            }
        }
    }
}