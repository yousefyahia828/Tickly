using Microsoft.AspNetCore.SignalR;
using Tickly.Api.Realtime;

namespace Tickly.Api.Notifications.DomainEvents;

public sealed record NotificationCreatedDomainEvent(Guid Id, Guid UserId) : IDomainEvent;

internal sealed class NotificationCreatedDomainEventHandler(
    ApplicationDbContext dbContext,
    IHubContext<InAppNotificationsHub> hubContext)
    : IDomainEventHandler<NotificationCreatedDomainEvent>
{
    private const string Message = "notification.created";

    public async Task Handle(
        NotificationCreatedDomainEvent domainEvent,
        CancellationToken cancellationToken)
    {
        var notification = await dbContext.Notifications
            .AsNoTracking()
            .Where(n => n.Id == domainEvent.Id && n.UserId == domainEvent.UserId)
            .Select(n => new
            {
                n.Id,
                n.Type,
                n.Title,
                n.Body,
                n.SubjectId,
                n.SubjectType,
                n.CreatedOnUtc
            })
            .FirstOrDefaultAsync(cancellationToken);

        await hubContext.Clients.User(domainEvent.UserId.ToString())
            .SendAsync(Message, notification, cancellationToken);
    }
}