namespace Tickly.Api.Users.Features.Sessions;

public static class RevokeSession
{
    internal sealed record Command(Guid UserId, Guid SessionId, Guid CurrentSessionId) : ICommand;

    internal sealed class Handler(
        ApplicationDbContext dbContext) : ICommandHandler<Command>
    {
        public async Task<Result> Handle(
            Command command,
            CancellationToken cancellationToken)
        {
            if (command.SessionId == command.CurrentSessionId)
            {
                return SessionErrors.CannotRevokeCurrent;
            }

            // Filtering by user as well means someone else's session is reported as not found.
            var deleted = await dbContext.RefreshTokens
                .Where(t => t.Id == command.SessionId && t.UserId == command.UserId)
                .ExecuteDeleteAsync(cancellationToken);

            if (deleted == 0)
            {
                return SessionErrors.NotFound(command.SessionId);
            }

            return Unit.Value;
        }
    }

    public sealed class Endpoint : IEndpoint
    {
        public void MapEndpoint(IEndpointRouteBuilder app)
        {
            app.MapDelete("users/sessions/{sessionId:guid}", async (
                Guid sessionId,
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

                var command = new Command(userContext.UserId, sessionId, currentSessionId.Value);

                var result = await sender.Send(command, cancellationToken);

                return result.Match(Results.NoContent, CustomResults.Problem);
            })
            .WithTags(Tags.Users)
            .RequireAuthorization()
            .ProducesProblem(StatusCodes.Status404NotFound)
            .ProducesProblem(StatusCodes.Status409Conflict)
            .Produces(StatusCodes.Status401Unauthorized)
            .Produces(StatusCodes.Status204NoContent);
        }
    }
}
