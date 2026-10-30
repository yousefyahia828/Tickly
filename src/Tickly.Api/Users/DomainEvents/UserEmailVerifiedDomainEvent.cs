namespace Tickly.Api.Users.DomainEvents;

public sealed record UserEmailVerifiedDomainEvent(
    Guid UserId,
    string FirstName,
    string Email) : IDomainEvent;