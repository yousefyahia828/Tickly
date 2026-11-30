using Tickly.Api.Database;
using Tickly.Api.Users;
using Tickly.Api.Users.Features.Info;

namespace Tickly.UnitTests.Users.Info;

public sealed class GetProfileHandlerTests : BaseHandlerTest
{
    [Fact]
    public async Task Handle_Should_ReturnNotFound_WhenUserDoesNotExist()
    {
        // Arrange
        var userId = Guid.NewGuid();
        await using var context = CreateDbContext();
        var handler = new GetProfile.Handler(context);

        // Act
        var result = await handler.Handle(new GetProfile.Query(userId), CancellationToken.None);

        // Assert
        result.IsFailure.ShouldBeTrue();
        result.Errors.ShouldContainThatItem(UserErrors.NotFound(userId));
    }

    [Fact]
    public async Task Handle_Should_ReturnProfile_WhenUserExists()
    {
        // Arrange
        await using var context = CreateDbContext();
        var userId = await SeedUserAsync(
            context,
            firstName: "John",
            lastName: "Doe",
            email: "john@test.com",
            pendingEmail: "new@test.com",
            emailVerified: true);

        var handler = new GetProfile.Handler(context);

        // Act
        var result = await handler.Handle(new GetProfile.Query(userId), CancellationToken.None);

        // Assert
        result.IsSuccess.ShouldBeTrue();
        result.Value.FirstName.ShouldBe("John");
        result.Value.LastName.ShouldBe("Doe");
        result.Value.FullName.ShouldBe("John Doe");
        result.Value.Email.ShouldBe("john@test.com");
        result.Value.PendingEmail.ShouldBe("new@test.com");
        result.Value.EmailVerified.ShouldBeTrue();
    }

    [Fact]
    public async Task Handle_Should_ReturnProfile_WithoutPendingEmail_WhenNoneExists()
    {
        // Arrange
        await using var context = CreateDbContext();
        var userId = await SeedUserAsync(
            context,
            firstName: "Jane",
            lastName: "Smith",
            email: "jane@test.com",
            emailVerified: false);

        var handler = new GetProfile.Handler(context);

        // Act
        var result = await handler.Handle(new GetProfile.Query(userId), CancellationToken.None);

        // Assert
        result.IsSuccess.ShouldBeTrue();
        result.Value.Email.ShouldBe("jane@test.com");
        result.Value.PendingEmail.ShouldBeNull();
        result.Value.EmailVerified.ShouldBeFalse();
    }

    private static async Task<Guid> SeedUserAsync(
        ApplicationDbContext context,
        string firstName,
        string lastName,
        string email,
        string? pendingEmail = null,
        bool emailVerified = false)
    {
        var user = User.Create(firstName, lastName, email, "hashed-password");
        if (emailVerified) user.VerifyEmail();
        if (!string.IsNullOrWhiteSpace(pendingEmail)) user.RequestEmailChange(pendingEmail);
        user.ClearDomainEvents();
        context.Users.Add(user);
        await context.SaveChangesAsync();
        return user.Id;
    }
}
