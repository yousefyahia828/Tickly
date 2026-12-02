namespace Tickly.Api.Scoring.Features;

public static class ClearHistory
{
    internal sealed record Response(int ClearedCount);

    internal sealed record Command(Guid UserId) : ICommand<Response>;

    internal sealed class Handler(
        ApplicationDbContext dbContext,
        IDateTimeProvider dateTimeProvider) : ICommandHandler<Command, Response>
    {
        public async Task<Result<Response>> Handle(
            Command command,
            CancellationToken cancellationToken)
        {
            var count = await dbContext.ScoreEvents
                .Where(e => e.UserId == command.UserId)
                .Where(e => e.HiddenOnUtc == null)
                .ExecuteUpdateAsync(builder =>
                {
                    builder.SetProperty(e => e.HiddenOnUtc, dateTimeProvider.UtcNow);
                }, cancellationToken);

            return new Response(count);
        }
    }

    public sealed class Endpoint : IEndpoint
    {
        public void MapEndpoint(IEndpointRouteBuilder app)
        {
            app.MapPost("progress/history/clear", async (
                IUserContext userContext,
                ISender sender,
                CancellationToken cancellationToken) =>
            {
                var command = new Command(userContext.UserId);

                var result = await sender.Send(command, cancellationToken);

                return result.Value;
            })
            .WithTags(Tags.Progress)
            .RequireAuthorization(Policies.EmailVerified)
            .Produces(StatusCodes.Status401Unauthorized)
            .Produces<Response>();
        }
    }
}
