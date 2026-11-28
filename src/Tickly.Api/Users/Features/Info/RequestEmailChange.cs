using FluentValidation;
using Microsoft.AspNetCore.Mvc;
using Microsoft.Extensions.Options;
using Tickly.Api.Common.Email;
using Tickly.Api.Users.DomainEvents;

namespace Tickly.Api.Users.Features.Info;

public static class RequestEmailChange
{
    public sealed record Request(string NewEmail);

    internal sealed record Command(Guid UserId, string NewEmail) : ICommand;

    internal sealed class Validator : FailFastValidator<Command>
    {
        public Validator()
        {
            RuleFor(x => x.NewEmail).EmailAddress();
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
                u => u.Id == command.UserId,
                cancellationToken);

            if (user is null)
            {
                return UserErrors.NotFound(command.UserId);
            }

            if (!user.EmailVerified)
            {
                return UserErrors.EmailNotVerified;
            }

            if (user.Email == command.NewEmail)
            {
                return UserErrors.SameEmail;
            }

            var result = user.RequestEmailChange(command.NewEmail);

            if (result.IsSuccess)
                await dbContext.SaveChangesAsync(cancellationToken);

            return result;
        }
    }

    internal sealed class UserEmailChangeRequestedDomainEventHandler(
       IDateTimeProvider dateTimeProvider,
       IOptions<IdentitySettings> identitySettingsOptions,
       LinkFactory linkFactory,
       IEmailSender emailSender,
       ApplicationDbContext dbContext)
       : IDomainEventHandler<UserEmailChangeRequestedDomainEvent>
    {
        private readonly IdentitySettings _identitySettings = identitySettingsOptions.Value;

        public async Task Handle(
            UserEmailChangeRequestedDomainEvent domainEvent,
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
            app.MapPost("users/request-email-change", async (
                [FromBody] Request request,
                IUserContext userContext,
                ISender sender,
                CancellationToken cancellationToken) =>
            {
                var command = new Command(userContext.UserId, request.NewEmail);

                var result = await sender.Send(command, cancellationToken);

                return result.Match(Results.NoContent, CustomResults.Problem);
            })
            .WithTags(Tags.Users)
            .RequireAuthorization(Policies.EmailVerified)
            .RequireRateLimiting(RateLimitingPolicies.Authentication)
            .ProducesProblem(StatusCodes.Status400BadRequest)
            .ProducesProblem(StatusCodes.Status404NotFound)
            .ProducesProblem(StatusCodes.Status409Conflict)
            .Produces(StatusCodes.Status401Unauthorized)
            .Produces(StatusCodes.Status403Forbidden)
            .Produces(StatusCodes.Status204NoContent);
        }
    }
}
