namespace Tickly.Api.Todos.DomainEvents;

public sealed record TodoItemCompletedDomainEvent(Guid TodoItemId) : IDomainEvent;
