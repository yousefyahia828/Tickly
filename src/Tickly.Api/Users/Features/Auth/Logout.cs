using Microsoft.AspNetCore.Mvc;

namespace Tickly.Api.Users.Features.Auth;

public static class Logout
{
    internal sealed record Command(string RefreshToken) : ICommand;
    
    internal sealed class Handler(
        ApplicationDbContext dbContext) : ICommandHandler<Command>
    {
        public async Task<Result> Handle(Command command, CancellationToken cancellationToken)
        {
            await dbContext.RefreshTokens
                .Where(t => t.Token == command.RefreshToken)
                .ExecuteDeleteAsync(cancellationToken);

            return Unit.Value;
        }
    }
    
    public sealed class Endpoint : IEndpoint
    {
        public void MapEndpoint(IEndpointRouteBuilder app)
        {
            app.MapPost("auth/logout", async (
                HttpContext httpContext,
                ISender sender,
                CancellationToken cancellationToken) =>
            {
                var refreshToken = CookieHelpers.GetRefreshCookie(httpContext);
                if (!string.IsNullOrWhiteSpace(refreshToken))
                {
                    await sender.Send(new Command(refreshToken), cancellationToken);
                }

                CookieHelpers.RemoveRefreshCookie(httpContext);
                return Results.NoContent();
            })
            .WithTags(Tags.Auth)
            .RequireRateLimiting(RateLimitingPolicies.Authentication)
            .Produces(StatusCodes.Status429TooManyRequests)
            .Produces(StatusCodes.Status204NoContent);
        }
    }
}