namespace Tickly.Api.Users.DomainEvents;

public sealed record UserRegisteredDomainEvent(
    Guid UserId,
    string FirstName,
    string Email) : IDomainEvent;
