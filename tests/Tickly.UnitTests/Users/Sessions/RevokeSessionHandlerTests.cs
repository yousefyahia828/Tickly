using Tickly.Api.Users;
using Tickly.Api.Users.Features.Sessions;

namespace Tickly.UnitTests.Users.Sessions;

public sealed class RevokeSessionHandlerTests : BaseHandlerTest
{
    [Fact]
    public async Task Handle_Should_DeleteTheSession_WhenItBelongsToTheUser()
    {
        // Arrange
        await using var context = CreateDbContext();
        var userId = await SessionSeeding.SeedUserAsync(context, "user@test.com");
        var current = SessionSeeding.AddSession(context, userId);
        var target = SessionSeeding.AddSession(context, userId);
        await context.SaveChangesAsync();

        var handler = new RevokeSession.Handler(context);

        // Act
        var result = await handler.Handle(
            new RevokeSession.Command(userId, target, current), CancellationToken.None);

        // Assert
        result.IsSuccess.ShouldBeTrue();
        var remaining = await context.RefreshTokens.Select(t => t.Id).ToListAsync();
        remaining.ShouldBe(new[] { current });
    }

    [Fact]
    public async Task Handle_Should_ReturnNotFound_WhenTheSessionBelongsToAnotherUser()
    {
        // Arrange
        await using var context = CreateDbContext();
        var userId = await SessionSeeding.SeedUserAsync(context, "user@test.com");
        var otherUserId = await SessionSeeding.SeedUserAsync(context, "other@test.com");
        var current = SessionSeeding.AddSession(context, userId);
        var strangers = SessionSeeding.AddSession(context, otherUserId);
        await context.SaveChangesAsync();

        var handler = new RevokeSession.Handler(context);

        // Act
        var result = await handler.Handle(
            new RevokeSession.Command(userId, strangers, current), CancellationToken.None);

        // Assert
        result.IsFailure.ShouldBeTrue();
        result.Errors.ShouldContainThatItem(SessionErrors.NotFound(strangers));
        (await context.RefreshTokens.AnyAsync(t => t.Id == strangers)).ShouldBeTrue();
    }

    [Fact]
    public async Task Handle_Should_ReturnNotFound_WhenTheSessionDoesNotExist()
    {
        // Arrange
        await using var context = CreateDbContext();
        var userId = await SessionSeeding.SeedUserAsync(context, "user@test.com");
        var current = SessionSeeding.AddSession(context, userId);
        await context.SaveChangesAsync();

        var missing = Guid.NewGuid();
        var handler = new RevokeSession.Handler(context);

        // Act
        var result = await handler.Handle(
            new RevokeSession.Command(userId, missing, current), CancellationToken.None);

        // Assert
        result.IsFailure.ShouldBeTrue();
        result.Errors.ShouldContainThatItem(SessionErrors.NotFound(missing));
    }

    [Fact]
    public async Task Handle_Should_RefuseToRevokeTheCurrentSession()
    {
        // Arrange
        await using var context = CreateDbContext();
        var userId = await SessionSeeding.SeedUserAsync(context, "user@test.com");
        var current = SessionSeeding.AddSession(context, userId);
        await context.SaveChangesAsync();

        var handler = new RevokeSession.Handler(context);

        // Act
        var result = await handler.Handle(
            new RevokeSession.Command(userId, current, current), CancellationToken.None);

        // Assert
        result.IsFailure.ShouldBeTrue();
        result.Errors.ShouldContainThatItem(SessionErrors.CannotRevokeCurrent);
        (await context.RefreshTokens.AnyAsync(t => t.Id == current)).ShouldBeTrue();
    }
}
