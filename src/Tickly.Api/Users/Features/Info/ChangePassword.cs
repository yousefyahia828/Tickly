using FluentValidation;
using Microsoft.AspNetCore.Mvc;
using Tickly.Api.Common.Extensions;

namespace Tickly.Api.Users.Features.Info;

public static class ChangePassword
{
    public sealed record Request(
        string CurrentPassword,
        string NewPassword,
        string ConfirmNewPassword,
        bool RevokeOtherSessions = false);

    internal sealed record Command(
        Guid UserId,
        string CurrentPassword,
        string NewPassword,
        string ConfirmNewPassword,
        bool RevokeOtherSessions = false,
        Guid? CurrentSessionId = null) : ICommand;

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
        IPasswordHasher passwordHasher) : ICommandHandler<Command>
    {
        public async Task<Result> Handle(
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

            await dbContext.SaveChangesAsync(cancellationToken);

            if (command.RevokeOtherSessions)
            {
                // The current session stays signed in. Without a session id (the endpoint requires one) nothing
                // matches it, so every session of the user is revoked.
                var currentSessionId = command.CurrentSessionId ?? Guid.Empty;

                await dbContext.RefreshTokens
                    .Where(t => t.UserId == command.UserId && t.Id != currentSessionId)
                    .ExecuteDeleteAsync(cancellationToken);
            }

            return Unit.Value;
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
                var sessionId = httpContext.User.GetSessionId();

                // An access token issued before session ids existed has none: a refresh gives one that does,
                // and the web app retries the request by itself.
                if (request.RevokeOtherSessions && sessionId is null)
                {
                    return Results.Unauthorized();
                }

                var command = request.ToCommand(userContext.UserId, sessionId);

                var result = await sender.Send(command, cancellationToken);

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