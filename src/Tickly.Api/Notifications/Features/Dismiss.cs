namespace Tickly.Api.Notifications.Features;

public static class Dismiss
{
    internal sealed record Command(Guid UserId, Guid NotificationId) : ICommand;

    internal sealed class Handler(
        ApplicationDbContext dbContext) : ICommandHandler<Command>
    {
        public async Task<Result> Handle(
            Command command,
            CancellationToken cancellationToken)
        {
            var deleted = await dbContext.Notifications
                .Where(t => t.Id == command.NotificationId &&
                       t.UserId == command.UserId)
                .ExecuteDeleteAsync(cancellationToken) == 1;

            return deleted ?
                Unit.Value :
                NotificationErrors.NotFound(command.NotificationId);
        }
    }

    public sealed class Endpoint : IEndpoint
    {
        public void MapEndpoint(IEndpointRouteBuilder app)
        {
            app.MapDelete("notifications/{id:guid}", async (
                Guid id,
                IUserContext userContext,
                ISender sender,
                CancellationToken cancellationToken) =>
            {
                var command = new Command(userContext.UserId, id);

                var result = await sender.Send(command, cancellationToken);

                return result.Match(Results.NoContent, CustomResults.Problem);
            })
            .WithTags(Tags.Notifications)
            .RequireAuthorization()
            .Produces(StatusCodes.Status401Unauthorized)
            .Produces(StatusCodes.Status204NoContent);
        }
    }
}
