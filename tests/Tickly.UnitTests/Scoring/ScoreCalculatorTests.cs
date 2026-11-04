using Tickly.Api.Scoring;
using Tickly.Api.Todos;

namespace Tickly.UnitTests.Scoring;

public sealed class ScoreCalculatorTests
{
    private static readonly DateTime Created = new(2026, 11, 1, 12, 0, 0, DateTimeKind.Utc);

    private static readonly ScoringSettings Settings = new()
    {
        ScoredMinimumDueWindowHours = 24,
        MinimumAgeToEarnPointsInMinutes = 60,
        LowPoints = 10,
        MediumPoints = 20,
        HighPoints = 30,
        LateCompletionRatio = 0.5,
        MaxEarlyBonusRatio = 1.0,
        OverduePenaltyRatio = 0.5,
        Levels =
        [
            new() { Level = 1, MinPoints = 0, MaxActiveTodos = 10 },
            new() { Level = 2, MinPoints = 100, MaxActiveTodos = 20 },
            new() { Level = 3, MinPoints = 300, MaxActiveTodos = 35 }
        ]
    };

    // A scored todo with a 10 day window, completed `after` the time it was created
    private static TodoItem CompletedAfter(Priority priority, TimeSpan after)
    {
        var todo = TodoItem.Create(
            Guid.NewGuid(), "scored", null, priority,
            Created, Created.AddDays(10), 0.8, isScored: true);

        todo.Complete(Created + after);
        return todo;
    }

    [Fact]
    public void CompletionPoints_Should_GiveAlmostDoubleBase_WhenCompletedRightAfterTheMinimumAge()
    {
        var todo = CompletedAfter(Priority.Medium, TimeSpan.FromHours(1));

        ScoreCalculator.CompletionPoints(todo, Settings).ShouldBe(40);
    }

    [Fact]
    public void CompletionPoints_Should_GiveHalfTheBonus_WhenCompletedHalfwayThroughTheWindow()
    {
        var todo = CompletedAfter(Priority.Medium, TimeSpan.FromDays(5));

        ScoreCalculator.CompletionPoints(todo, Settings).ShouldBe(30);
    }

    [Fact]
    public void CompletionPoints_Should_GiveBasePoints_WhenCompletedOnTheDueDate()
    {
        var todo = CompletedAfter(Priority.Medium, TimeSpan.FromDays(10));

        ScoreCalculator.CompletionPoints(todo, Settings).ShouldBe(20);
    }

    [Fact]
    public void CompletionPoints_Should_GiveAFractionOfBase_WhenCompletedLate()
    {
        var todo = CompletedAfter(Priority.Medium, TimeSpan.FromDays(10).Add(TimeSpan.FromHours(1)));

        ScoreCalculator.CompletionPoints(todo, Settings).ShouldBe(10);
    }

    [Fact]
    public void CompletionPoints_Should_BeZero_WhenCompletedBeforeTheMinimumAge()
    {
        var todo = CompletedAfter(Priority.High, TimeSpan.FromMinutes(30));

        ScoreCalculator.CompletionPoints(todo, Settings).ShouldBe(0);
    }

    [Theory]
    [InlineData(Priority.Low, -5)]
    [InlineData(Priority.Medium, -10)]
    [InlineData(Priority.High, -15)]
    public void OverduePenalty_Should_BeHalfOfTheBasePoints(Priority priority, int expected)
    {
        var todo = CompletedAfter(priority, TimeSpan.FromDays(1));

        ScoreCalculator.OverduePenalty(todo, Settings).ShouldBe(expected);
    }

    [Theory]
    [InlineData(0, 1)]
    [InlineData(99, 1)]
    [InlineData(100, 2)]
    [InlineData(299, 2)]
    [InlineData(300, 3)]
    [InlineData(5000, 3)]
    public void LevelFor_Should_UseTheHighestLevelReached(int points, int expectedLevel)
    {
        ScoreCalculator.LevelFor(points, Settings.Levels).ShouldBe(expectedLevel);
    }

    [Theory]
    [InlineData(0, 10)]
    [InlineData(1, 10)]
    [InlineData(2, 20)]
    [InlineData(3, 35)]
    [InlineData(9, 35)]
    public void MaxActiveTodosFor_Should_FollowTheLevelTable(int level, int expectedLimit)
    {
        ScoreCalculator.MaxActiveTodosFor(level, Settings.Levels).ShouldBe(expectedLimit);
    }
}
