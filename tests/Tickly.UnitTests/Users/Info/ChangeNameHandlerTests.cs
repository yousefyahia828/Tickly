using Tickly.Api.Database;
using Tickly.Api.Users;
using Tickly.Api.Users.Features.Info;

namespace Tickly.UnitTests.Users.Info;

public sealed class ChangeNameHandlerTests : BaseHandlerTest
{
    [Fact]
    public async Task Handle_Should_ReturnNotFound_WhenUserDoesNotExist()
    {
        // Arrange
        var userId = Guid.NewGuid();
        using var context = CreateDbContext();

        var command = new ChangeName.Command(userId, "", "");
        var handler = new ChangeName.Handler(context);

        // Act
        var result = await handler.Handle(command, CancellationToken.None);

        // Assert
        result.IsFailure.ShouldBeTrue();
        result.Errors.ShouldContainThatItem(UserErrors.NotFound(userId));
    }

    [Fact]
    public async Task Handle_Should_ReturnConflict_WhenNewNameIsSameAsCurrent()
    {
        // Arrange
        const string firstName = "current-fname";
        const string lastName = "current-lname";

        using var context = CreateDbContext();
        var userId = await SeedUserAsync(context, firstName, lastName);

        var command = new ChangeName.Command(userId, firstName, lastName);
        var handler = new ChangeName.Handler(context);

        // Act
        var result = await handler.Handle(command, CancellationToken.None);

        // Assert
        result.IsFailure.ShouldBeTrue();
        result.Errors.ShouldContainThatItem(UserErrors.SameUsername);
    }

    [Fact]
    public async Task Handle_Should_ReturnSuccess_WhenCommandIsValid()
    {
        // Arrange
        const string firstName = "new-fname";
        const string lastName = "new-lname";

        using var context = CreateDbContext();
        var userId = await SeedUserAsync(context, "current-fname", "current-lname");

        var command = new ChangeName.Command(userId, firstName, lastName);
        var handler = new ChangeName.Handler(context);

        // Act
        var result = await handler.Handle(command, CancellationToken.None);
        context.ChangeTracker.Clear();

        // Assert
        result.IsSuccess.ShouldBeTrue();
        var user = await context.Users.SingleAsync();
        user.FirstName.ShouldBe(firstName);
        user.LastName.ShouldBe(lastName);
    }

    private static async Task<Guid> SeedUserAsync(
        ApplicationDbContext dbContext,
        string firstName,
        string lastName)
    {
        User user = User.Create(
            firstName,
            lastName,
            "test@test.com",
            "hashed-password");

        dbContext.Users.Add(user);

        await dbContext.SaveChangesAsync();

        return user.Id;
    }
}
