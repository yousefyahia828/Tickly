using Npgsql;

namespace Tickly.Api.Notifications;

internal sealed class NotificationService(
    IServiceScopeFactory serviceScopeFactory) : INotificationService
{
    public async Task CreateAsync(
        CreateNotificationRequest request,
        CancellationToken cancellationToken = default)
    {
        await using var scope = serviceScopeFactory.CreateAsyncScope();
        var dbContext = scope.ServiceProvider.GetRequiredService<ApplicationDbContext>();
        var dateTimeProvider = scope.ServiceProvider.GetRequiredService<IDateTimeProvider>();

        if (request.DeduplicationKey is not null)
        {
            var exists = await dbContext.Notifications.AnyAsync(
                n => n.UserId == request.UserId &&
                     n.DeduplicationKey == request.DeduplicationKey,
                cancellationToken);

            if (exists) return;
        }

        var notification = Notification.Create(
            request.UserId,
            request.Type,
            request.Title,
            request.Body,
            request.SubjectType,
            request.SubjectId,
            request.DeduplicationKey,
            dateTimeProvider.UtcNow);

        try
        {
            await dbContext.Notifications.AddAsync(notification, cancellationToken);
            await dbContext.SaveChangesAsync(cancellationToken);
        }
        catch (PostgresException ex) when (ex.SqlState == PostgresErrorCodes.UniqueViolation)
        {
            // Handled race condition
            // No nothing - notification with this deduplication key is already created 
        }
    }
}
