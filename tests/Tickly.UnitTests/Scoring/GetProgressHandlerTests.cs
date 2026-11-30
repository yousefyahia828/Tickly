using Microsoft.Extensions.Options;
using Tickly.Api.Common;
using Tickly.Api.Database;
using Tickly.Api.Scoring;
using Tickly.Api.Scoring.Features;
using Tickly.Api.Users;
using Tickly.Api.Todos;

namespace Tickly.UnitTests.Scoring;

public sealed class GetProgressHandlerTests : BaseHandlerTest
{
    [Fact]
    public async Task Handle_Should_ReturnProgress_WithDefaults_WhenUserHasNoProgress()
    {
        // Arrange
        await using var context = CreateDbContext();
        var userId = await SeedUserAsync(context);
        await SeedTodoAsync(context, userId, completed: false);

        var options = Options.Create(new ScoringSettings
        {
            Levels = [new() { Level = 1, MinPoints = 0, MaxActiveTodos = 2 }]
        });
        var handler = new GetProgress.Handler(context, options);

        // Act
        var result = await handler.Handle(new GetProgress.Query(userId), CancellationToken.None);

        // Assert
        result.IsSuccess.ShouldBeTrue();
        result.Value.Points.ShouldBe(0);
        result.Value.Level.ShouldBe(1);
        result.Value.MaxActiveTodos.ShouldBe(2);
        result.Value.ActiveTodos.ShouldBe(1);
        result.Value.NextLevel.ShouldBeNull();
        result.Value.PointsToNextLevel.ShouldBeNull();
    }

    [Fact]
    public async Task Handle_Should_ReturnProgress_FromUserProgressRow()
    {
        // Arrange
        await using var context = CreateDbContext();
        var userId = await SeedUserAsync(context);
        await SeedUserProgressAsync(context, userId, points: 150, level: 2);
        await SeedTodoAsync(context, userId, completed: false);
        await SeedTodoAsync(context, userId, completed: false);

        var options = Options.Create(new ScoringSettings
        {
            Levels =
            [
                new() { Level = 1, MinPoints = 0, MaxActiveTodos = 2 },
                new() { Level = 2, MinPoints = 100, MaxActiveTodos = 5 },
                new() { Level = 3, MinPoints = 250, MaxActiveTodos = 10 }
            ]
        });
        var handler = new GetProgress.Handler(context, options);

        // Act
        var result = await handler.Handle(new GetProgress.Query(userId), CancellationToken.None);

        // Assert
        result.IsSuccess.ShouldBeTrue();
        result.Value.Points.ShouldBe(150);
        result.Value.Level.ShouldBe(2);
        result.Value.MaxActiveTodos.ShouldBe(5);
        result.Value.ActiveTodos.ShouldBe(2);
        result.Value.NextLevel.ShouldBe(3);
        result.Value.PointsToNextLevel.ShouldBe(100);
    }

    [Fact]
    public async Task Handle_Should_ClampPointsToNextLevel_AtZero()
    {
        // Arrange: points exceed the next level's threshold
        await using var context = CreateDbContext();
        var userId = await SeedUserAsync(context);
        await SeedUserProgressAsync(context, userId, points: 300, level: 2);

        var options = Options.Create(new ScoringSettings
        {
            Levels =
            [
                new() { Level = 1, MinPoints = 0, MaxActiveTodos = 2 },
                new() { Level = 2, MinPoints = 100, MaxActiveTodos = 5 },
                new() { Level = 3, MinPoints = 250, MaxActiveTodos = 10 }
            ]
        });
        var handler = new GetProgress.Handler(context, options);

        // Act
        var result = await handler.Handle(new GetProgress.Query(userId), CancellationToken.None);

        // Assert
        result.IsSuccess.ShouldBeTrue();
        result.Value.PointsToNextLevel.ShouldBe(0);
    }

    [Fact]
    public async Task Handle_Should_NotCountCompletedTodos_AsActive()
    {
        // Arrange
        await using var context = CreateDbContext();
        var userId = await SeedUserAsync(context);
        await SeedTodoAsync(context, userId, completed: false);
        await SeedTodoAsync(context, userId, completed: true);

        var options = Options.Create(new ScoringSettings
        {
            Levels = [new() { Level = 1, MinPoints = 0, MaxActiveTodos = 5 }]
        });
        var handler = new GetProgress.Handler(context, options);

        // Act
        var result = await handler.Handle(new GetProgress.Query(userId), CancellationToken.None);

        // Assert
        result.IsSuccess.ShouldBeTrue();
        result.Value.ActiveTodos.ShouldBe(1);
    }

    private static async Task<Guid> SeedUserAsync(ApplicationDbContext context, string email = "test@test.com")
    {
        var user = User.Create("test", "user", email, "hashed-password");
        context.Users.Add(user);
        await context.SaveChangesAsync();
        return user.Id;
    }

    // UserProgress has private setters, so the row is built by reflection
    private static async Task SeedUserProgressAsync(
        ApplicationDbContext context,
        Guid userId,
        int points,
        int level)
    {
        var progress = (UserProgress)Activator.CreateInstance(typeof(UserProgress), nonPublic: true)!;
        progress.GetType().GetProperty(nameof(UserProgress.Id))!.SetValue(progress, Guid.CreateVersion7());
        progress.GetType().GetProperty(nameof(UserProgress.UserId))!.SetValue(progress, userId);
        progress.GetType().GetProperty(nameof(UserProgress.Points))!.SetValue(progress, points);
        progress.GetType().GetProperty(nameof(UserProgress.Level))!.SetValue(progress, level);
        progress.GetType().GetProperty(nameof(UserProgress.UpdatedOnUtc))!.SetValue(progress, DateTime.UtcNow);

        context.UserProgresses.Add(progress);
        await context.SaveChangesAsync();
    }

    private static async Task SeedTodoAsync(
        ApplicationDbContext context,
        Guid userId,
        bool completed)
    {
        var now = DateTime.UtcNow;
        var todo = TodoItem.Create(
            userId, "todo", null, Priority.Medium,
            now, now.AddDays(3), 0.8, isScored: false);

        if (completed)
        {
            todo.Complete(now);
        }

        context.TodoItems.Add(todo);
        await context.SaveChangesAsync();
    }
}
