using Josephan.CQRS;
using Microsoft.Extensions.Options;
using Tickly.Api.Common;
using Tickly.Api.Database;
using Tickly.Api.Pomodoro;
using Tickly.Api.Pomodoro.Features;
using Tickly.Api.Todos;
using Tickly.Api.Users;

namespace Tickly.UnitTests.Pomodoro;

public sealed class PomodoroHandlerTests : BaseHandlerTest
{
    private static readonly DateTime Now = new(2026, 1, 1, 12, 0, 0, DateTimeKind.Utc);

    private static readonly PomodoroSettings Settings = new()
    {
        DefaultFocusMinutes = 25,
        MinimumFocusMinutes = 1,
        MaximumFocusMinutes = 180,
        BreakMinutes = 5,
        AbandonAfterMinutes = 30,
        CompleteToleranceInSeconds = 0
    };

    // ---------- Start ----------

    [Fact]
    public async Task Start_Should_CreateRunningSession()
    {
        await using var context = CreateDbContext();
        var (user, todo) = await SeedAsync(context);

        var result = await StartAsync(context, user.Id, todo.Id, Now);

        result.IsSuccess.ShouldBeTrue();
        result.Value.FocusEndsOnUtc.ShouldBe(Now.AddMinutes(25));
        (await context.PomodoroSessions.CountAsync(s => s.Status == SessionStatus.Running)).ShouldBe(1);
    }

    [Fact]
    public async Task Start_Should_Fail_WhenASessionIsAlreadyRunning()
    {
        await using var context = CreateDbContext();
        var (user, todo) = await SeedAsync(context);
        await StartSessionAsync(context, user.Id, todo.Id, Now);

        var result = await StartAsync(context, user.Id, todo.Id, Now.AddMinutes(5));

        result.IsSuccess.ShouldBeFalse();
        result.Errors.Single().Code.ShouldBe(PomodoroSessionErrors.AlreadyRunning.Code);
    }

    [Fact]
    public async Task Start_Should_Fail_WhenTheBreakIsNotOver()
    {
        await using var context = CreateDbContext();
        var (user, todo) = await SeedAsync(context);
        var session = await StartSessionAsync(context, user.Id, todo.Id, Now);
        session.Complete();
        await context.SaveChangesAsync();

        // Focus ended at +25, the break lasts until +30
        var result = await StartAsync(context, user.Id, todo.Id, Now.AddMinutes(27));

        result.IsSuccess.ShouldBeFalse();
        result.Errors.Single().Code.ShouldBe("PomodoroSession.BreakInProgress");
    }

    [Fact]
    public async Task Start_Should_Succeed_WhenTheBreakIsOver()
    {
        await using var context = CreateDbContext();
        var (user, todo) = await SeedAsync(context);
        var session = await StartSessionAsync(context, user.Id, todo.Id, Now);
        session.Complete();
        await context.SaveChangesAsync();

        var result = await StartAsync(context, user.Id, todo.Id, Now.AddMinutes(31));

        result.IsSuccess.ShouldBeTrue();
    }

    [Fact]
    public async Task Start_Should_NotLockTheUser_AfterCancel()
    {
        await using var context = CreateDbContext();
        var (user, todo) = await SeedAsync(context);
        var session = await StartSessionAsync(context, user.Id, todo.Id, Now);
        session.Cancel(Now.AddMinutes(3));
        await context.SaveChangesAsync();

        var result = await StartAsync(context, user.Id, todo.Id, Now.AddMinutes(4));

        result.IsSuccess.ShouldBeTrue();
    }

    [Fact]
    public async Task Start_Should_CloseAFinishedSessionTheJobHasNotReached_AndStillRespectItsBreak()
    {
        await using var context = CreateDbContext();
        var (user, todo) = await SeedAsync(context);
        var stale = await StartSessionAsync(context, user.Id, todo.Id, Now);

        // Focus ended at +25, the break lasts until +30. The job never ran.
        var result = await StartAsync(context, user.Id, todo.Id, Now.AddMinutes(26));
        context.ChangeTracker.Clear();

        result.IsSuccess.ShouldBeFalse();
        result.Errors.Single().Code.ShouldBe("PomodoroSession.BreakInProgress");
        (await context.PomodoroSessions.FindAsync(stale.Id))!.Status.ShouldBe(SessionStatus.Completed);
    }

    [Fact]
    public async Task Start_Should_AbandonASessionLeftForTooLong_AndLetTheUserStart()
    {
        await using var context = CreateDbContext();
        var (user, todo) = await SeedAsync(context);
        var stale = await StartSessionAsync(context, user.Id, todo.Id, Now);

        // Focus ended at +25, abandoned after +55
        var result = await StartAsync(context, user.Id, todo.Id, Now.AddMinutes(60));
        context.ChangeTracker.Clear();

        result.IsSuccess.ShouldBeTrue();
        (await context.PomodoroSessions.FindAsync(stale.Id))!.Status.ShouldBe(SessionStatus.Abandoned);
    }

