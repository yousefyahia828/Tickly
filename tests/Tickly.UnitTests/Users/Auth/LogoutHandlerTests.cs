using Tickly.Api.Database;
using Tickly.Api.Users;
using Tickly.Api.Users.Features.Auth;

namespace Tickly.UnitTests.Users.Auth;

public sealed class LogoutHandlerTests : BaseHandlerTest
{
    private const string RefreshToken = "refresh-token";

    [Fact]
    public async Task Handle_Should_DeleteRefreshToken_WhenItExists()
    {
        // Arrange
        await using var context = CreateDbContext();
        var userId = await SeedUserAsync(context);
        await SeedRefreshTokenAsync(context, RefreshToken, userId);

        var handler = new Logout.Handler(context);

        // Act
        var result = await handler.Handle(
            new Logout.Command(RefreshToken), CancellationToken.None);

        // Assert
        result.IsSuccess.ShouldBeTrue();
        (await context.RefreshTokens.CountAsync()).ShouldBe(0);
    }

    [Fact]
    public async Task Handle_Should_Succeed_WhenRefreshTokenDoesNotExist()
    {
        // Arrange
        await using var context = CreateDbContext();
        var handler = new Logout.Handler(context);

        // Act
        var result = await handler.Handle(
            new Logout.Command(RefreshToken), CancellationToken.None);

        // Assert
        result.IsSuccess.ShouldBeTrue();
    }

    private static async Task<Guid> SeedUserAsync(ApplicationDbContext context)
    {
        var user = User.Create("test", "user", "test@test.com", "hashed-password");
        context.Users.Add(user);
        await context.SaveChangesAsync();
        return user.Id;
    }

    private static async Task SeedRefreshTokenAsync(
        ApplicationDbContext context,
        string token,
        Guid userId)
    {
        context.RefreshTokens.Add(new Tickly.Api.Users.RefreshToken
        {
            Id = Guid.NewGuid(),
            Token = token,
            UserId = userId,
            ExpiresOnUtc = DateTime.UtcNow.AddDays(7)
        });
        await context.SaveChangesAsync();
    }
}
