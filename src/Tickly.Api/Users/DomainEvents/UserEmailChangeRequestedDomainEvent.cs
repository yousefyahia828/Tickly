namespace Tickly.Api.Users.DomainEvents;

public sealed record UserEmailChangeRequestedDomainEvent(
    Guid UserId,
    string PendingEmail) : IDomainEvent;

public sealed record UserEmailChangeVerificatoinRequestedDomainEvent(
    Guid UserId,
    string PendingEmail) : IDomainEvent;