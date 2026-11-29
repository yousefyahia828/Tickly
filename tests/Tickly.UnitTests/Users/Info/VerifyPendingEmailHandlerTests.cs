using Tickly.Api.Common;
using Tickly.Api.Database;
using Tickly.Api.Users;
using Tickly.Api.Users.Features.Info;

namespace Tickly.UnitTests.Users.Info;

public sealed class VerifyPendingEmailHandlerTests : BaseHandlerTest
{
    private const string CurrentEmail = "test@test.com";
    private const string PendingEmail = "pending@test.com";
    private const string OtherEmail = "other@test.com";
    private const string SharedPendingEmail = "shared@test.com";

    [Fact]
    public async Task Handle_Should_ReturnFailure_WhenTokenIsInvalid()
    {
        // Arrange
        await using var context = CreateDbContext();

        var dateTimeProvider = Substitute.For<IDateTimeProvider>();

        var command = new VerifyPendingEmail.Command(Guid.NewGuid(), Guid.NewGuid());
        var handler = new VerifyPendingEmail.Handler(context, dateTimeProvider);

        // Act
        var result = await handler.Handle(command, CancellationToken.None);

        // Assert
        result.IsFailure.ShouldBeTrue();
        result.Errors.ShouldContainThatItem(UserErrors.InvalidEmailVerificationToken);
    }

    [Fact]
    public async Task Handle_Should_ReturnFailure_WhenTokenIsExpired()
    {
        // Arrange
        var tokenId = Guid.NewGuid();
        var utcNow = DateTime.UtcNow;

        await using var context = CreateDbContext();
        var user = SeedUser(context, PendingEmail);
        SeedToken(context, user.Id, tokenId, utcNow.AddDays(-1));
        await context.SaveChangesAsync();

        var dateTimeProvider = Substitute.For<IDateTimeProvider>();
        dateTimeProvider.UtcNow.Returns(utcNow);

        var command = new VerifyPendingEmail.Command(user.Id, tokenId);
        var handler = new VerifyPendingEmail.Handler(context, dateTimeProvider);

        // Act
        var result = await handler.Handle(command, CancellationToken.None);
        context.ChangeTracker.Clear();

        // Assert
        result.IsFailure.ShouldBeTrue();
        result.Errors.ShouldContainThatItem(UserErrors.InvalidEmailVerificationToken);

        // Nothing changed
        var persistedUser = await context.Users.SingleAsync();
        persistedUser.Email.ShouldBe(CurrentEmail);
        persistedUser.PendingEmail.ShouldBe(PendingEmail);
        (await context.EmailVerificationTokens.FindAsync(tokenId)).ShouldNotBeNull();
    }

    [Fact]
    public async Task Handle_Should_ReturnFailure_WhenTokenExpiresExactlyNow()
    {
        // Arrange: IsExpired is "utcNow >= ExpiresOnUtc", so the boundary counts as expired
        var tokenId = Guid.NewGuid();
        var utcNow = DateTime.UtcNow;

        await using var context = CreateDbContext();
        var user = SeedUser(context, PendingEmail);
        SeedToken(context, user.Id, tokenId, utcNow);
        await context.SaveChangesAsync();

        var dateTimeProvider = Substitute.For<IDateTimeProvider>();
        dateTimeProvider.UtcNow.Returns(utcNow);

        var command = new VerifyPendingEmail.Command(user.Id, tokenId);
        var handler = new VerifyPendingEmail.Handler(context, dateTimeProvider);

        // Act
        var result = await handler.Handle(command, CancellationToken.None);

        // Assert
        result.IsFailure.ShouldBeTrue();
        result.Errors.ShouldContainThatItem(UserErrors.InvalidEmailVerificationToken);
    }

    [Fact]
    public async Task Handle_Should_ReturnFailure_WhenTokenBelongsToAnotherUser()
    {
        // Arrange
        var tokenId = Guid.NewGuid();
        var utcNow = DateTime.UtcNow;

        await using var context = CreateDbContext();
        var owner = SeedUser(context, PendingEmail);
        var otherUser = SeedUser(context, "other-pending@test.com", "other@test.com");
        SeedToken(context, owner.Id, tokenId, utcNow.AddDays(1));
        await context.SaveChangesAsync();

        var dateTimeProvider = Substitute.For<IDateTimeProvider>();
        dateTimeProvider.UtcNow.Returns(utcNow);

        // Another user presents a valid token id that isn't theirs
        var command = new VerifyPendingEmail.Command(otherUser.Id, tokenId);
        var handler = new VerifyPendingEmail.Handler(context, dateTimeProvider);

        // Act
        var result = await handler.Handle(command, CancellationToken.None);
        context.ChangeTracker.Clear();

        // Assert
        result.IsFailure.ShouldBeTrue();
        result.Errors.ShouldContainThatItem(UserErrors.InvalidEmailVerificationToken);

        // Neither user was changed and the token is still usable by its owner
        var persistedOwner = await context.Users.FindAsync(owner.Id);
        persistedOwner!.Email.ShouldBe(CurrentEmail);
        persistedOwner.PendingEmail.ShouldBe(PendingEmail);

        var persistedOther = await context.Users.FindAsync(otherUser.Id);
        persistedOther!.Email.ShouldBe("other@test.com");
        persistedOther.PendingEmail.ShouldBe("other-pending@test.com");

        (await context.EmailVerificationTokens.FindAsync(tokenId)).ShouldNotBeNull();
    }

