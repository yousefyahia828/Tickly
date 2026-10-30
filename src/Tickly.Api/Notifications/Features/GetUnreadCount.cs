namespace Tickly.Api.Notifications.Features;

public static class GetUnreadCount
{
    internal sealed record Response(int UnreadNotificationsCount);
    internal sealed record Query(Guid UserId) : IQuery<Response>;

    internal sealed class Handler(
        ApplicationDbContext dbContext) : IQueryHandler<Query, Response>
    {
        public async Task<Result<Response>> Handle(
            Query query,
            CancellationToken cancellationToken)
        {
            return new Response(await dbContext.Notifications.AsNoTracking()
                .Where(n => n.UserId == query.UserId && n.ReadOnUtc == null)
                .CountAsync(cancellationToken));
        }
    }

    public sealed class Endpoint : IEndpoint
    {
        public void MapEndpoint(IEndpointRouteBuilder app)
        {
            app.MapGet("notifications/unread-count", async (
                IUserContext userContext,
                ISender sender,
                CancellationToken cancellationToken) =>
            {
                var query = new Query(userContext.UserId);

                var result = await sender.Send(query, cancellationToken);

                return result.Match(Results.Ok, CustomResults.Problem);
            })
            .WithTags(Tags.Notifications)
            .RequireAuthorization()
            .Produces(StatusCodes.Status401Unauthorized)
            .Produces(StatusCodes.Status429TooManyRequests)
            .Produces<Response>();
        }
    }
}