    [Fact]
    public async Task Start_Should_Fail_WhenTheTodoIsCompleted()
    {
        await using var context = CreateDbContext();
        var (user, todo) = await SeedAsync(context);
        todo.Complete(Now);
        await context.SaveChangesAsync();

        var result = await StartAsync(context, user.Id, todo.Id, Now);

        result.IsSuccess.ShouldBeFalse();
        result.Errors.Single().Code.ShouldBe(PomodoroSessionErrors.TodoAlreadyCompleted.Code);
    }

    [Fact]
    public async Task Start_Should_Fail_WhenTheTodoBelongsToAnotherUser()
    {
        await using var context = CreateDbContext();
        var (_, todo) = await SeedAsync(context);
        var other = await SeedUserAsync(context, "b@test.com");

        var result = await StartAsync(context, other.Id, todo.Id, Now);

        result.IsSuccess.ShouldBeFalse();
        result.Errors.Single().Code.ShouldBe(TodoItemErrors.NotFound(todo.Id).Code);
    }

    [Fact]
    public async Task Start_Should_AllowTwoUsersToRunSessionsAtTheSameTime()
    {
        await using var context = CreateDbContext();
        var (user, todo) = await SeedAsync(context);
        var other = await SeedUserAsync(context, "b@test.com");
        var otherTodo = await SeedTodoAsync(context, other.Id);
        await StartSessionAsync(context, user.Id, todo.Id, Now);

        var result = await StartAsync(context, other.Id, otherTodo.Id, Now);

        result.IsSuccess.ShouldBeTrue();
    }

    // ---------- Complete ----------

    [Fact]
    public async Task Complete_Should_Fail_BeforeTheFocusTimeIsOver()
    {
        await using var context = CreateDbContext();
        var (user, todo) = await SeedAsync(context);
        var session = await StartSessionAsync(context, user.Id, todo.Id, Now);

        var result = await CompleteAsync(context, user.Id, session.Id, Now.AddMinutes(10));

        result.IsSuccess.ShouldBeFalse();
        result.Errors.Single().Code.ShouldBe(PomodoroSessionErrors.FocusNotOverYet.Code);
    }

    [Fact]
    public async Task Complete_Should_SetTheBreak_FromTheEndOfTheFocusTime()
    {
        await using var context = CreateDbContext();
        var (user, todo) = await SeedAsync(context);
        var session = await StartSessionAsync(context, user.Id, todo.Id, Now);

        // The user comes back 10 minutes late
        var result = await CompleteAsync(context, user.Id, session.Id, Now.AddMinutes(35));
        context.ChangeTracker.Clear();

        result.IsSuccess.ShouldBeTrue();
        var saved = (await context.PomodoroSessions.FindAsync(session.Id))!;
        saved.Status.ShouldBe(SessionStatus.Completed);
        saved.EndedOnUtc.ShouldBe(Now.AddMinutes(25));
        saved.BreakEndsOnUtc.ShouldBe(Now.AddMinutes(30));
    }

    [Fact]
    public async Task Complete_Should_Fail_WhenTheSessionIsNotRunning()
    {
        await using var context = CreateDbContext();
        var (user, todo) = await SeedAsync(context);
        var session = await StartSessionAsync(context, user.Id, todo.Id, Now);
        session.Cancel(Now.AddMinutes(1));
        await context.SaveChangesAsync();

        var result = await CompleteAsync(context, user.Id, session.Id, Now.AddMinutes(30));

        result.IsSuccess.ShouldBeFalse();
        result.Errors.Single().Code.ShouldBe(PomodoroSessionErrors.NotRunning.Code);
    }

    [Fact]
    public async Task Complete_Should_Fail_ForAnotherUsersSession()
    {
        await using var context = CreateDbContext();
        var (user, todo) = await SeedAsync(context);
        var other = await SeedUserAsync(context, "b@test.com");
        var session = await StartSessionAsync(context, user.Id, todo.Id, Now);

        var result = await CompleteAsync(context, other.Id, session.Id, Now.AddMinutes(30));

        result.IsSuccess.ShouldBeFalse();
        result.Errors.Single().Code.ShouldBe(PomodoroSessionErrors.NotFound(session.Id).Code);
    }

    // ---------- Cancel ----------

