using Microsoft.Extensions.Options;
using Tickly.Api.Common;
using Tickly.Api.Database;
using Tickly.Api.Scoring;
using Tickly.Api.Todos;
using Tickly.Api.Todos.Features;
using Tickly.Api.Users;

namespace Tickly.UnitTests.Todos;

public sealed class ScoredTodoHandlerTests : BaseHandlerTest
{
    private static readonly DateTime Now = DateTime.UtcNow;

    [Fact]
    public async Task Reopen_Should_ReturnPointsNotRecordedYet_WhenScoredTodoIsCompletedButNotSettled()
    {
        await using var context = CreateDbContext();
        var user = await SeedUserAsync(context);
        var todo = await SeedCompletedTodoAsync(context, user.Id, isScored: true);

        var handler = CreateReopenHandler(context, LockedGuard());
        var result = await handler.Handle(
            new Reopen.Command(user.Id, todo.Id, null), CancellationToken.None);
        context.ChangeTracker.Clear();

        result.Errors.ShouldContainThatItem(TodoItemErrors.PointsNotRecordedYet);
        (await context.TodoItems.FindAsync(todo.Id))!.IsCompleted.ShouldBeTrue();
    }

    [Fact]
    public async Task Reopen_Should_Succeed_WhenScoredTodoIsSettled()
    {
        await using var context = CreateDbContext();
        var user = await SeedUserAsync(context);
        var todo = await SeedCompletedTodoAsync(context, user.Id, isScored: true);

        var handler = CreateReopenHandler(context, UnlockedGuard());
        var result = await handler.Handle(
            new Reopen.Command(user.Id, todo.Id, null), CancellationToken.None);
        context.ChangeTracker.Clear();

        result.IsSuccess.ShouldBeTrue();
        (await context.TodoItems.FindAsync(todo.Id))!.IsCompleted.ShouldBeFalse();
    }

    [Fact]
    public async Task Reopen_Should_ReturnLimitReached_WhenActiveTodosReachTheLevelLimit()
    {
        // Arrange: one active todo and a limit of one, so reopening a settled scored todo would exceed it
        await using var context = CreateDbContext();
        var user = await SeedUserAsync(context);
        await SeedTodoAsync(context, user.Id, isScored: false);
        var done = await SeedCompletedTodoAsync(context, user.Id, isScored: true);

        var handler = CreateReopenHandler(context, UnlockedGuard(), maxActiveTodos: 1);
        var result = await handler.Handle(
            new Reopen.Command(user.Id, done.Id, null), CancellationToken.None);
        context.ChangeTracker.Clear();

        result.Errors.ShouldContainThatItem(TodoItemErrors.LimitReached);
        (await context.TodoItems.FindAsync(done.Id))!.IsCompleted.ShouldBeTrue();
    }

    [Fact]
    public async Task Reschedule_Should_ReturnForbidden_WhenScoredTodoIsActive()
    {
        await using var context = CreateDbContext();
        var user = await SeedUserAsync(context);
        var todo = await SeedTodoAsync(context, user.Id, isScored: true);

        var handler = new Reschedule.Handler(context, LockedGuard(), Clock(), TodoOptions());
        var result = await handler.Handle(
            new Reschedule.Command(user.Id, todo.Id, Now.AddDays(5)), CancellationToken.None);

        result.Errors.ShouldContainThatItem(TodoItemErrors.ScoredTodoIsLocked);
    }

    [Fact]
    public async Task Reschedule_Should_ReturnConflict_WhenTodoIsCompleted()
    {
        // Arrange: a completed todo has to go through Reopen, which also checks the active limit
        await using var context = CreateDbContext();
        var user = await SeedUserAsync(context);
        var todo = await SeedCompletedTodoAsync(context, user.Id, isScored: false);

        var handler = new Reschedule.Handler(context, UnlockedGuard(), Clock(), TodoOptions());
        var result = await handler.Handle(
            new Reschedule.Command(user.Id, todo.Id, Now.AddDays(5)), CancellationToken.None);
        context.ChangeTracker.Clear();

        result.Errors.ShouldContainThatItem(TodoItemErrors.CompletedUseReopen);
        (await context.TodoItems.FindAsync(todo.Id))!.IsCompleted.ShouldBeTrue();
    }

