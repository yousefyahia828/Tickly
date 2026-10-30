namespace Tickly.Api.Todos.DomainEvents;

public sealed record TodoItemOverdueReminderDomainEvent(
    Guid TodoItemId,
    int OverdueReminderCount) : IDomainEvent;