    [Theory]
    [InlineData(null)]
    [InlineData("")]
    [InlineData("   ")]
    public async Task Handle_Should_ReturnFailure_WhenThereIsNoPendingEmail(string? pendingEmail)
    {
        // Arrange
        var tokenId = Guid.NewGuid();
        var utcNow = DateTime.UtcNow;

        await using var context = CreateDbContext();
        var user = SeedUser(context, pendingEmail);
        SeedToken(context, user.Id, tokenId, utcNow.AddDays(1));
        await context.SaveChangesAsync();

        var dateTimeProvider = Substitute.For<IDateTimeProvider>();
        dateTimeProvider.UtcNow.Returns(utcNow);

        var command = new VerifyPendingEmail.Command(user.Id, tokenId);
        var handler = new VerifyPendingEmail.Handler(context, dateTimeProvider);

        // Act
        var result = await handler.Handle(command, CancellationToken.None);
        context.ChangeTracker.Clear();

        // Assert
        result.IsFailure.ShouldBeTrue();
        result.Errors.ShouldContainThatItem(UserErrors.NoPendingEmailFound);

        // The email stays the same and the token is consumed
        var persistedUser = await context.Users.SingleAsync();
        persistedUser.Email.ShouldBe(CurrentEmail);
        (await context.EmailVerificationTokens.FindAsync(tokenId)).ShouldBeNull();
    }

    [Fact]
    public async Task Handle_Should_ReturnSuccess_WhenTokenIsValid()
    {
        // Arrange
        var tokenId = Guid.NewGuid();
        var utcNow = DateTime.UtcNow;

        await using var context = CreateDbContext();
        var user = SeedUser(context, PendingEmail);
        SeedToken(context, user.Id, tokenId, utcNow.AddDays(1));
        await context.SaveChangesAsync();

        var dateTimeProvider = Substitute.For<IDateTimeProvider>();
        dateTimeProvider.UtcNow.Returns(utcNow);

        var command = new VerifyPendingEmail.Command(user.Id, tokenId);
        var handler = new VerifyPendingEmail.Handler(context, dateTimeProvider);

        // Act
        var result = await handler.Handle(command, CancellationToken.None);
        context.ChangeTracker.Clear();

        // Assert
        result.IsSuccess.ShouldBeTrue();

        var persistedUser = await context.Users.SingleAsync();
        persistedUser.Email.ShouldBe(PendingEmail);
        persistedUser.PendingEmail.ShouldBeNull();
        persistedUser.EmailVerified.ShouldBeTrue();

        (await context.EmailVerificationTokens.FindAsync(tokenId)).ShouldBeNull();
    }

    [Fact(Skip = "Needs PostgreSQL: the handler detects the unique violation through PostgresException, SQLite raises a different exception")]
    public async Task Handle_Should_ReturnFailure_WhenPendingEmailIsAlreadyUsedByAnotherUser()
    {
        // Arrange: user A wants the address user B already owns
        var tokenId = Guid.NewGuid();
        var utcNow = DateTime.UtcNow;

        await using var context = CreateDbContext();
        var userA = SeedUser(context, OtherEmail);
        var userB = SeedUser(context, null, OtherEmail);
        SeedToken(context, userA.Id, tokenId, utcNow.AddDays(1));
        await context.SaveChangesAsync();

        var dateTimeProvider = Substitute.For<IDateTimeProvider>();
        dateTimeProvider.UtcNow.Returns(utcNow);

        var command = new VerifyPendingEmail.Command(userA.Id, tokenId);
        var handler = new VerifyPendingEmail.Handler(context, dateTimeProvider);

        // Act
        var result = await handler.Handle(command, CancellationToken.None);
        context.ChangeTracker.Clear();

        // Assert
        result.IsFailure.ShouldBeTrue();
        result.Errors.ShouldContainThatItem(UserErrors.EmailNotUnique);

        var persistedA = await context.Users.FindAsync(userA.Id);
        persistedA!.Email.ShouldBe(CurrentEmail);
        persistedA.PendingEmail.ShouldBe(OtherEmail);

        var persistedB = await context.Users.FindAsync(userB.Id);
        persistedB!.Email.ShouldBe(OtherEmail);

        // A conflict consumes the token: it can never succeed while the address is taken
        (await context.EmailVerificationTokens.FindAsync(tokenId)).ShouldBeNull();
    }