    [Fact]
    public async Task Reschedule_Should_Succeed_WhenTodoIsNotScored()
    {
        await using var context = CreateDbContext();
        var user = await SeedUserAsync(context);
        var todo = await SeedTodoAsync(context, user.Id, isScored: false);
        var due = Now.AddDays(5);

        var handler = new Reschedule.Handler(context, UnlockedGuard(), Clock(), TodoOptions());
        var result = await handler.Handle(
            new Reschedule.Command(user.Id, todo.Id, due), CancellationToken.None);
        context.ChangeTracker.Clear();

        result.IsSuccess.ShouldBeTrue();
        (await context.TodoItems.FindAsync(todo.Id))!.DueOnUtc.ShouldBe(due);
    }

    [Fact]
    public async Task ChangePriority_Should_ReturnForbidden_WhenScoredTodoIsActive()
    {
        await using var context = CreateDbContext();
        var user = await SeedUserAsync(context);
        var todo = await SeedTodoAsync(context, user.Id, isScored: true);

        var handler = new ChangePriority.Handler(context, LockedGuard());
        var result = await handler.Handle(
            new ChangePriority.Command(user.Id, todo.Id, 2), CancellationToken.None);
        context.ChangeTracker.Clear();

        result.Errors.ShouldContainThatItem(TodoItemErrors.ScoredTodoIsLocked);
        (await context.TodoItems.FindAsync(todo.Id))!.Priority.ShouldBe(Priority.Medium);
    }

    [Fact]
    public async Task ChangePriority_Should_ReturnPointsNotRecordedYet_WhenScoredTodoIsCompletedButNotSettled()
    {
        await using var context = CreateDbContext();
        var user = await SeedUserAsync(context);
        var todo = await SeedCompletedTodoAsync(context, user.Id, isScored: true);

        var handler = new ChangePriority.Handler(context, LockedGuard());
        var result = await handler.Handle(
            new ChangePriority.Command(user.Id, todo.Id, 2), CancellationToken.None);

        result.Errors.ShouldContainThatItem(TodoItemErrors.PointsNotRecordedYet);
    }

    [Fact]
    public async Task ChangePriority_Should_Succeed_WhenScoredTodoIsSettled()
    {
        await using var context = CreateDbContext();
        var user = await SeedUserAsync(context);
        var todo = await SeedCompletedTodoAsync(context, user.Id, isScored: true);

        var handler = new ChangePriority.Handler(context, UnlockedGuard());
        var result = await handler.Handle(
            new ChangePriority.Command(user.Id, todo.Id, 2), CancellationToken.None);
        context.ChangeTracker.Clear();

        result.IsSuccess.ShouldBeTrue();
        (await context.TodoItems.FindAsync(todo.Id))!.Priority.ShouldBe(Priority.High);
    }

    [Fact]
    public async Task ChangePriority_Should_Succeed_WhenTodoIsNotScored()
    {
        // The guard is only consulted for scored todos
        await using var context = CreateDbContext();
        var user = await SeedUserAsync(context);
        var todo = await SeedTodoAsync(context, user.Id, isScored: false);

        var handler = new ChangePriority.Handler(context, LockedGuard());
        var result = await handler.Handle(
            new ChangePriority.Command(user.Id, todo.Id, 0), CancellationToken.None);
        context.ChangeTracker.Clear();

        result.IsSuccess.ShouldBeTrue();
        (await context.TodoItems.FindAsync(todo.Id))!.Priority.ShouldBe(Priority.Low);
    }

    [Fact]
    public void ChangePriority_Validator_Should_Reject_AnIndexOutsideTheEnum()
    {
        var validator = new ChangePriority.Validator();
        var userId = Guid.NewGuid();
        var todoId = Guid.NewGuid();

        validator.Validate(new ChangePriority.Command(userId, todoId, 3)).IsValid.ShouldBeFalse();
        validator.Validate(new ChangePriority.Command(userId, todoId, -1)).IsValid.ShouldBeFalse();
        validator.Validate(new ChangePriority.Command(userId, todoId, 2)).IsValid.ShouldBeTrue();
    }

