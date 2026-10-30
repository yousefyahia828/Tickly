using Microsoft.EntityFrameworkCore.Diagnostics;
using System.Text.Json;

namespace Tickly.Api.Outbox;

internal sealed class ConvertDomainEventsToOutboxMessagesInterceptor(
    IDateTimeProvider dateTimeProvider)
    : SaveChangesInterceptor
{
    public override ValueTask<InterceptionResult<int>> SavingChangesAsync(
        DbContextEventData eventData,
        InterceptionResult<int> result,
        CancellationToken cancellationToken = default)
    {
        var context = eventData.Context;

        if (context is not null)
        {
            PersistOutboxMessages(context);
        }

        return base.SavingChangesAsync(eventData, result, cancellationToken);
    }

    private void PersistOutboxMessages(DbContext dbContext)
    {
        var utcNow = dateTimeProvider.UtcNow;

        var outboxMessages = dbContext.ChangeTracker
            .Entries<Entity>()
            .Select(entry => entry.Entity)
            .SelectMany(entity =>
            {
                var events = entity.DomainEvents;

                entity.ClearDomainEvents();

                return events;
            })
            .Select(@event => new OutboxMessage
            {
                Id = Guid.CreateVersion7(),
                Type = @event.GetType().Name,
                Content = JsonSerializer.Serialize(@event, @event.GetType()),
                CreatedOnUtc = utcNow
            })
            .ToArray();

        dbContext.Set<OutboxMessage>().AddRange(outboxMessages);
    }
}
