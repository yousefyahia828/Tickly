using Tickly.Api.Authentication;
using Tickly.Api.Database;
using Tickly.Api.Users;
using Tickly.Api.Users.Features.Auth;

namespace Tickly.UnitTests.Users.Auth;

public sealed class RegisterHandlerTests : BaseHandlerTest
{
    private static readonly Register.Command Command = new("Test", "User", "test@test.com", "hashed-password");

    [Fact]
    public async Task Handle_Should_ReturnFailure_WhenEmailAlreadyExists()
    {
        // Arrange
        await using var context = CreateDbContext();
        await SeedUserAsync(context);

        var handler = new Register.Handler(context, Substitute.For<IPasswordHasher>());

        // Act
        var result = await handler.Handle(Command, CancellationToken.None);

        // Assert
        result.IsFailure.ShouldBeTrue();
        result.Errors.ShouldContainThatItem(UserErrors.EmailNotUnique);
    }

    [Fact]
    public async Task Handle_Should_CreateUserWithHashedPasswordAndDispatchDomainEvent_WhenValid()
    {
        // Arrange
        await using ApplicationDbContext context = CreateDbContext();

        var passwordHasher = Substitute.For<IPasswordHasher>();
        passwordHasher.Hash(Command.Password).Returns("hashed-password");

        var handler = new Register.Handler(context, passwordHasher);

        // Act
        var result = await handler.Handle(Command, CancellationToken.None);

        // Assert
        result.IsSuccess.ShouldBeTrue();

        User user = await context.Users.SingleAsync(u => u.Id == result.Value);
        user.Email.ShouldBe(Command.Email);
        user.PasswordHash.ShouldBe("hashed-password");

        //  Assert domain event is persisted in the outbox table
        (await context.OutboxMessages.CountAsync()).ShouldBe(1);
    }

    private static async Task SeedUserAsync(ApplicationDbContext context)
    {
        context.Users.Add(User.Create(
            "existing",
            "user",
            Command.Email,
            "hashed-password"));
        await context.SaveChangesAsync();
    }
}
