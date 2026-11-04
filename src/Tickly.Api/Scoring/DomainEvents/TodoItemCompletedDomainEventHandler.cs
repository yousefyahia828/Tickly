using Tickly.Api.Todos.DomainEvents;

namespace Tickly.Api.Scoring.DomainEvents;

internal sealed class TodoItemCompletedDomainEventHandler(
    IScoreService scoreService)
    : IDomainEventHandler<TodoItemCompletedDomainEvent>
{
    public Task Handle(
        TodoItemCompletedDomainEvent domainEvent,
        CancellationToken cancellationToken) =>
        scoreService.AwardCompletionAsync(domainEvent.TodoItemId, cancellationToken);
}