    [Fact]
    public async Task Cancel_Should_EndTheSession_WithoutABreak()
    {
        await using var context = CreateDbContext();
        var (user, todo) = await SeedAsync(context);
        var session = await StartSessionAsync(context, user.Id, todo.Id, Now);

        var result = await CancelAsync(context, user.Id, session.Id, Now.AddMinutes(5));
        context.ChangeTracker.Clear();

        result.IsSuccess.ShouldBeTrue();
        var saved = (await context.PomodoroSessions.FindAsync(session.Id))!;
        saved.Status.ShouldBe(SessionStatus.Cancelled);
        saved.BreakEndsOnUtc.ShouldBeNull();
    }

    [Fact]
    public async Task Cancel_Should_Fail_WhenTheSessionIsAlreadyFinished()
    {
        await using var context = CreateDbContext();
        var (user, todo) = await SeedAsync(context);
        var session = await StartSessionAsync(context, user.Id, todo.Id, Now);
        session.Complete();
        await context.SaveChangesAsync();

        var result = await CancelAsync(context, user.Id, session.Id, Now.AddMinutes(26));

        result.IsSuccess.ShouldBeFalse();
        result.Errors.Single().Code.ShouldBe(PomodoroSessionErrors.NotRunning.Code);
    }

    // ---------- GetCurrent ----------

    [Fact]
    public async Task GetCurrent_Should_ReportFocusing_Break_AndIdle()
    {
        await using var context = CreateDbContext();
        var (user, todo) = await SeedAsync(context);

        (await CurrentAsync(context, user.Id, Now)).State.ShouldBe(GetCurrent.Idle);

        var session = await StartSessionAsync(context, user.Id, todo.Id, Now);
        (await CurrentAsync(context, user.Id, Now.AddMinutes(10))).State.ShouldBe(GetCurrent.Focusing);

        // Focus is over, the job has not run yet
        (await CurrentAsync(context, user.Id, Now.AddMinutes(26))).State.ShouldBe(GetCurrent.Break);

        session.Complete();
        await context.SaveChangesAsync();
        (await CurrentAsync(context, user.Id, Now.AddMinutes(27))).State.ShouldBe(GetCurrent.Break);
        (await CurrentAsync(context, user.Id, Now.AddMinutes(31))).State.ShouldBe(GetCurrent.Idle);
    }

    // ---------- helpers ----------

    private static IDateTimeProvider ClockAt(DateTime utcNow)
    {
        var clock = Substitute.For<IDateTimeProvider>();
        clock.UtcNow.Returns(utcNow);
        return clock;
    }

    private static Task<Result<Start.Response>> StartAsync(
        ApplicationDbContext context, Guid userId, Guid todoId, DateTime utcNow) =>
        new Start.Handler(context, ClockAt(utcNow), Options.Create(Settings))
            .Handle(new Start.Command(userId, todoId, null), CancellationToken.None);

    private static Task<Result> CompleteAsync(
        ApplicationDbContext context, Guid userId, Guid sessionId, DateTime utcNow) =>
        new Complete.Handler(context, ClockAt(utcNow), Options.Create(Settings))
            .Handle(new Complete.Command(userId, sessionId), CancellationToken.None);

    private static Task<Result> CancelAsync(
        ApplicationDbContext context, Guid userId, Guid sessionId, DateTime utcNow) =>
        new Cancel.Handler(context, ClockAt(utcNow))
            .Handle(new Cancel.Command(userId, sessionId), CancellationToken.None);

    private static async Task<GetCurrent.Response> CurrentAsync(
        ApplicationDbContext context, Guid userId, DateTime utcNow)
    {
        var result = await new GetCurrent.Handler(context, ClockAt(utcNow), Options.Create(Settings))
            .Handle(new GetCurrent.Query(userId), CancellationToken.None);

        return result.Value;
    }

    private static async Task<PomodoroSession> StartSessionAsync(
        ApplicationDbContext context, Guid userId, Guid todoId, DateTime startedOnUtc)
    {
        var session = PomodoroSession.Start(
            userId,
            todoId,
            startedOnUtc,
            TimeSpan.FromMinutes(Settings.DefaultFocusMinutes),
            TimeSpan.FromMinutes(Settings.BreakMinutes));

        context.PomodoroSessions.Add(session);
        await context.SaveChangesAsync();

        return session;
    }

    private static async Task<(User User, TodoItem Todo)> SeedAsync(ApplicationDbContext context)
    {
        var user = await SeedUserAsync(context, "a@test.com");
        var todo = await SeedTodoAsync(context, user.Id);

        return (user, todo);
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

    private static async Task<TodoItem> SeedTodoAsync(ApplicationDbContext context, Guid userId)
    {
        var todo = TodoItem.Create(
            userId, "todo", null, Priority.Medium,
            Now, Now.AddDays(3), 0.8, false);

        context.TodoItems.Add(todo);
        await context.SaveChangesAsync();

        return todo;
    }
}
