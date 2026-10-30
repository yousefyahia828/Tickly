namespace Tickly.Api.Users.DomainEvents;

public sealed record UserPasswordResetRequestedDomainEvent(
    Guid UserId,
    string FirstName,
    string Email) : IDomainEvent;