using Microsoft.AspNetCore.Mvc;
using Microsoft.Extensions.Options;
using Tickly.Api.Common.Email;
using Tickly.Api.Common.Extensions;
using Tickly.Api.Users.DomainEvents;

namespace Tickly.Api.Users.Features.Auth;

public static class RequestPasswordReset
{
    public sealed record Command(string Email) : ICommand;

    internal sealed class Validator : FailFastValidator<Command>
    {
        public Validator()
        {
            RuleFor(x => x.Email).StrictEmailAddress();
        }
    }

    internal sealed class Handler(
        ApplicationDbContext dbContext) : ICommandHandler<Command>
    {
        public async Task<Result> Handle(
            Command command,
            CancellationToken cancellationToken)
        {
            var user = await dbContext.Users.FirstOrDefaultAsync(
                u => u.Email == command.Email,
                cancellationToken);

            user?.Raise(new UserPasswordResetRequestedDomainEvent(
                user.Id,
                user.FirstName,
                user.Email));

            await dbContext.SaveChangesAsync(cancellationToken);

            return Unit.Value;
        }
    }

    internal sealed class UserPasswordResetRequestedDomainEventHandler(
        IDateTimeProvider dateTimeProvider,
        LinkFactory linkFactory,
        IOptions<IdentitySettings> identitySettingsOptions,
        IEmailSender emailSender,
        ApplicationDbContext dbContext)
        : IDomainEventHandler<UserPasswordResetRequestedDomainEvent>
    {
        private readonly IdentitySettings _identitySettings = identitySettingsOptions.Value;

        public async Task Handle(
            UserPasswordResetRequestedDomainEvent domainEvent,
            CancellationToken cancellationToken)
        {
            var utcNow = dateTimeProvider.UtcNow;
            var token = new PasswordResetToken()
            {
                Id = Guid.CreateVersion7(),
                UserId = domainEvent.UserId,
                CreatedOnUtc = utcNow,
                ExpiresOnUtc = utcNow.AddMinutes(_identitySettings.PasswordResetTokenLifetimeInMinutes)
            };

            var link = linkFactory.CreatePasswordResetLink(token.UserId, token.Id);

            await emailSender.SendAsync(
                domainEvent.Email,
                "Reset Your Password",
                $"<p>Hi {domainEvent.FirstName},</p>" +
                $"<p>You can reset your password by clicking <a href=\"{link}\">here</a>.</p>" +
                $"<p>This link will expire in {_identitySettings.PasswordResetTokenLifetimeInMinutes} minutes.</p>",
                cancellationToken);

            await dbContext.PasswordResetTokens.AddAsync(token, cancellationToken);
            await dbContext.SaveChangesAsync(cancellationToken);
        }
    }

    public sealed class Endpoint : IEndpoint
    {
        public void MapEndpoint(IEndpointRouteBuilder app)
        {
            app.MapPost("auth/forgot-password", async (
                [FromBody] Command command,
                ISender sender,
                CancellationToken cancellationToken) =>
            {
                var result = await sender.Send(command, cancellationToken);

                return result.Match(Results.NoContent, CustomResults.Problem);
            })
            .WithTags(Tags.Auth)
            .RequireRateLimiting(RateLimitingPolicies.Authentication)
            .Produces(StatusCodes.Status204NoContent);
        }
    }
}