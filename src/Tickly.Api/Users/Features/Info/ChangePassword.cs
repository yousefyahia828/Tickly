using FluentValidation;
using Microsoft.AspNetCore.Mvc;
using Microsoft.Extensions.Options;
using Tickly.Api.Common.Extensions;

namespace Tickly.Api.Users.Features.Info;

public static class ChangePassword
{
    public sealed record Request(
        string CurrentPassword,
        string NewPassword,
        string ConfirmNewPassword,
        bool RevokeOtherSessions = false);

    public sealed record Response(string? NewRefreshToken, DateTime? Expiration);

    internal sealed record Command(
        Guid UserId,
        string CurrentPassword,
        string NewPassword,
        string ConfirmNewPassword,
        bool RevokeOtherSessions = false) : ICommand<Response>;

    internal sealed class Validator : FailFastValidator<Command>
    {
        public Validator()
        {
            RuleFor(x => x.CurrentPassword).Password().DependentRules(() =>
            {
                RuleFor(x => x.NewPassword).Password().DependentRules(() =>
                {
                    RuleFor(x => x.ConfirmNewPassword)
                        .NotEmpty().WithMessage("Confirm Password is required")
                        .Equal(x => x.NewPassword).WithMessage("Passwords do not match");
                });
            });
        }
    }

    internal sealed class Handler(
        ApplicationDbContext dbContext,
        IPasswordHasher passwordHasher,
        ITokenProvider tokenProvider,
        IDateTimeProvider dateTimeProvider,
        IOptions<RefreshTokenSettings> refreshOptions)
        : ICommandHandler<Command, Response>
    {
        private readonly RefreshTokenSettings _refreshSettings = refreshOptions.Value;

        public async Task<Result<Response>> Handle(
            Command command,
            CancellationToken cancellationToken)
        {
            var user = await dbContext.Users.FirstOrDefaultAsync(
                u => u.Id == command.UserId,
                cancellationToken);

            if (user is null)
            {
                return UserErrors.NotFound(command.UserId);
            }

            if (!passwordHasher.Verify(command.CurrentPassword, user.PasswordHash))
            {
                return UserErrors.InvalidPassword;
            }

            if (passwordHasher.Verify(command.NewPassword, user.PasswordHash))
            {
                return UserErrors.SamePassword;
            }

            user.ChangePassword(passwordHasher.Hash(command.NewPassword));

            string? refreshToken = null;
            DateTime? expiration = null;

            if (command.RevokeOtherSessions)
            {
                await dbContext.RefreshTokens
                    .Where(t => t.UserId == command.UserId)
                    .ExecuteDeleteAsync(cancellationToken);

                refreshToken = tokenProvider.GenerateRefreshToken();

                var utcNow = dateTimeProvider.UtcNow;
                expiration = utcNow.AddDays(_refreshSettings.ExpirationInDays);

                var refreshTokenEntity = new RefreshToken
                {
                    Id = Guid.CreateVersion7(),
                    UserId = command.UserId,
                    Token = refreshToken,
                    CreatedOnUtc = utcNow,
                    ExpiresOnUtc = expiration.Value
                };

                await dbContext.RefreshTokens.AddAsync(refreshTokenEntity, cancellationToken);
            }

            await dbContext.SaveChangesAsync(cancellationToken);

            return new Response(refreshToken, expiration);
        }
    }

    public sealed class Endpoint : IEndpoint
    {
        public void MapEndpoint(IEndpointRouteBuilder app)
        {
            app.MapPut("users/change-password", async (
                [FromBody] Request request,
                HttpContext httpContext,
                IUserContext userContext,
                ISender sender,
                CancellationToken cancellationToken) =>
            {
                var command = request.ToCommand(userContext.UserId);

                var result = await sender.Send(command, cancellationToken);

                if (result.IsSuccess && command.RevokeOtherSessions)
                {
                    CookieHelpers.SetRefreshCookie(
                        httpContext,
                        result.Value.NewRefreshToken!,
                        result.Value.Expiration!.Value);
                }

                return result.Match(Results.NoContent, CustomResults.Problem);
            })
            .WithTags(Tags.Users)
            .RequireAuthorization()
            .ProducesProblem(StatusCodes.Status400BadRequest)
            .ProducesProblem(StatusCodes.Status404NotFound)
            .ProducesProblem(StatusCodes.Status409Conflict)
            .Produces(StatusCodes.Status401Unauthorized)
            .Produces(StatusCodes.Status204NoContent);
        }
    }
}