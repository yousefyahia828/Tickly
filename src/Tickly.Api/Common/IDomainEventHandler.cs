namespace Tickly.Api.Common;

public interface IDomainEventHandler<TDomainEvent> : INotificationHandler<TDomainEvent>
    where TDomainEvent : IDomainEvent
{
    public new Task Handle(TDomainEvent domainEvent, CancellationToken cancellationToken);
}