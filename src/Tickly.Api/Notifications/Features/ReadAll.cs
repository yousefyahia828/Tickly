namespace Tickly.Api.Notifications.Features;

public static class ReadAll
{
    internal sealed record Response(int ReadCount);
    internal sealed record Command(Guid UserId) : ICommand<Response>;

    internal sealed class Handler(
        ApplicationDbContext dbContext,
        IDateTimeProvider dateTimeProvider) : ICommandHandler<Command, Response>
    {
        public async Task<Result<Response>> Handle(Command command, CancellationToken cancellationToken)
        {
            var readCount = await dbContext.Notifications
                .Where(n => n.UserId == command.UserId && n.ReadOnUtc == null)
                .ExecuteUpdateAsync(builder =>
                {
                    builder.SetProperty(n => n.ReadOnUtc, dateTimeProvider.UtcNow);
                }, cancellationToken);

            return new Response(readCount);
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

                return result.Match(Results.Ok, CustomResults.Problem);
            })
            .WithTags(Tags.Notifications)
            .RequireAuthorization()
            .Produces(StatusCodes.Status401Unauthorized)
            .Produces<Response>();
        }
    }
}
