using Microsoft.Extensions.Options;
using Tickly.Api.Common.Email;
using Tickly.Api.Users.DomainEvents;

namespace Tickly.Api.Users.Features.Auth;

public static class RequestEmailVerification
{
    internal sealed record Command(Guid UserId) : ICommand;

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

            if (user.EmailVerified)
            {
                return UserErrors.EmailAlreadyVerified;
            }

            user.Raise(new UserEmailVerificationRequestedDomainEvent(
                user.Id, user.FirstName, user.Email));

            await dbContext.SaveChangesAsync(cancellationToken);

            return Unit.Value;
        }
    }

    internal sealed class UserEmailVerificationRequestedDomainEventHandler(
        IDateTimeProvider dateTimeProvider,
        IOptions<IdentitySettings> identitySettingsOptions,
        LinkFactory linkFactory,
        IEmailSender emailSender,
        ApplicationDbContext dbContext)
        : IDomainEventHandler<UserEmailVerificationRequestedDomainEvent>
    {
        private readonly IdentitySettings _identitySettings = identitySettingsOptions.Value;

        public async Task Handle(
            UserEmailVerificationRequestedDomainEvent domainEvent,
            CancellationToken cancellationToken)
        {
            var utcNow = dateTimeProvider.UtcNow;
            var lifetimeInDays = _identitySettings.AccountActivationTokenLifetimeInDays;

            var token = new EmailVerificationToken()
            {
                Id = Guid.CreateVersion7(),
                UserId = domainEvent.UserId,
                CreatedOnUtc = utcNow,
                ExpiresOnUtc = utcNow.AddDays(lifetimeInDays),
                Type = EmailVerificationTokenType.AccountActivation
            };

            var link = linkFactory.CreateEmailActivationLink(token.UserId, token.Id);

            var emailBody = $"""
                     <p>Hi {domainEvent.FirstName},</p>
                     <p>Please verify your email by clicking <a href="{link}">here</a>.</p>
                     <p>This link expires in {lifetimeInDays} {(lifetimeInDays == 1 ? "day" : "days")}.</p>
                     <p style="color:#6b7280;font-size:12px">Tip: if this email landed in your Spam folder, mark it as “Not spam” so future messages reach your inbox.</p>
                     """;

            await emailSender.SendAsync(
                domainEvent.Email,
                "Verify your email address",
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
            app.MapPost("auth/request-email-verification", async (
                IUserContext userContext,
                ISender sender,
                CancellationToken cancellationToken) =>
            {
                var command = new Command(userContext.UserId);

                var result = await sender.Send(command, cancellationToken);

                return result.Match(Results.NoContent, CustomResults.Problem);
            })
            .WithTags(Tags.Auth)
            .RequireAuthorization()
            .RequireRateLimiting(RateLimitingPolicies.Authentication)
            .ProducesProblem(StatusCodes.Status404NotFound)
            .ProducesProblem(StatusCodes.Status409Conflict)
            .Produces(StatusCodes.Status401Unauthorized)
            .Produces(StatusCodes.Status204NoContent);
        }
    }
}
