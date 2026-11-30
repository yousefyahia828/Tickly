namespace Tickly.Api.Users.DomainEvents;

public sealed record UserAccountDeletedDomainEvent(string Email) : IDomainEvent;