    [Fact]
    public async Task Handle_Should_ReturnSuccess_WhenAnotherUserHasADifferentEmail()
    {
        // Arrange: a second user exists, but there is no conflict
        var tokenId = Guid.NewGuid();
        var utcNow = DateTime.UtcNow;

        await using var context = CreateDbContext();
        var userA = SeedUser(context, PendingEmail);
        var userB = SeedUser(context, null, OtherEmail);
        SeedToken(context, userA.Id, tokenId, utcNow.AddDays(1));
        await context.SaveChangesAsync();

        var dateTimeProvider = Substitute.For<IDateTimeProvider>();
        dateTimeProvider.UtcNow.Returns(utcNow);

        var command = new VerifyPendingEmail.Command(userA.Id, tokenId);
        var handler = new VerifyPendingEmail.Handler(context, dateTimeProvider);

        // Act
        var result = await handler.Handle(command, CancellationToken.None);
        context.ChangeTracker.Clear();

        // Assert
        result.IsSuccess.ShouldBeTrue();

        var persistedA = await context.Users.FindAsync(userA.Id);
        persistedA!.Email.ShouldBe(PendingEmail);
        persistedA.PendingEmail.ShouldBeNull();

        var persistedB = await context.Users.FindAsync(userB.Id);
        persistedB!.Email.ShouldBe(OtherEmail);

        (await context.EmailVerificationTokens.FindAsync(tokenId)).ShouldBeNull();
    }

    [Fact(Skip = "Needs PostgreSQL: the handler detects the unique violation through PostgresException, SQLite raises a different exception")]
    public async Task Handle_Should_ReturnFailure_ForTheSecondUser_WhenTwoUsersRequestTheSameEmail()
    {
        // Arrange: both users asked for the same new address and hold valid tokens
        var tokenA = Guid.NewGuid();
        var tokenB = Guid.NewGuid();
        var utcNow = DateTime.UtcNow;

        await using var context = CreateDbContext();
        var userA = SeedUser(context, SharedPendingEmail);
        var userB = SeedUser(context, SharedPendingEmail, OtherEmail);
        SeedToken(context, userA.Id, tokenA, utcNow.AddDays(1));
        SeedToken(context, userB.Id, tokenB, utcNow.AddDays(1));
        await context.SaveChangesAsync();

        var dateTimeProvider = Substitute.For<IDateTimeProvider>();
        dateTimeProvider.UtcNow.Returns(utcNow);

        // Act: A verifies first, then B verifies the same address
        var first = await new VerifyPendingEmail.Handler(context, dateTimeProvider)
            .Handle(new VerifyPendingEmail.Command(userA.Id, tokenA), CancellationToken.None);
        context.ChangeTracker.Clear();

        var second = await new VerifyPendingEmail.Handler(context, dateTimeProvider)
            .Handle(new VerifyPendingEmail.Command(userB.Id, tokenB), CancellationToken.None);
        context.ChangeTracker.Clear();

        // Assert
        first.IsSuccess.ShouldBeTrue();
        second.IsFailure.ShouldBeTrue();
        second.Errors.ShouldContainThatItem(UserErrors.EmailNotUnique);

        var persistedA = await context.Users.FindAsync(userA.Id);
        persistedA!.Email.ShouldBe(SharedPendingEmail);
        persistedA.PendingEmail.ShouldBeNull();

        var persistedB = await context.Users.FindAsync(userB.Id);
        persistedB!.Email.ShouldBe(OtherEmail);
        persistedB.PendingEmail.ShouldBe(SharedPendingEmail);

        (await context.EmailVerificationTokens.FindAsync(tokenA)).ShouldBeNull();
        (await context.EmailVerificationTokens.FindAsync(tokenB)).ShouldBeNull();
    }

    private static void SeedToken(
        ApplicationDbContext dbContext,
        Guid userId,
        Guid tokenId,
        DateTime expiresOnUtc)
    {
        dbContext.EmailVerificationTokens.Add(new EmailVerificationToken
        {
            Id = tokenId,
            UserId = userId,
            CreatedOnUtc = DateTime.UtcNow,
            ExpiresOnUtc = expiresOnUtc,
            Type = EmailVerificationTokenType.EmailChangeVerification
        });
    }

    private static User SeedUser(
        ApplicationDbContext dbContext,
        string? pendingEmail,
        string email = CurrentEmail)
    {
        var user = User.Create(
            "test",
            "user",
            email,
            "hashed-password");

        user.VerifyEmail();

        if (!string.IsNullOrWhiteSpace(pendingEmail))
            user.RequestEmailChange(pendingEmail);

        user.ClearDomainEvents();

        dbContext.Users.Add(user);

        return user;
    }
}