namespace Tickly.Api.Users.Features.Sessions;

public static class RevokeOtherSessions
{
    public sealed record Response(int Count);

    internal sealed record Command(Guid UserId, Guid CurrentSessionId) : ICommand<Response>;

    internal sealed class Handler(
        ApplicationDbContext dbContext,
        IDateTimeProvider dateTimeProvider) : ICommandHandler<Command, Response>
    {
        public async Task<Result<Response>> Handle(
            Command command,
            CancellationToken cancellationToken)
        {
            var utcNow = dateTimeProvider.UtcNow;

            // Only sessions that are still active are signed out (and counted); expired ones are cleaned up by a job.
            var count = await dbContext.RefreshTokens
                .Where(t => t.UserId == command.UserId
                    && t.Id != command.CurrentSessionId
                    && t.ExpiresOnUtc > utcNow)
                .ExecuteDeleteAsync(cancellationToken);

            return Result.Success(new Response(count));
        }
    }

    public sealed class Endpoint : IEndpoint
    {
        public void MapEndpoint(IEndpointRouteBuilder app)
        {
            app.MapPost("users/sessions/revoke-others", async (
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

                var command = new Command(userContext.UserId, currentSessionId.Value);

                var result = await sender.Send(command, cancellationToken);

                return result.Match(Results.Ok, CustomResults.Problem);
            })
            .WithTags(Tags.Users)
            .RequireAuthorization()
            .Produces(StatusCodes.Status401Unauthorized)
            .Produces<Response>();
        }
    }
}