    [Fact]
    public async Task Delete_Should_ReturnForbidden_WhenTodoIsScored()
    {
        // Arrange
        await using var context = CreateDbContext();
        var user = await SeedUserAsync(context);
        var todo = await SeedTodoAsync(context, user.Id, isScored: true);

        var guard = Substitute.For<ITodoModificationGuard>();
        guard.IsLockedAsync(Arg.Any<TodoItem>(), Arg.Any<CancellationToken>())
            .Returns(true);

        var handler = new Delete.Handler(context, guard);

        // Act
        var result = await handler.Handle(
            new Delete.Command(user.Id, todo.Id), CancellationToken.None);
        context.ChangeTracker.Clear();

        // Assert
        result.IsFailure.ShouldBeTrue();
        result.Errors.ShouldContainThatItem(TodoItemErrors.ScoredTodoIsLocked);
        (await context.TodoItems.FindAsync(todo.Id)).ShouldNotBeNull();
    }

    [Fact]
    public async Task Delete_Should_Succeed_WhenTodoIsNotScored()
    {
        // Arrange
        await using var context = CreateDbContext();
        var user = await SeedUserAsync(context);
        var todo = await SeedTodoAsync(context, user.Id, isScored: false);

        var handler = new Delete.Handler(context, Substitute.For<ITodoModificationGuard>());

        // Act
        var result = await handler.Handle(
            new Delete.Command(user.Id, todo.Id), CancellationToken.None);
        context.ChangeTracker.Clear();

        // Assert
        result.IsSuccess.ShouldBeTrue();
        (await context.TodoItems.FindAsync(todo.Id)).ShouldBeNull();
    }

    [Fact]
    public async Task Update_Should_ChangeTitleAndDescription_WhenTodoIsScoredAndActive()
    {
        // Title and description never affect the points, so they are never locked
        await using var context = CreateDbContext();
        var user = await SeedUserAsync(context);
        var todo = await SeedTodoAsync(context, user.Id, isScored: true);

        var handler = new Update.Handler(context);
        var result = await handler.Handle(
            new Update.Command(user.Id, todo.Id, "  changed  ", "notes"), CancellationToken.None);
        context.ChangeTracker.Clear();

        result.IsSuccess.ShouldBeTrue();
        var saved = (await context.TodoItems.FindAsync(todo.Id))!;
        saved.Title.ShouldBe("changed");
        saved.Description.ShouldBe("notes");
        saved.Priority.ShouldBe(Priority.Medium);
    }

    [Theory]
    [InlineData(null)]
    [InlineData("   ")]
    public async Task Update_Should_KeepTheTitle_WhenTitleIsBlank(string? title)
    {
        await using var context = CreateDbContext();
        var user = await SeedUserAsync(context);
        var todo = await SeedTodoAsync(context, user.Id, isScored: false);

        var handler = new Update.Handler(context);
        var result = await handler.Handle(
            new Update.Command(user.Id, todo.Id, title, "notes"), CancellationToken.None);
        context.ChangeTracker.Clear();

        result.IsSuccess.ShouldBeTrue();
        (await context.TodoItems.FindAsync(todo.Id))!.Title.ShouldBe("todo");
    }

    [Fact]
    public async Task Create_Should_ReturnLimitReached_WhenActiveTodosReachTheLevelLimit()
    {
        // Arrange: level 1 allows 2 active todos
        await using var context = CreateDbContext();
        var user = await SeedUserAsync(context);
        await SeedTodoAsync(context, user.Id, isScored: false);
        await SeedTodoAsync(context, user.Id, isScored: false);

        var handler = CreateHandler(context, maxActiveTodos: 2);
        var command = new Create.Command(user.Id, "third", null, 1, Now.AddDays(1), false);

        // Act
        var result = await handler.Handle(command, CancellationToken.None);

        // Assert
        result.IsFailure.ShouldBeTrue();
        result.Errors.ShouldContainThatItem(TodoItemErrors.LimitReached);
    }

