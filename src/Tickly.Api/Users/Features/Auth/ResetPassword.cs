using FluentValidation;
using Microsoft.AspNetCore.Mvc;
using Tickly.Api.Common.Extensions;

namespace Tickly.Api.Users.Features.Auth;

public static class ResetPassword
{
    public sealed record Request(string Password, string ConfirmPassword);

    internal sealed record Command(
        Guid UserId,
        Guid TokenId,
        string Password,
        string ConfirmPassword) : ICommand;

    internal sealed class Validator : FailFastValidator<Command>
    {
        public Validator()
        {
            RuleFor(x => x.Password).Password().DependentRules(() =>
            {
                RuleFor(x => x.ConfirmPassword)
                    .NotEmpty().WithMessage("Confirm Password is required")
                    .Equal(x => x.Password).WithMessage("Passwords do not match");
            });
        }
    }

    internal sealed class Handler(
        ApplicationDbContext dbContext,
        IDateTimeProvider dateTimeProvider,
        IPasswordHasher passwordHasher) : ICommandHandler<Command>
    {
        public async Task<Result> Handle(Command command, CancellationToken cancellationToken)
        {
            var token = await dbContext.PasswordResetTokens
                .Include(t => t.User)
                .FirstOrDefaultAsync(
                    t => t.Id == command.TokenId && t.UserId == command.UserId,
                    cancellationToken);

            if (token?.User is null || token.IsExpired(dateTimeProvider.UtcNow))
            {
                return UserErrors.InvalidPasswordResetToken;
            }

            if (passwordHasher.Verify(command.Password, token.User.PasswordHash))
            {
                return UserErrors.SamePassword;
            }

            token.User.PasswordHash = passwordHasher.Hash(command.Password);

            dbContext.PasswordResetTokens.Remove(token);
            await dbContext.SaveChangesAsync(cancellationToken);

            return Unit.Value;
        }
    }

    public sealed class Endpoint : IEndpoint
    {
        public const string RouteName = nameof(ResetPassword);

        public void MapEndpoint(IEndpointRouteBuilder app)
        {
            app.MapPost("auth/reset-password/{userId:guid}/{tokenId:guid}", async (
                Guid userId,
                Guid tokenId,
                [FromBody] Request request,
                ISender sender,
                CancellationToken cancellationToken) =>
            {
                var command = new Command(userId, tokenId, request.Password, request.Password);

                var result = await sender.Send(command, cancellationToken);

                // TODO: You could redirect to login page on success
                // Or redirect to invalid token page on failure

                return result.Match(Results.NoContent, CustomResults.Problem);
            })
            .WithName(RouteName)
            .WithTags(Tags.Auth)
            .ProducesProblem(StatusCodes.Status400BadRequest)
            .ProducesProblem(StatusCodes.Status409Conflict)
            .Produces(StatusCodes.Status204NoContent);
        }
    }
}