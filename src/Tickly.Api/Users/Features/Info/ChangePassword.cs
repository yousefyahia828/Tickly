using FluentValidation;
using Microsoft.AspNetCore.Mvc;
using Tickly.Api.Common.Extensions;

namespace Tickly.Api.Users.Features.Info;

public static class ChangePassword
{
    public sealed record Request(
        string CurrentPassword,
        string NewPassword,
        string ConfirmNewPassword);

    internal sealed record Command(
        Guid UserId,
        string CurrentPassword,
        string NewPassword,
        string ConfirmNewPassword) : ICommand;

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
        public async Task<Result> Handle(Command command, CancellationToken cancellationToken)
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

            return Unit.Value;
        }
    }

    public sealed class Endpoint : IEndpoint
    {
        public void MapEndpoint(IEndpointRouteBuilder app)
        {
            app.MapPut("users/change-password", async (
                [FromBody] Request request,
                IUserContext userContext,
                ISender sender,
                CancellationToken cancellationToken) =>
            {
                var command = new Command(
                    userContext.UserId,
                    request.CurrentPassword,
                    request.NewPassword,
                    request.ConfirmNewPassword);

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