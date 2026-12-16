using Tickly.Api.Common;
using Tickly.Api.Database;
using Tickly.Api.Users;

namespace Tickly.UnitTests.Users.Sessions;

internal static class SessionSeeding
{
    public static readonly DateTime UtcNow = new(2026, 12, 16, 12, 0, 0, DateTimeKind.Utc);

    public static IDateTimeProvider CreateDateTimeProvider()
    {
        var dateTimeProvider = Substitute.For<IDateTimeProvider>();
        dateTimeProvider.UtcNow.Returns(UtcNow);

        return dateTimeProvider;
    }

    public static async Task<Guid> SeedUserAsync(ApplicationDbContext context, string email)
    {
        var user = User.Create("test", "user", email, "hashed-password");
        context.Users.Add(user);
        await context.SaveChangesAsync();

        return user.Id;
    }

    // Adds a session to the context (the caller saves). It is active unless expiresOn says otherwise.
    public static Guid AddSession(
        ApplicationDbContext context,
        Guid userId,
        string? deviceName = null,
        DateTime? lastUsed = null,
        string? ipAddress = null,
        DateTime? expiresOn = null)
    {
        var session = new RefreshToken
        {
            Id = Guid.CreateVersion7(),
            UserId = userId,
            Token = Guid.NewGuid().ToString("N"),
            DeviceName = deviceName,
            IpAddress = ipAddress,
            CreatedOnUtc = UtcNow.AddDays(-1),
            LastUsedOnUtc = lastUsed,
            ExpiresOnUtc = expiresOn ?? UtcNow.AddDays(6)
        };

        context.RefreshTokens.Add(session);

        return session.Id;
    }
}
