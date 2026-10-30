namespace Tickly.Api.Notifications;

public static class NotificationErrors
{
    public static Error NotFound(Guid id) =>
        Error.NotFound(
            "Notifications.NotFound",
            $"Notificaion with id '{id}' was not found");
}
