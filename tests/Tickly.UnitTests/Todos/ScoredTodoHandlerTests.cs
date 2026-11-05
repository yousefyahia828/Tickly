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
    public async Task Reopen_Should_ReturnForbidden_WhenScoredTodoIsCompleted()
    {
        await using var context = CreateDbContext();
        var user = await SeedUserAsync(context);
        var todo = await SeedTodoAsync(context, user.Id, isScored: true);
        todo.Complete(Now);
        await context.SaveChangesAsync();

        var handler = new Reopen.Handler(context, Clock(), TodoOptions());
        var result = await handler.Handle(
            new Reopen.Command(user.Id, todo.Id, null), CancellationToken.None);

        result.Errors.ShouldContainThatItem(TodoItemErrors.ScoredTodoIsLocked);
    }

    [Fact]
    public async Task Reschedule_Should_ReturnForbidden_WhenScoredTodoIsCompleted()
    {
        await using var context = CreateDbContext();
        var user = await SeedUserAsync(context);
        var todo = await SeedTodoAsync(context, user.Id, isScored: true);
        todo.Complete(Now);
        await context.SaveChangesAsync();

        var handler = new Reschedule.Handler(context, Clock(), TodoOptions());
        var result = await handler.Handle(
            new Reschedule.Command(user.Id, todo.Id, Now.AddDays(5)), CancellationToken.None);

        result.Errors.ShouldContainThatItem(TodoItemErrors.ScoredTodoIsLocked);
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
    public async Task Update_Should_ReturnForbidden_WhenTodoIsScored()
    {
        // Arrange
        await using var context = CreateDbContext();
        var user = await SeedUserAsync(context);
        var todo = await SeedTodoAsync(context, user.Id, isScored: true);

        var guard = Substitute.For<ITodoModificationGuard>();
        guard.IsLockedAsync(Arg.Any<TodoItem>(), Arg.Any<CancellationToken>())
            .Returns(true);

        var handler = new Update.Handler(context, guard);

        // Act
        var result = await handler.Handle(
            new Update.Command(user.Id, todo.Id, "changed", null, 2), CancellationToken.None);
        context.ChangeTracker.Clear();

        // Assert
        result.IsFailure.ShouldBeTrue();
        result.Errors.ShouldContainThatItem(TodoItemErrors.ScoredTodoIsLocked);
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
