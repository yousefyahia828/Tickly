using Microsoft.AspNetCore.Mvc;
using Microsoft.Extensions.Options;
using Npgsql;
using Tickly.Api.Common.Email;
using Tickly.Api.Common.Extensions;
using Tickly.Api.Database.Configurations;
using Tickly.Api.Users.DomainEvents;

namespace Tickly.Api.Users.Features.Auth;

public static class Register
{
    public sealed record Command(
        string FirstName,
        string LastName,
        string Email,
        string Password) : ICommand<Guid>;

    internal sealed class Validator : FailFastValidator<Command>
    {
        public Validator()
        {
            RuleFor(x => x.FirstName).FirstName();
            RuleFor(x => x.LastName).LastName();
            RuleFor(x => x.Email).StrictEmailAddress();
            RuleFor(x => x.Password).Password();
        }
    }

    internal sealed class Handler(
        ApplicationDbContext dbContext,
        IPasswordHasher passwordHasher) : ICommandHandler<Command, Guid>
    {
        public async Task<Result<Guid>> Handle(
            Command command,
            CancellationToken cancellationToken)
        {
            if (await dbContext.Users.AnyAsync(
                u => u.Email == command.Email, cancellationToken))
            {
                return UserErrors.EmailNotUnique;
            }

            var user = User.Create(
                command.FirstName,
                command.LastName,
                command.Email,
                passwordHasher.Hash(command.Password));

            try
            {
                await dbContext.Users.AddAsync(user, cancellationToken);
                await dbContext.SaveChangesAsync(cancellationToken);
            }
            catch (DbUpdateException ex) when (IsEmailUniqueViolation(ex))
            {
                return UserErrors.EmailNotUnique;
            }

            return user.Id;
        }

        private static bool IsEmailUniqueViolation(DbUpdateException ex) =>
            ex.InnerException is PostgresException
            {
                SqlState: PostgresErrorCodes.UniqueViolation,
                ConstraintName: UserConfiguration.UseEmailIndexName
            };
    }

    internal sealed class UserRegisteredDomainEventHandler(
        IDateTimeProvider dateTimeProvider,
        IOptions<IdentitySettings> identitySettingsOptions,
        LinkFactory linkFactory,
        IEmailSender emailSender,
        ApplicationDbContext dbContext)
        : IDomainEventHandler<UserRegisteredDomainEvent>
    {
        private readonly IdentitySettings _identitySettings = identitySettingsOptions.Value;

        public async Task Handle(
            UserRegisteredDomainEvent domainEvent,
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
            app.MapPost("auth/register", async (
                [FromBody] Command command,
                ICommandSender sender,
                CancellationToken cancellationToken) =>
            {
                var result = await sender.Send(command, cancellationToken);

                return result.Match(Results.Ok, CustomResults.Problem);
            })
            .WithTags(Tags.Auth)
            .RequireRateLimiting(RateLimitingPolicies.Authentication)
            .ProducesProblem(StatusCodes.Status400BadRequest)
            .ProducesProblem(StatusCodes.Status409Conflict)
            .Produces(StatusCodes.Status429TooManyRequests)
            .Produces<Guid>();
        }
    }
}
