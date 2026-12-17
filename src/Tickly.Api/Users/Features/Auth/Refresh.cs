using Microsoft.AspNetCore.Mvc;
using Microsoft.Extensions.Options;

namespace Tickly.Api.Users.Features.Auth;

public static class Refresh
{
    internal sealed record Command(string RefreshToken) : ICommand<AccessTokensResponse>;

    public sealed record AccessTokensResponse(
        string AccessToken,
        string RefreshToken,
        Guid? DeviceId,
        DateTime RefreshTokenExpiration);
    public sealed record Response(string AccessToken);

    internal sealed class Handler(
        ApplicationDbContext dbContext,
        IDateTimeProvider dateTimeProvider,
        ITokenProvider tokenProvider,
        IOptions<RefreshTokenSettings> refreshTokenOptions,
        IClientInfo clientInfo)
        : ICommandHandler<Command, AccessTokensResponse>
    {
        private readonly RefreshTokenSettings _refreshTokenOptions = refreshTokenOptions.Value;

        public async Task<Result<AccessTokensResponse>> Handle(
            Command command,
            CancellationToken cancellationToken)
        {
            var utcNow = dateTimeProvider.UtcNow;

            var refreshToken = await dbContext.RefreshTokens
                .Include(t => t.User)
                .FirstOrDefaultAsync(t => t.Token == command.RefreshToken, cancellationToken);

            if (refreshToken?.User is null || refreshToken.IsExpired(utcNow))
            {
                return UserErrors.InvalidRefreshToken;
            }

            var newAccessToken = tokenProvider.Create(refreshToken.User, refreshToken.Id);
            var newRefreshToken = tokenProvider.GenerateRefreshToken();

            refreshToken.Token = newRefreshToken;
            refreshToken.ExpiresOnUtc = utcNow.AddDays(_refreshTokenOptions.ExpirationInDays);
            refreshToken.LastUsedOnUtc = utcNow;

            if (!string.IsNullOrWhiteSpace(clientInfo.DeviceName))
                refreshToken.DeviceName = clientInfo.DeviceName;

            await dbContext.SaveChangesAsync(cancellationToken);

            return new AccessTokensResponse(
                newAccessToken,
                newRefreshToken,
                refreshToken.DeviceId,
                refreshToken.ExpiresOnUtc);
        }
    }

    public sealed class Endpoint : IEndpoint
    {
        public void MapEndpoint(IEndpointRouteBuilder app)
        {
            app.MapPost("auth/refresh", async (
                HttpContext httpContext,
                ISender sender,
                CancellationToken cancellationToken) =>
            {
                var refreshToken = CookieHelpers.GetRefreshCookie(httpContext);

                if (string.IsNullOrWhiteSpace(refreshToken))
                {
                    return Results.Problem(new ProblemDetails
                    {
                        Type = "https://datatracker.ietf.org/doc/html/rfc7235#section-3.1",
                        Title = "Authentication is required to access this resource",
                        Status = StatusCodes.Status401Unauthorized,
                        Detail = $"Missing refresh token cookie: '{CookieHelpers.RefreshTokenCookieName}'."
                    });
                }

                var result = await sender.Send(new Command(refreshToken), cancellationToken);

                if (result.IsSuccess)
                {
                    CookieHelpers.SetRefreshCookie(
                        httpContext,
                        result.Value.RefreshToken,
                        result.Value.RefreshTokenExpiration);

                    if (result.Value.DeviceId is { } deviceId)
                    {
                        CookieHelpers.SetDeviceIdCookie(httpContext, deviceId.ToString());
                    }
                }

                return result.Map(r => r.AccessToken).Match(
                    accessToken => Results.Ok(new Response(accessToken)),
                    CustomResults.Problem);
            })
            .WithTags(Tags.Auth)
            .RequireRateLimiting(RateLimitingPolicies.Authentication)
            .Produces(StatusCodes.Status401Unauthorized)
            .Produces(StatusCodes.Status429TooManyRequests)
            .Produces<Response>();
        }
    }
}
