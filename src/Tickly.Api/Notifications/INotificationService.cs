namespace Tickly.Api.Notifications;

public interface INotificationService
{
    Task CreateAsync(
        CreateNotificationRequest request,
        CancellationToken cancellationToken = default);
}
