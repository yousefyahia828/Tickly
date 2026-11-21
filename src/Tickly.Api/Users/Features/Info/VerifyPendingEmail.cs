using Microsoft.AspNetCore.SignalR;
using Microsoft.AspNetCore.WebUtilities;
using Microsoft.Extensions.Options;
using Npgsql;
using Tickly.Api.Database.Configurations;
using Tickly.Api.Realtime;
using Tickly.Api.Settings;
using Tickly.Api.Users.DomainEvents;

namespace Tickly.Api.Users.Features.Info;

public static class VerifyPendingEmail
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
                .Include(t => t.User)
                .FirstOrDefaultAsync(
                    t => t.Id == command.TokenId && t.UserId == command.UserId &&
                    t.Type == EmailVerificationTokenType.EmailChangeVerification,
                    cancellationToken);

            if (token?.User is null || token.IsExpired(dateTimeProvider.UtcNow))
            {
                return UserErrors.InvalidEmailVerificationToken;
            }

            var result = token.User.ConfirmEmailChangeRequest();
            if (result.IsFailure)
            {
                await DeleteTokenAsync(command.TokenId, cancellationToken);
                return result;
            }

            dbContext.EmailVerificationTokens.Remove(token);

            try
            {
                await dbContext.SaveChangesAsync(cancellationToken);
                return Unit.Value;
            }
            catch (DbUpdateException ex) when (IsEmailUniqueViolation(ex))
            {
                // The failed save leaves the user change and the outbox message tracked.
                // Clear them, or the next save would publish "email changed" for a change that never happened.
                dbContext.ChangeTracker.Clear();

                await DeleteTokenAsync(command.TokenId, cancellationToken);
                return UserErrors.EmailNotUnique;
            }
        }

        private Task<int> DeleteTokenAsync(Guid tokenId, CancellationToken cancellationToken) =>
            dbContext.EmailVerificationTokens
                .Where(t => t.Id == tokenId)
                .ExecuteDeleteAsync(cancellationToken);

        private static bool IsEmailUniqueViolation(DbUpdateException ex) =>
            ex.InnerException is PostgresException
            {
                SqlState: PostgresErrorCodes.UniqueViolation,
                ConstraintName: UserConfiguration.UseEmailIndexName
            };
    }

    internal sealed class UserEmailChangedDomainEventHandler(
        IHubContext<EmailNotificationsHub> hubContext)
        : IDomainEventHandler<UserEmailChangedDomainEvent>
    {
        private const string Message = "pending-email.verified";

        public async Task Handle(
            UserEmailChangedDomainEvent domainEvent,
            CancellationToken cancellationToken)
        {
            await hubContext.Clients.User(domainEvent.UserId.ToString())
                .SendAsync(Message, cancellationToken);
        }
    }

    public sealed class Endpoint : IEndpoint
    {
        public const string RouteName = nameof(VerifyPendingEmail);

        public void MapEndpoint(IEndpointRouteBuilder app)
        {
            app.MapGet("users/verify-email-change/{userId:guid}/{tokenId:guid}", async (
                Guid userId,
                Guid tokenId,
                ISender sender,
                IOptions<AppSettings> appSettings,
                CancellationToken cancellationToken) =>
            {
                var command = new Command(userId, tokenId);

                var result = await sender.Send(command, cancellationToken);

                var frontendUrl = appSettings.Value.FrontendUrl;

                if (result.IsSuccess)
                {
                    return Results.Redirect(frontendUrl);
                }

                var error = result.Errors.First() == UserErrors.InvalidEmailVerificationToken
                    ? "invalid"
                    : "conflict";

                var url = QueryHelpers.AddQueryString(
                    $"{frontendUrl}/invalid-link",
                    new Dictionary<string, string?>
                    {
                        ["type"] = "email-change",
                        ["error"] = error
                    });

                return Results.Redirect(url);
            })
            .WithName(RouteName)
            .WithTags(Tags.Users)
            .Produces(StatusCodes.Status302Found);
        }
    }
}