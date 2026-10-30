namespace Tickly.Api.Notifications.Features;

public static class Read
{
    internal sealed record Command(Guid UserId, Guid NotificationId) : ICommand;

    internal sealed class Handler(
        ApplicationDbContext dbContext,
        IDateTimeProvider dateTimeProvider) : ICommandHandler<Command>
    {
        public async Task<Result> Handle(
            Command command,
            CancellationToken cancellationToken)
        {
            var notification = await dbContext.Notifications.FirstOrDefaultAsync(
                n => n.UserId == command.UserId && n.Id == command.NotificationId,
                cancellationToken);

            if (notification is null)
            {
                return NotificationErrors.NotFound(command.NotificationId);
            }

            notification.MarkAsRead(dateTimeProvider.UtcNow);

            await dbContext.SaveChangesAsync(cancellationToken);

            return Unit.Value;
        }
    }

    public sealed class Endpoint : IEndpoint
    {
        public void MapEndpoint(IEndpointRouteBuilder app)
        {
            app.MapPost("notifications/{id:guid}/read", async (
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
            .ProducesProblem(StatusCodes.Status404NotFound)
            .Produces(StatusCodes.Status401Unauthorized)
            .Produces(StatusCodes.Status204NoContent);
        }
    }
}
