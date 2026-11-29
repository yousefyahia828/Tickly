namespace Tickly.Api.Notifications.Features;

public static class Clear
{
    public sealed record Response(int ClearedCount);
    internal sealed record Command(Guid UserId) : ICommand<Response>;

    internal sealed class Handler(
        ApplicationDbContext dbContext) : ICommandHandler<Command, Response>
    {
        public async Task<Result<Response>> Handle(
            Command command,
            CancellationToken cancellationToken)
        {
            var count = await dbContext.Notifications
                .Where(t => t.UserId == command.UserId)
                .ExecuteDeleteAsync(cancellationToken);

            return new Response(count);
        }
    }

    public sealed class Endpoint : IEndpoint
    {
        public void MapEndpoint(IEndpointRouteBuilder app)
        {
            app.MapPost("notifications/clear", async (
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
