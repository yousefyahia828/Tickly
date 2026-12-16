using Tickly.Api.Authentication;
using Tickly.Api.Users.Features.Sessions;

namespace Tickly.UnitTests.Users.Sessions;

public sealed class GetSessionsHandlerTests : BaseHandlerTest
{
    [Fact]
    public async Task Handle_Should_ReturnTheActiveSessionsOfTheUser_WithTheCurrentOneFirst()
    {
        // Arrange
        await using var context = CreateDbContext();
        var userId = await SessionSeeding.SeedUserAsync(context, "user@test.com");
        var otherUserId = await SessionSeeding.SeedUserAsync(context, "other@test.com");

        var current = SessionSeeding.AddSession(
            context, userId, "Chrome on Windows", lastUsed: SessionSeeding.UtcNow.AddHours(-3));
        var recent = SessionSeeding.AddSession(
            context, userId, "Safari on iOS", lastUsed: SessionSeeding.UtcNow.AddMinutes(-5), ipAddress: "203.0.113.7");
        var legacy = SessionSeeding.AddSession(context, userId);
        SessionSeeding.AddSession(
            context, userId, "Expired", lastUsed: SessionSeeding.UtcNow.AddDays(-9),
            expiresOn: SessionSeeding.UtcNow.AddDays(-2));
        SessionSeeding.AddSession(context, otherUserId, "Someone else", lastUsed: SessionSeeding.UtcNow);
        await context.SaveChangesAsync();

        var handler = new GetSessions.Handler(context, SessionSeeding.CreateDateTimeProvider());

        // Act
        var result = await handler.Handle(
            new GetSessions.Query(userId, current), CancellationToken.None);

        // Assert
        result.IsSuccess.ShouldBeTrue();
        result.Value.Select(s => s.Id).ToArray().ShouldBe(new[] { current, recent, legacy });
        result.Value.Count(s => s.IsCurrent).ShouldBe(1);
        result.Value[0].IsCurrent.ShouldBeTrue();
        result.Value[1].IpAddress.ShouldBe("203.0.113.7");

        // A session created before device info was recorded
        result.Value[2].DeviceName.ShouldBe(DeviceNameParser.UnknownDevice);
        result.Value[2].LastUsedOnUtc.ShouldBe(SessionSeeding.UtcNow.AddDays(-1));
    }

    [Fact]
    public async Task Handle_Should_ReturnAnEmptyList_WhenTheUserHasNoSessions()
    {
        // Arrange
        await using var context = CreateDbContext();
        var userId = await SessionSeeding.SeedUserAsync(context, "user@test.com");
        var handler = new GetSessions.Handler(context, SessionSeeding.CreateDateTimeProvider());

        // Act
        var result = await handler.Handle(
            new GetSessions.Query(userId, Guid.NewGuid()), CancellationToken.None);

        // Assert
        result.IsSuccess.ShouldBeTrue();
        result.Value.ShouldBeEmpty();
    }
}
