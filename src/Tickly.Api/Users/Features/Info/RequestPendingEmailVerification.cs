using Microsoft.Extensions.Options;
using Tickly.Api.Common.Email;
using Tickly.Api.Users.DomainEvents;

namespace Tickly.Api.Users.Features.Info;

public static class RequestPendingEmailVerification
{
    public sealed record Command(Guid UserId) : ICommand;

    internal sealed class Handler(
        ApplicationDbContext dbContext) : ICommandHandler<Command>
    {
        public async Task<Result> Handle(
            Command command,
            CancellationToken cancellationToken)
        {
            var user = await dbContext.Users.FirstOrDefaultAsync(
                u => u.Id == command.UserId, cancellationToken);

            if (user is null)
            {
                return UserErrors.NotFound(command.UserId);
            }

            if (!user.EmailVerified)
            {
                return UserErrors.EmailNotVerified;
            }

            if (string.IsNullOrWhiteSpace(user.PendingEmail))
            {
                return UserErrors.NoPendingEmailFound;
            }

            user.Raise(new UserEmailChangeVerificatoinRequestedDomainEvent(
                user.Id,
                user.PendingEmail));

            await dbContext.SaveChangesAsync(cancellationToken);

            return Unit.Value;
        }
    }

    internal sealed class UserEmailChangeVerificationRequestedDomainEventHandler(
        IDateTimeProvider dateTimeProvider,
        IOptions<IdentitySettings> identitySettingsOptions,
        LinkFactory linkFactory,
        IEmailSender emailSender,
        ApplicationDbContext dbContext)
        : IDomainEventHandler<UserEmailChangeVerificatoinRequestedDomainEvent>
    {
        private readonly IdentitySettings _identitySettings = identitySettingsOptions.Value;

        public async Task Handle(
            UserEmailChangeVerificatoinRequestedDomainEvent domainEvent,
            CancellationToken cancellationToken)
        {
            var utcNow = dateTimeProvider.UtcNow;
            var lifetimeInDays = _identitySettings.EmailChangeTokenLifetimeInDays;

            var token = new EmailVerificationToken
            {
                Id = Guid.CreateVersion7(),
                UserId = domainEvent.UserId,
                CreatedOnUtc = utcNow,
                ExpiresOnUtc = utcNow.AddDays(lifetimeInDays),
                Type = EmailVerificationTokenType.EmailChangeVerification
            };

            var link = linkFactory.CreateEmailChangeActivationLink(token.UserId, token.Id);

            var emailBody = $"""
                         <p>Confirm your new email address by clicking the link below.</p>
                         <p><a href="{link}">Confirm email change</a></p>
                         <p>This link expires in {lifetimeInDays} {(lifetimeInDays == 1 ? "day" : "days")}.</p>
                         <p style="color:#6b7280;font-size:12px">Tip: if this email landed in your Spam folder, mark it as “Not spam” so future messages reach your inbox.</p>
                         """;

            await emailSender.SendAsync(
                domainEvent.PendingEmail,
                "Confirm Email Change",
                emailBody,
                cancellationToken);

            await dbContext.EmailVerificationTokens.AddAsync(token, cancellationToken);
            await dbContext.SaveChangesAsync(cancellationToken);
        }
    }

    public sealed class Endpoint : IEndpoint
    {
        public void MapEndpoint(IEndpointRouteBuilder app)
        {
            app.MapPost("users/request-email-change-verification", async (
                IUserContext userContext,
                ISender sender,
                CancellationToken cancellationToken) =>
            {
                var command = new Command(userContext.UserId);

                var result = await sender.Send(command, cancellationToken);

                return result.Match(Results.NoContent, CustomResults.Problem);
            })
            .WithTags(Tags.Users)
            .RequireAuthorization(Policies.EmailVerified)
            .ProducesProblem(StatusCodes.Status404NotFound)
            .Produces(StatusCodes.Status403Forbidden)
            .Produces(StatusCodes.Status204NoContent);
        }
    }
}
