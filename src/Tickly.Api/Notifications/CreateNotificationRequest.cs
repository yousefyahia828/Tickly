namespace Tickly.Api.Notifications;

public sealed record CreateNotificationRequest(
    Guid UserId,
    string Type,
    string Title,
    string? Body,
    string? SubjectType,
    Guid? SubjectId,
    string? DeduplicationKey);
