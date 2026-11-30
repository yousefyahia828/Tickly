using FluentValidation;
using Microsoft.AspNetCore.Mvc;
using Tickly.Api.Common.Email;
using Tickly.Api.Users.DomainEvents;

namespace Tickly.Api.Users.Features.Info;

public static class DeleteAccount
{
    public sealed record Request(string Password);

    internal sealed record Command(Guid UserId, string Password) : ICommand;

    internal sealed class Validator : FailFastValidator<Command>
    {
        public Validator()
        {
            RuleFor(x => x.Password)
                .NotEmpty().WithMessage("Passowrd is required");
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

            if (!passwordHasher.Verify(command.Password, user.PasswordHash))
            {
                return UserErrors.InvalidPassword;
            }

            user.Raise(new UserAccountDeletedDomainEvent(user.Email));

            // Delete All related data via cascaded FKs
            dbContext.Remove(user);

            await dbContext.SaveChangesAsync(cancellationToken);

            return Unit.Value;
        }
    }

    internal sealed class UserAccountDeletedDomainEventHandler(
        IEmailSender emailSender)
        : IDomainEventHandler<UserAccountDeletedDomainEvent>
    {
        public async Task Handle(
            UserAccountDeletedDomainEvent domainEvent,
            CancellationToken cancellationToken)
        {
            var emailBody = $"""
                     <p>Your account has been deleted.</p>
                     <p>If you did not request this deletion, this email was sent in error.</p>
                     <p style="color:#6b7280;font-size:12px">This action cannot be undone.</p>
                     """;

            await emailSender.SendAsync(
                domainEvent.Email,
                "Your account has been deleted",
                emailBody,
                cancellationToken);
        }
    }

    public sealed class Endpoint : IEndpoint
    {
        public void MapEndpoint(IEndpointRouteBuilder app)
        {
            app.MapPost("users/delete-account", async (
                [FromBody] Request request,
                IUserContext userContext,
                ISender sender,
                CancellationToken cancellationToken) =>
            {
                var command = new Command(userContext.UserId, request.Password);

                var result = await sender.Send(command, cancellationToken);

                return result.Match(Results.NoContent, CustomResults.Problem);
            })
            .WithTags(Tags.Users)
            .RequireAuthorization()
            .RequireRateLimiting(RateLimitingPolicies.Authentication)
            .ProducesProblem(StatusCodes.Status400BadRequest)
            .ProducesProblem(StatusCodes.Status403Forbidden)
            .Produces(StatusCodes.Status204NoContent);
        }
    }
}
