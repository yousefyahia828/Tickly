namespace Tickly.Api.Users.Features.Sessions;

public static class GetSessions
{
    public sealed record Response(
        Guid Id,
        string DeviceName,
        string? IpAddress,
        DateTime CreatedOnUtc,
        DateTime LastUsedOnUtc,
        bool IsCurrent);

    internal sealed record Query(Guid UserId, Guid CurrentSessionId) : IQuery<List<Response>>;

    internal sealed class Handler(
        ApplicationDbContext dbContext,
        IDateTimeProvider dateTimeProvider) : IQueryHandler<Query, List<Response>>
    {
        private const int MaxSessions = 50;

        public async Task<Result<List<Response>>> Handle(
            Query query,
            CancellationToken cancellationToken)
        {
            var utcNow = dateTimeProvider.UtcNow;

            var sessions = await dbContext.RefreshTokens
                .AsNoTracking()
                .Where(t => t.UserId == query.UserId && t.ExpiresOnUtc > utcNow)
                .OrderByDescending(t => t.LastUsedOnUtc ?? t.CreatedOnUtc)
                .Take(MaxSessions)
                .ToListAsync(cancellationToken);

            // The current session first, then the most recently used (OrderBy is stable).
            var response = sessions
                .Select(t => new Response(
                    t.Id,
                    t.DeviceName ?? DeviceNameParser.UnknownDevice,
                    t.IpAddress,
                    t.CreatedOnUtc,
                    t.LastUsedOnUtc ?? t.CreatedOnUtc,
                    t.Id == query.CurrentSessionId))
                .OrderByDescending(s => s.IsCurrent)
                .ToList();

            return Result.Success(response);
        }
    }

    public sealed class Endpoint : IEndpoint
    {
        public void MapEndpoint(IEndpointRouteBuilder app)
        {
            app.MapGet("users/sessions", async (
                HttpContext httpContext,
                IUserContext userContext,
                ISender sender,
                CancellationToken cancellationToken) =>
            {
                var currentSessionId = httpContext.User.GetSessionId();

                // An access token issued before session ids existed has none: a refresh gives one that does,
                // and the web app retries the request by itself.
                if (currentSessionId is null)
                {
                    return Results.Unauthorized();
                }

                var query = new Query(userContext.UserId, currentSessionId.Value);

                var result = await sender.Send(query, cancellationToken);

                return result.Match(Results.Ok, CustomResults.Problem);
            })
            .WithTags(Tags.Users)
            .RequireAuthorization()
            .Produces(StatusCodes.Status401Unauthorized)
            .Produces<List<Response>>();
        }
    }
}
