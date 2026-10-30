namespace Tickly.Api.Users;

public abstract class UserToken
{
    public Guid Id { get; init; }
    public Guid UserId { get; init; }
    public DateTime CreatedOnUtc { get; init; }
    public DateTime ExpiresOnUtc { get; set; }
    public User User { get; private set; } = null!;

    public bool IsExpired(DateTime utcNow) => utcNow >= ExpiresOnUtc;
}
