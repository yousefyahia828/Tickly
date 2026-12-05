using System.ComponentModel.DataAnnotations;
using Tickly.Api.Scoring;

namespace Tickly.UnitTests.Scoring;

public sealed class DailyReductionTests
{
    // 5 -> 50%, 10 -> 25%: completions 1-5 earn full points, 6-10 half, the rest a quarter
    private static readonly List<DailyReductionTier> Tiers =
    [
        new() { AfterCompletions = 5, PointsRatio = 0.5 },
        new() { AfterCompletions = 10, PointsRatio = 0.25 }
    ];

    [Theory]
    [InlineData(0, 1.0)]
    [InlineData(4, 1.0)]   // the 5th completion of the day is still full
    [InlineData(5, 0.5)]   // the 6th is the first reduced one
    [InlineData(9, 0.5)]
    [InlineData(10, 0.25)] // the 11th
    [InlineData(40, 0.25)]
    public void DailyRatio_Should_FollowTheTiers(int completionsToday, double expected)
    {
        ScoreCalculator.DailyRatio(completionsToday, Tiers).ShouldBe(expected);
    }

    [Fact]
    public void DailyRatio_Should_BeFull_WhenThereAreNoTiers()
    {
        ScoreCalculator.DailyRatio(100, []).ShouldBe(1.0);
    }

    [Fact]
    public void DailyRatio_Should_NotDependOnTheOrderOfTheTiers()
    {
        List<DailyReductionTier> reversed = [Tiers[1], Tiers[0]];

        ScoreCalculator.DailyRatio(7, reversed).ShouldBe(0.5);
    }

    [Theory]
    [InlineData(30, 1.0, 30)]
    [InlineData(30, 0.5, 15)]
    [InlineData(30, 0.25, 8)]  // 7.5 rounds away from zero
    [InlineData(10, 0.25, 3)]  // 2.5 rounds up
    [InlineData(1, 0.25, 1)]   // never below 1 while something was earned
    [InlineData(0, 0.5, 0)]    // nothing earned stays nothing
    [InlineData(-15, 0.5, -15)] // penalties are not reduced
    public void ApplyDailyRatio_Should_ReduceButKeepAtLeastOnePoint(int points, double ratio, int expected)
    {
        ScoreCalculator.ApplyDailyRatio(points, ratio).ShouldBe(expected);
    }

    [Fact]
    public void Settings_Should_BeValid_WithoutTiers()
    {
        Validate(new ScoringSettings { Levels = ValidLevels() }).ShouldBeEmpty();
    }

    [Fact]
    public void Settings_Should_BeValid_WithIncreasingStricterTiers()
    {
        Validate(new ScoringSettings { Levels = ValidLevels(), DailyReductionTiers = Tiers }).ShouldBeEmpty();
    }

    [Fact]
    public void Settings_Should_BeInvalid_WhenARatioIsNotBetweenZeroAndOne()
    {
        var settings = new ScoringSettings
        {
            Levels = ValidLevels(),
            DailyReductionTiers = [new() { AfterCompletions = 5, PointsRatio = 1.0 }]
        };

        Validate(settings).ShouldNotBeEmpty();
    }

    [Fact]
    public void Settings_Should_BeInvalid_WhenATierStartsAtZeroCompletions()
    {
        var settings = new ScoringSettings
        {
            Levels = ValidLevels(),
            DailyReductionTiers = [new() { AfterCompletions = 0, PointsRatio = 0.5 }]
        };

        Validate(settings).ShouldNotBeEmpty();
    }

    [Fact]
    public void Settings_Should_BeInvalid_WhenTiersDoNotGetStricter()
    {
        var settings = new ScoringSettings
        {
            Levels = ValidLevels(),
            DailyReductionTiers =
            [
                new() { AfterCompletions = 5, PointsRatio = 0.25 },
                new() { AfterCompletions = 10, PointsRatio = 0.5 }
            ]
        };

        Validate(settings).ShouldNotBeEmpty();
    }

    [Fact]
    public void Settings_Should_BeInvalid_WhenTiersAreNotInIncreasingOrder()
    {
        var settings = new ScoringSettings
        {
            Levels = ValidLevels(),
            DailyReductionTiers =
            [
                new() { AfterCompletions = 10, PointsRatio = 0.5 },
                new() { AfterCompletions = 5, PointsRatio = 0.25 }
            ]
        };

        Validate(settings).ShouldNotBeEmpty();
    }

    private static List<LevelDefinition> ValidLevels() =>
        [new() { Level = 1, MinPoints = 0, MaxActiveTodos = 10 }];

    private static List<ValidationResult> Validate(ScoringSettings settings) =>
        settings.Validate(new ValidationContext(settings)).ToList();
}
