using Tickly.Api.Database;
using Tickly.Api.Scoring;
using Tickly.Api.Todos;
using Tickly.Api.Todos.Features;
using Tickly.Api.Users;

namespace Tickly.UnitTests.Todos;

public sealed class ClearCompletedHandlerTests : BaseHandlerTest
{
    private static readonly DateTime Now = DateTime.UtcNow;

    [Fact]
    public async Task Handle_Should_DeleteCompletedTodos_WhenTheyAreNotScored()
    {
        await using var context = CreateDbContext();
        var user = await SeedUserAsync(context, "a@test.com");
        var done = await SeedTodoAsync(context, user.Id, isScored: false, completed: true);

        var result = await Clear(context, user.Id);
        context.ChangeTracker.Clear();

        result.DeletedCount.ShouldBe(1);
        result.SkippedCount.ShouldBe(0);
        (await context.TodoItems.FindAsync(done.Id)).ShouldBeNull();
    }

    [Fact]
    public async Task Handle_Should_DeleteScoredTodos_WhenTheirPointsAreRecorded()
    {
        await using var context = CreateDbContext();
        var user = await SeedUserAsync(context, "a@test.com");
        var done = await SeedTodoAsync(context, user.Id, isScored: true, completed: true);
        await SettleAsync(context, done);

        var result = await Clear(context, user.Id);
        context.ChangeTracker.Clear();

        result.DeletedCount.ShouldBe(1);
        result.SkippedCount.ShouldBe(0);
        (await context.TodoItems.FindAsync(done.Id)).ShouldBeNull();
        // The points the user already earned stay in the ledger
        (await context.ScoreEvents.CountAsync()).ShouldBe(1);
    }

    [Fact]
    public async Task Handle_Should_SkipScoredTodos_WhenTheirPointsAreNotRecordedYet()
    {
        await using var context = CreateDbContext();
        var user = await SeedUserAsync(context, "a@test.com");
        var unsettled = await SeedTodoAsync(context, user.Id, isScored: true, completed: true);

        var result = await Clear(context, user.Id);
        context.ChangeTracker.Clear();

        result.DeletedCount.ShouldBe(0);
        result.SkippedCount.ShouldBe(1);
        (await context.TodoItems.FindAsync(unsettled.Id)).ShouldNotBeNull();
    }

    [Fact]
    public async Task Handle_Should_NotTouchActiveTodos()
    {
        await using var context = CreateDbContext();
        var user = await SeedUserAsync(context, "a@test.com");
        var active = await SeedTodoAsync(context, user.Id, isScored: false, completed: false);

        var result = await Clear(context, user.Id);
        context.ChangeTracker.Clear();

        result.DeletedCount.ShouldBe(0);
        result.SkippedCount.ShouldBe(0);
        (await context.TodoItems.FindAsync(active.Id)).ShouldNotBeNull();
    }

    [Fact]
    public async Task Handle_Should_NotTouchTodosOfOtherUsers()
    {
        await using var context = CreateDbContext();
        var user = await SeedUserAsync(context, "a@test.com");
        var other = await SeedUserAsync(context, "b@test.com");
        var othersDone = await SeedTodoAsync(context, other.Id, isScored: false, completed: true);

        var result = await Clear(context, user.Id);
        context.ChangeTracker.Clear();

        result.DeletedCount.ShouldBe(0);
        (await context.TodoItems.FindAsync(othersDone.Id)).ShouldNotBeNull();
    }

    private static async Task<ClearCompleted.Response> Clear(ApplicationDbContext context, Guid userId)
    {
        var result = await new ClearCompleted.Handler(context, new TodoModificationGuard(context))
            .Handle(new ClearCompleted.Command(userId), CancellationToken.None);

        return result.Value;
    }

    private static async Task<User> SeedUserAsync(ApplicationDbContext context, string email)
    {
        var user = User.Create("test", "user", email, "hashed-password");
        user.VerifyEmail();
        user.ClearDomainEvents();

        context.Users.Add(user);
        await context.SaveChangesAsync();

        return user;
    }

    private static async Task<TodoItem> SeedTodoAsync(
        ApplicationDbContext context,
        Guid userId,
        bool isScored,
        bool completed)
    {
        var todo = TodoItem.Create(
            userId, "todo", null, Priority.Medium,
            Now, Now.AddDays(3), 0.8, isScored);

        if (completed)
        {
            todo.Complete(Now);
        }

        context.TodoItems.Add(todo);
        await context.SaveChangesAsync();

        return todo;
    }

    // ScoreEvent is append-only with private setters, so the ledger row is built by reflection
    private static async Task SettleAsync(ApplicationDbContext context, TodoItem todo)
    {
        var scoreEvent = (ScoreEvent)Activator.CreateInstance(typeof(ScoreEvent), nonPublic: true)!;
        Set(scoreEvent, nameof(ScoreEvent.Id), Guid.NewGuid());
        Set(scoreEvent, nameof(ScoreEvent.UserId), todo.UserId);
        Set(scoreEvent, nameof(ScoreEvent.TodoItemId), todo.Id);
        Set(scoreEvent, nameof(ScoreEvent.Type), ScoreEventTypes.TodoCompleted);
        Set(scoreEvent, nameof(ScoreEvent.Points), 10);
        Set(scoreEvent, nameof(ScoreEvent.Description), "Completed a todo");
        Set(scoreEvent, nameof(ScoreEvent.CreatedOnUtc), Now);

        context.ScoreEvents.Add(scoreEvent);
        await context.SaveChangesAsync();
    }

    private static void Set(object target, string property, object value) =>
        target.GetType().GetProperty(property)!.SetValue(target, value);
}
