namespace Tickly.Api.Notifications.Features;

public static class ReadAll
{
    internal sealed record Response(int ReadCount);
    internal sealed record Command(Guid UserId) : ICommand<int>;

    internal sealed class Handler(
        ApplicationDbContext dbContext,
        IDateTimeProvider dateTimeProvider) : ICommandHandler<Command, int>
    {
        public async Task<Result<int>> Handle(Command command, CancellationToken cancellationToken)
        {
            return await dbContext.Notifications
                .Where(n => n.UserId == command.UserId && n.ReadOnUtc == null)
                .ExecuteUpdateAsync(builder =>
                {
                    builder.SetProperty(n => n.ReadOnUtc, dateTimeProvider.UtcNow);
                }, cancellationToken);
        }
    }

    public sealed class Endpoint : IEndpoint
    {
        public void MapEndpoint(IEndpointRouteBuilder app)
        {
            app.MapPost("notifications/read-all", async (
                IUserContext userContext,
                ISender sender,
                CancellationToken cancellationToken) =>
            {
                var command = new Command(userContext.UserId);

                var result = await sender.Send(command, cancellationToken);

                return result.Match(
                    readCount => Results.Ok(readCount),
                    CustomResults.Problem);
            })
            .WithTags(Tags.Notifications)
            .RequireAuthorization()
            .Produces(StatusCodes.Status401Unauthorized)
            .Produces<Response>();
        }
    }
}
