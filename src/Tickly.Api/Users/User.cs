using Tickly.Api.Users.DomainEvents;

namespace Tickly.Api.Users;

public sealed class User : Entity
{
    private User()
    {
    }

    public string FirstName { get; private set; } = string.Empty;
    public string LastName { get; private set; } = string.Empty;
    public string Email { get; private set; } = string.Empty;
    public string PasswordHash { get; private set; } = string.Empty;
    public bool EmailVerified { get; private set; }
    public string? PendingEmail { get; private set; }

    public static User Create(
        string firstName,
        string lastName,
        string email,
        string passwordHash)
    {
        var user = new User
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

    public Result RequestEmailChange(string newEmail)
    {
        if (!string.IsNullOrWhiteSpace(PendingEmail))
        {
            return UserErrors.AlreadyHasEmailChangeRequest;
        }
        
        PendingEmail = newEmail.ToLower();
        Raise(new UserEmailChangeRequestedDomainEvent(Id, PendingEmail));
        return Unit.Value;
    }
    
    public Result CancelEmailChangeRequest()
    {
        if (string.IsNullOrWhiteSpace(PendingEmail))
        {
            return UserErrors.NoPendingEmailFound;
        }

        PendingEmail = null;
        return Unit.Value;
    }
    
    public Result ConfirmEmailChangeRequest()
    {
        if (string.IsNullOrWhiteSpace(PendingEmail))
        {
            return UserErrors.NoPendingEmailFound;
        }

        var oldEmail = Email;
        Email = PendingEmail;
        PendingEmail = null;

        Raise(new UserEmailChangedDomainEvent(Id, FirstName, oldEmail, Email));
        
        return Unit.Value;
    }

    public void ChangeUsername(string firstName, string lastName)
    {
        FirstName = firstName;
        LastName = lastName;
    }

    public void ChangePassword(string newPasswordHash)
    {
        PasswordHash = newPasswordHash;
    }
}