    [Fact]
    public async Task Create_Should_Succeed_WhenCompletedTodosFreeASlot()
    {
        // Arrange: two todos, one of them completed, limit of 2
        await using var context = CreateDbContext();
        var user = await SeedUserAsync(context);
        await SeedTodoAsync(context, user.Id, isScored: false);
        var done = await SeedTodoAsync(context, user.Id, isScored: false);
        done.Complete(Now);
        await context.SaveChangesAsync();

        var handler = CreateHandler(context, maxActiveTodos: 2);
        var command = new Create.Command(user.Id, "third", null, 1, Now.AddDays(1), false);

        // Act
        var result = await handler.Handle(command, CancellationToken.None);

        // Assert
        result.IsSuccess.ShouldBeTrue();
    }

    private static Create.Handler CreateHandler(ApplicationDbContext context, int maxActiveTodos)
    {
        var dateTimeProvider = Substitute.For<IDateTimeProvider>();
        dateTimeProvider.UtcNow.Returns(Now);

        var todoSettings = Options.Create(new TodoSettings
        {
            MinimumOverdueIntervalInMinutes = 5,
            DueDateToleranceInSeconds = 30,
            ReminderThreshold = 0.8
        });

        var scoringSettings = Options.Create(new ScoringSettings
        {
            ScoredMinimumDueWindowHours = 24,
            Levels = [new() { Level = 1, MinPoints = 0, MaxActiveTodos = maxActiveTodos }]
        });

        return new Create.Handler(context, dateTimeProvider, todoSettings, scoringSettings);
    }

    private static ITodoModificationGuard LockedGuard() => GuardReturning(true);

    private static ITodoModificationGuard UnlockedGuard() => GuardReturning(false);

    private static ITodoModificationGuard GuardReturning(bool locked)
    {
        var guard = Substitute.For<ITodoModificationGuard>();
        guard.IsLockedAsync(Arg.Any<TodoItem>(), Arg.Any<CancellationToken>())
            .Returns(locked);
        return guard;
    }

    private static Reopen.Handler CreateReopenHandler(
        ApplicationDbContext context,
        ITodoModificationGuard guard,
        int maxActiveTodos = 5)
    {
        var scoringSettings = Options.Create(new ScoringSettings
        {
            ScoredMinimumDueWindowHours = 24,
            Levels = [new() { Level = 1, MinPoints = 0, MaxActiveTodos = maxActiveTodos }]
        });

        return new Reopen.Handler(context, guard, Clock(), TodoOptions(), scoringSettings);
    }

    private static async Task<TodoItem> SeedCompletedTodoAsync(
        ApplicationDbContext context,
        Guid userId,
        bool isScored)
    {
        var todo = await SeedTodoAsync(context, userId, isScored);
        todo.Complete(Now);
        await context.SaveChangesAsync();

        return todo;
    }

    private static async Task<User> SeedUserAsync(ApplicationDbContext context)
    {
        var user = User.Create("test", "user", "test@test.com", "hashed-password");
        user.VerifyEmail();
        user.ClearDomainEvents();

        context.Users.Add(user);
        await context.SaveChangesAsync();

        return user;
    }

    private static async Task<TodoItem> SeedTodoAsync(
        ApplicationDbContext context,
        Guid userId,
        bool isScored)
    {
        var todo = TodoItem.Create(
            userId, "todo", null, Priority.Medium,
            Now, Now.AddDays(3), 0.8, isScored);

        context.TodoItems.Add(todo);
        await context.SaveChangesAsync();

        return todo;
    }

    private static IDateTimeProvider Clock()
    {
        var clock = Substitute.For<IDateTimeProvider>();
        clock.UtcNow.Returns(Now);
        return clock;
    }

    private static IOptions<TodoSettings> TodoOptions() => Options.Create(new TodoSettings
    {
        MinimumOverdueIntervalInMinutes = 5,
        DueDateToleranceInSeconds = 30,
        ReminderThreshold = 0.8
    });
}
