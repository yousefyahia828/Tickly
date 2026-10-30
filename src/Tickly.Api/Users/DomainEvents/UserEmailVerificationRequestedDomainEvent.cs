namespace Tickly.Api.Users.DomainEvents;

public sealed record UserEmailVerificationRequestedDomainEvent(
    Guid UserId,
    string FirstName,
    string Email) : IDomainEvent;
