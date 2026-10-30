namespace Tickly.Api.Todos.DomainEvents;

public sealed record TodoItemCreatedDomainEvent(Guid TodoItemId) : IDomainEvent;