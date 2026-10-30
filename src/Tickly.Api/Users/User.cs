using Tickly.Api.Users.DomainEvents;

namespace Tickly.Api.Users;

public sealed class User : Entity
{
    private User()
    {
    }

    public string FirstName { get; set; } = string.Empty;
    public string LastName { get; set; } = string.Empty;
    public string Email { get; set; } = string.Empty;
    public string PasswordHash { get; set; } = string.Empty;
    public bool EmailVerified { get; set; }
    public string? PendingEmail { get; set; }

    public static User Create(
        string firstName,
        string lastName,
        string email,
        string passwordHash)
    {
        var user = new User()
        {
            Id = Guid.CreateVersion7(),
            FirstName = firstName,
            LastName = lastName,
            Email = email.ToLower(),
            PasswordHash = passwordHash,
            EmailVerified = false
        };
        user.Raise(new UserRegisteredDomainEvent(user.Id, user.FirstName, user.Email));
        return user;
    }

    public void VerifyEmail()
    {
        if (!EmailVerified)
        {
            EmailVerified = true;
            Raise(new UserEmailVerifiedDomainEvent(Id, FirstName, Email));
        }
    }
}
