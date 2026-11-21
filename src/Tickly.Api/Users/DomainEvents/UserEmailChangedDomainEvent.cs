namespace Tickly.Api.Users.DomainEvents;

public sealed record UserEmailChangedDomainEvent(
    Guid UserId,
    string UserName,
    string OldEmail,
    string NewEmail) : IDomainEvent;