using Npgsql;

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
                    t => t.Id == command.TokenId && t.UserId == command.UserId,
                    cancellationToken);

            if (token?.User is null || token.IsExpired(dateTimeProvider.UtcNow))
            {
                return UserErrors.InvalidEmailVerificationToken;
            }

            var user = token.User;
            if (string.IsNullOrWhiteSpace(user.PendingEmail))
            {
                dbContext.EmailVerificationTokens.Remove(token);
                await dbContext.SaveChangesAsync(cancellationToken);

                return UserErrors.NoPendingEmailFound;
            }

            if (await dbContext.Users.AnyAsync(
                u => u.Email == user.PendingEmail && u.Id != user.Id, cancellationToken))
            {
                return UserErrors.EmailNotUnique;
            }

            user.Email = user.PendingEmail;
            user.PendingEmail = null;

            try
            {
                dbContext.EmailVerificationTokens.Remove(token);
                await dbContext.SaveChangesAsync(cancellationToken);
            }
            catch (PostgresException ex) when (ex.SqlState == PostgresErrorCodes.UniqueViolation)
            {
                return UserErrors.EmailNotUnique;
            }

            return Unit.Value;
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
                CancellationToken cancellationToken) =>
            {
                var command = new Command(userId, tokenId);

                var result = await sender.Send(command, cancellationToken);

                return result.Match(Results.NoContent, CustomResults.Problem);
            })
            .WithName(RouteName)
            .WithTags(Tags.Users)
            .ProducesProblem(StatusCodes.Status400BadRequest)
            .ProducesProblem(StatusCodes.Status404NotFound)
            .Produces(StatusCodes.Status204NoContent);
        }
    }
}