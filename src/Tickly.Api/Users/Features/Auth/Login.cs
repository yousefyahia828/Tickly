using Microsoft.AspNetCore.Mvc;
using Microsoft.Extensions.Options;
using Npgsql;

namespace Tickly.Api.Users.Features.Auth;

public static class Login
{
    public sealed record Request(string Email, string Password);
    public sealed record Command(
        string Email,
        string Password) : ICommand<AccessTokensResponse>;

    public sealed record AccessTokensResponse(
        string AccessToken,
        string RefreshToken,
        Guid DeviceId,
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
            var deviceId = clientInfo.DeviceId ?? Guid.NewGuid();

            var accessToken = tokenProvider.Create(user, sessionId);
            var refreshToken = tokenProvider.GenerateRefreshToken();

            var utcNow = dateTimeProvider.UtcNow;
            var refreshTokenEntity = new RefreshToken
            {
                Id = sessionId,
                UserId = user.Id,
                DeviceId = deviceId,
                Token = refreshToken,
                CreatedOnUtc = utcNow,
                ExpiresOnUtc = utcNow.AddDays(_refreshTokenSettings.ExpirationInDays),
                DeviceName = clientInfo.DeviceName,
                LastUsedOnUtc = utcNow
            };

            for (var attempt = 0; attempt < 2; attempt++)
            {
                await using var tx = await dbContext.Database.BeginTransactionAsync(cancellationToken);
                try
                {
                    await dbContext.RefreshTokens
                        .Where(t => t.UserId == user.Id && t.DeviceId == deviceId)
                        .ExecuteDeleteAsync(cancellationToken);

                    dbContext.RefreshTokens.Add(refreshTokenEntity);
                    await dbContext.SaveChangesAsync(cancellationToken);
                    await tx.CommitAsync(cancellationToken);
                    break;
                }
                catch (DbUpdateException ex)
                    when (attempt == 0 &&
                          ex.InnerException is PostgresException { SqlState: PostgresErrorCodes.UniqueViolation })
                {
                    dbContext.ChangeTracker.Clear();
                }
            }

            return new AccessTokensResponse(
                accessToken,
                refreshToken,
                deviceId,
                refreshTokenEntity.ExpiresOnUtc);
        }
    }

    public sealed class Endpoint : IEndpoint
    {
        public void MapEndpoint(IEndpointRouteBuilder app)
        {
            app.MapPost("auth/login", async (
                [FromBody] Request request,
                ISender sender,
                HttpContext httpContext,
                CancellationToken cancellationToken) =>
            {
                var command = new Command(
                    request.Email,
                    request.Password);

                var result = await sender.Send(command, cancellationToken);

                if (result.IsSuccess)
                {
                    CookieHelpers.SetRefreshCookie(
                        httpContext,
                        result.Value.RefreshToken,
                        result.Value.RefreshTokenExpiration);

                    CookieHelpers.SetDeviceIdCookie(
                        httpContext,
                        result.Value.DeviceId.ToString());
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
