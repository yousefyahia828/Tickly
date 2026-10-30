using Microsoft.AspNetCore.SignalR;
using Tickly.Api.Common.Email;
using Tickly.Api.Realtime;
using Tickly.Api.Users.DomainEvents;

namespace Tickly.Api.Users.Features.Auth;

public static class VerifyEmail
{
    internal sealed record Command(Guid UserId, Guid TokenId) : ICommand;

    internal sealed class Handler(
        ApplicationDbContext dbContext,
        IDateTimeProvider dateTimeProvider) : ICommandHandler<Command>
    {
        public async Task<Result> Handle(
            Command command,
            CancellationToken cancellationToken)
        {
            var token = await dbContext.EmailVerificationTokens
                .Include(x => x.User)
                .FirstOrDefaultAsync(
                    t => t.Id == command.TokenId && t.UserId == command.UserId,
                    cancellationToken);

            if (token?.User is null || token.IsExpired(dateTimeProvider.UtcNow))
            {
                return UserErrors.InvalidEmailVerificationToken;
            }

            if (token.User.EmailVerified)
            {
                dbContext.EmailVerificationTokens.Remove(token);
                await dbContext.SaveChangesAsync(cancellationToken);

                return UserErrors.EmailAlreadyVerified;
            }

            var user = token.User;

            user.VerifyEmail();

            dbContext.EmailVerificationTokens.Remove(token);
            await dbContext.SaveChangesAsync(cancellationToken);

            return Unit.Value;
        }
    }

    internal sealed class UserEmailVerifiedNotificationDomainEventHandler(
        IEmailSender emailSender)
        : IDomainEventHandler<UserEmailVerifiedDomainEvent>
    {
        public async Task Handle(
            UserEmailVerifiedDomainEvent domainEvent,
            CancellationToken cancellationToken)
        {
            await emailSender.SendAsync(
                recipient: domainEvent.Email,
                subject: $"Welcome to Tickly, {domainEvent.FirstName}!",
                body: $"Hi {domainEvent.FirstName},\n\n" +
                      "Your email has been verified and your account is now active. " +
                      "You're all set to create your first to-do and start getting things done.\n\n" +
                      "Welcome aboard,\n" +
                      "The Tickly Team",
                cancellationToken);
        }
    }

    internal sealed class UserEmailVerifiedRealTimeDomainEventHandler(
        IHubContext<EmailNotificationsHub> hubContext)
        : IDomainEventHandler<UserEmailVerifiedDomainEvent>
    {
        private const string Message = "email-verified";

        public async Task Handle(
            UserEmailVerifiedDomainEvent domainEvent,
            CancellationToken cancellationToken)
        {
            await hubContext.Clients.User(domainEvent.UserId.ToString())
                .SendAsync(Message, cancellationToken);
        }
    }

    public sealed class Endpoint : IEndpoint
    {
        public const string RouteName = nameof(VerifyEmail);

        public void MapEndpoint(IEndpointRouteBuilder app)
        {
            app.MapGet("auth/verify-email/{userId:guid}/{tokenId:guid}", async (
                Guid userId,
                Guid tokenId,
                ISender sender,
                CancellationToken cancellationToken) =>
            {
                var command = new Command(userId, tokenId);

                var result = await sender.Send(command, cancellationToken);

                // TODO: If you have a frontend page for invalid tokens
                // OnSuccess -> Redirect to login page 
                // OnFailure -> Redirect to invalid token page

                return result.Match(Results.NoContent, CustomResults.Problem);
            })
            .WithName(RouteName)
            .WithTags(Tags.Auth)
            .ProducesProblem(StatusCodes.Status401Unauthorized)
            .ProducesProblem(StatusCodes.Status409Conflict)
            .Produces(StatusCodes.Status204NoContent);
        }
    }
}
