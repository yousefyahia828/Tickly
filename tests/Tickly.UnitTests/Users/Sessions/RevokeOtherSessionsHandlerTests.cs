using Tickly.Api.Users.Features.Sessions;

namespace Tickly.UnitTests.Users.Sessions;

public sealed class RevokeOtherSessionsHandlerTests : BaseHandlerTest
{
    [Fact]
    public async Task Handle_Should_DeleteTheOtherActiveSessionsOfTheUser_AndReportTheCount()
    {
        // Arrange
        await using var context = CreateDbContext();
        var userId = await SessionSeeding.SeedUserAsync(context, "user@test.com");
        var otherUserId = await SessionSeeding.SeedUserAsync(context, "other@test.com");

        var current = SessionSeeding.AddSession(context, userId);
        SessionSeeding.AddSession(context, userId);
        SessionSeeding.AddSession(context, userId);
        var expired = SessionSeeding.AddSession(
            context, userId, expiresOn: SessionSeeding.UtcNow.AddDays(-1));
        var strangers = SessionSeeding.AddSession(context, otherUserId);
        await context.SaveChangesAsync();

        var handler = new RevokeOtherSessions.Handler(context, SessionSeeding.CreateDateTimeProvider());

        // Act
        var result = await handler.Handle(
            new RevokeOtherSessions.Command(userId, current), CancellationToken.None);

        // Assert
        result.IsSuccess.ShouldBeTrue();
        result.Value.Count.ShouldBe(2);

        var remaining = await context.RefreshTokens.Select(t => t.Id).ToListAsync();
        remaining.ShouldBe(new[] { current, expired, strangers }, ignoreOrder: true);
    }

    [Fact]
    public async Task Handle_Should_ReturnZero_WhenThereAreNoOtherSessions()
    {
        // Arrange
        await using var context = CreateDbContext();
        var userId = await SessionSeeding.SeedUserAsync(context, "user@test.com");
        var current = SessionSeeding.AddSession(context, userId);
        await context.SaveChangesAsync();

        var handler = new RevokeOtherSessions.Handler(context, SessionSeeding.CreateDateTimeProvider());

        // Act
        var result = await handler.Handle(
            new RevokeOtherSessions.Command(userId, current), CancellationToken.None);

        // Assert
        result.IsSuccess.ShouldBeTrue();
        result.Value.Count.ShouldBe(0);
        (await context.RefreshTokens.CountAsync()).ShouldBe(1);
    }
}
