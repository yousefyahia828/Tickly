using Microsoft.AspNetCore.Mvc;
using Microsoft.Extensions.Options;

namespace Tickly.Api.Users.Features.Auth;

public static class Login
{
    public sealed record Command(string Email, string Password) : ICommand<AccessTokensResponse>;

    public sealed record AccessTokensResponse(
        string AccessToken,
        string RefreshToken,
        DateTime RefreshTokenExpiration);

    public sealed record Response(string AccessToken);

    internal sealed class Handler(
        ApplicationDbContext dbContext,
        IPasswordHasher passwordHasher,
        ITokenProvider tokenProvider,
        IDateTimeProvider dateTimeProvider,
        IOptions<RefreshTokenSettings> options,
        IClientInfo clientInfo)
        : ICommandHandler<Command, AccessTokensResponse>
    {
        private readonly RefreshTokenSettings _refreshTokenSettings = options.Value;

        public async Task<Result<AccessTokensResponse>> Handle(
            Command command,
            CancellationToken cancellationToken)
        {
            var user = await dbContext.Users.AsNoTracking().FirstOrDefaultAsync(
                u => u.Email == command.Email, cancellationToken);

            if (user is null ||
                !passwordHasher.Verify(command.Password, user.PasswordHash))
            {
                return UserErrors.InvalidCredentials;
            }

            var sessionId = Guid.CreateVersion7();
            var accessToken = tokenProvider.Create(user, sessionId);
            var refreshToken = tokenProvider.GenerateRefreshToken();

            var utcNow = dateTimeProvider.UtcNow;
            var refreshTokenEntity = new RefreshToken
            {
                Id = sessionId,
                UserId = user.Id,
                Token = refreshToken,
                CreatedOnUtc = utcNow,
                ExpiresOnUtc = utcNow.AddDays(_refreshTokenSettings.ExpirationInDays),
                DeviceName = clientInfo.DeviceName,
                IpAddress = clientInfo.IpAddress,
                LastUsedOnUtc = utcNow
            };

            await dbContext.RefreshTokens.AddAsync(refreshTokenEntity, cancellationToken);
            await dbContext.SaveChangesAsync(cancellationToken);

            return new AccessTokensResponse(
                accessToken,
                refreshToken,
                refreshTokenEntity.ExpiresOnUtc);
        }
    }

    public sealed class Endpoint : IEndpoint
    {
        public void MapEndpoint(IEndpointRouteBuilder app)
        {
            app.MapPost("auth/login", async (
                [FromBody] Command command,
                ISender sender,
                HttpContext httpContext,
                CancellationToken cancellationToken) =>
            {
                var result = await sender.Send(command, cancellationToken);

                if (result.IsSuccess)
                {
                    CookieHelpers.SetRefreshCookie(
                        httpContext,
                        result.Value.RefreshToken,
                        result.Value.RefreshTokenExpiration);
                }

                return result.Map(r => r.AccessToken).Match(
                    accessToken => Results.Ok(new Response(accessToken)),
                    CustomResults.Problem);
            })
            .WithTags(Tags.Auth)
            .RequireRateLimiting(RateLimitingPolicies.Authentication)
            .Produces(StatusCodes.Status429TooManyRequests)
            .ProducesProblem(StatusCodes.Status401Unauthorized)
            .Produces<Response>();
        }
    }
}
