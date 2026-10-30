using Josephan.CQRS;
using Tickly.Api.Common;
using Tickly.Api.Database;
using Tickly.Api.Users;
using Tickly.Api.Users.Features.Auth;

namespace Tickly.UnitTests.Users.Auth;

public sealed class VerifyEmailHandlerTests : BaseHandlerTest
{
    [Fact]
    public async Task Handle_Should_ReturnFailure_WhenTokenIsInvalid()
    {
        // Arrange
        await using ApplicationDbContext context = CreateDbContext();

        var command = new VerifyEmail.Command(Guid.NewGuid(), Guid.NewGuid());
        var handler = new VerifyEmail.Handler(context, Substitute.For<IDateTimeProvider>());

        // Act
        Result result = await handler.Handle(command, CancellationToken.None);

        // Assert
        result.IsFailure.ShouldBeTrue();
        result.Errors.ShouldContainThatItem(UserErrors.InvalidEmailVerificationToken);
    }

    [Fact]
    public async Task Handle_Should_ReturnFailure_WhenTokenIsExpired()
    {
        // Arrange
        Guid tokenId = Guid.NewGuid();
        DateTime utcNow = DateTime.UtcNow;

        await using ApplicationDbContext context = CreateDbContext();
        var user = SeedUser(context);
        SeedToken(context, user.Id, tokenId, utcNow.AddDays(-1));
        await context.SaveChangesAsync();

        IDateTimeProvider dateTimeProvider = Substitute.For<IDateTimeProvider>();
        dateTimeProvider.UtcNow.Returns(utcNow);

        var command = new VerifyEmail.Command(user.Id, tokenId);
        var handler = new VerifyEmail.Handler(context, dateTimeProvider);

        // Act
        Result result = await handler.Handle(command, CancellationToken.None);

        // Assert
        result.IsFailure.ShouldBeTrue();
        result.Errors.ShouldContainThatItem(UserErrors.InvalidEmailVerificationToken);
    }

    [Fact]
    public async Task Handle_Should_ReturnFailure_WhenEmailIsAlreadyVerified()
    {
        // Arrange
        Guid tokenId = Guid.NewGuid();
        DateTime utcNow = DateTime.UtcNow;

        await using ApplicationDbContext context = CreateDbContext();
        var user = SeedUser(context, true);
        SeedToken(context, user.Id, tokenId, utcNow.AddDays(1));
        await context.SaveChangesAsync();

        IDateTimeProvider dateTimeProvider = Substitute.For<IDateTimeProvider>();
        dateTimeProvider.UtcNow.Returns(utcNow);

        var command = new VerifyEmail.Command(user.Id, tokenId);
        var handler = new VerifyEmail.Handler(context, dateTimeProvider);

        // Act
        var result = await handler.Handle(command, CancellationToken.None);
        context.ChangeTracker.Clear();

        // Assert
        result.IsFailure.ShouldBeTrue();
        result.Errors.ShouldContainThatItem(UserErrors.EmailAlreadyVerified);
        (await context.EmailVerificationTokens.FindAsync(tokenId)).ShouldBeNull();
    }


    [Fact]
    public async Task Handle_Should_ReturnSuccess_WhenTokenIsValid()
    {
        // Arrange
        Guid tokenId = Guid.NewGuid();
        DateTime utcNow = DateTime.UtcNow;

        await using ApplicationDbContext context = CreateDbContext();
        var user = SeedUser(context);
        SeedToken(context, user.Id, tokenId, utcNow.AddDays(1));
        await context.SaveChangesAsync();

        IDateTimeProvider dateTimeProvider = Substitute.For<IDateTimeProvider>();
        dateTimeProvider.UtcNow.Returns(utcNow);

        var command = new VerifyEmail.Command(user.Id, tokenId);
        var handler = new VerifyEmail.Handler(context, dateTimeProvider);

        // Act
        var result = await handler.Handle(command, CancellationToken.None);
        context.ChangeTracker.Clear();

        // Assert
        result.IsSuccess.ShouldBeTrue();

        var persistedUser = await context.Users.SingleAsync();
        persistedUser.EmailVerified.ShouldBeTrue();

        (await context.EmailVerificationTokens.FindAsync(tokenId)).ShouldBeNull();
        (await context.OutboxMessages.CountAsync()).ShouldBe(1);
    }


    private static void SeedToken(
        ApplicationDbContext context,
        Guid userId,
        Guid tokenId,
        DateTime expiration)
    {
        context.Add(new EmailVerificationToken
        {
            Id = tokenId,
            UserId = userId,
            CreatedOnUtc = DateTime.UtcNow,
            ExpiresOnUtc = expiration
        });
    }

    private static User SeedUser(
        ApplicationDbContext context,
        bool emailVerified = false)
    {
        var user = User.Create("test", "user", "test@test.com", "hashed-password");
        if (emailVerified) user.VerifyEmail();
        user.ClearDomainEvents();
        context.Users.Add(user);
        return user;
    }
}
