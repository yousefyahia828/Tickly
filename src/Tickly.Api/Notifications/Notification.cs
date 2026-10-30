using Tickly.Api.Notifications.DomainEvents;

namespace Tickly.Api.Notifications;

public sealed class Notification : Entity
{
    private Notification() { }

    public Guid UserId { get; private set; }
    public string Type { get; private set; } = null!;
    public string Title { get; private set; } = null!;
    public string? Body { get; private set; }
    public string? SubjectType { get; private set; }
    public Guid? SubjectId { get; private set; }
    public string? DeduplicationKey { get; private set; }
    public DateTime CreatedOnUtc { get; private set; }
    public DateTime? ReadOnUtc { get; private set; }

    public bool IsRead => ReadOnUtc is not null;

    public static Notification Create(
        Guid userId,
        string type,
        string title,
        string? body,
        string? subjectType,
        Guid? subjectId,
        string? deduplicationKey,
        DateTime utcNow)
    {
        var notification = new Notification
        {
            Id = Guid.CreateVersion7(),
            UserId = userId,
            Type = type,
            Title = title,
            Body = body,
            SubjectType = subjectType,
            SubjectId = subjectId,
            DeduplicationKey = deduplicationKey,
            CreatedOnUtc = utcNow
        };

        notification.Raise(new NotificationCreatedDomainEvent(notification.Id, userId));
        return notification;
    }

    public void MarkAsRead(DateTime utcNow)
    {
        if (!IsRead) ReadOnUtc = utcNow;
    }
}