using Microsoft.Extensions.Options;
using Tickly.Api.Common;
using Tickly.Api.Scoring;
using Tickly.Api.Todos;
using Tickly.Api.Todos.Features;

namespace Tickly.UnitTests.Todos;

public sealed class CreateValidatorTests
{
    private static readonly DateTime Now = new(2026, 12, 5, 12, 0, 0, DateTimeKind.Utc);

    private const int FiveMinutes = 5 * 60;
    private const int SixHours = 6 * 3600;

    // Plain todo: 5 minutes minus the 30 second grace
    [Theory]
    [InlineData(FiveMinutes, true)]
    [InlineData(FiveMinutes - 30, true)]
    [InlineData(FiveMinutes - 31, false)]
    [InlineData(60, false)]
    public void Validator_Should_ApplyTheMinimumIntervalAndItsTolerance_ToPlainTodos(
        int secondsFromNow,
        bool expectedValid)
    {
        var result = CreateValidator().Validate(CreateCommand(secondsFromNow, isScored: false));

        result.IsValid.ShouldBe(expectedValid);
    }

    // Scored todo: 6 hours minus the 5 minute grace
    [Theory]
    [InlineData(SixHours, true)]
    [InlineData(SixHours - 300, true)]
    [InlineData(SixHours - 301, false)]
    [InlineData(3600, false)]
    public void Validator_Should_ApplyTheScoredWindowAndItsTolerance_ToScoredTodos(
        int secondsFromNow,
        bool expectedValid)
    {
        var result = CreateValidator().Validate(CreateCommand(secondsFromNow, isScored: true));

        result.IsValid.ShouldBe(expectedValid);
    }

    [Fact]
    public void Validator_Should_NotApplyTheScoredWindow_ToPlainTodos()
    {
        var result = CreateValidator().Validate(CreateCommand(3600, isScored: false));

        result.IsValid.ShouldBeTrue();
    }

    [Fact]
    public void Validator_Should_StillApplyTheScoredWindow_WhenTheToleranceIsZero()
    {
        var validator = CreateValidator(scoredToleranceInSeconds: 0);

        validator.Validate(CreateCommand(SixHours, isScored: true)).IsValid.ShouldBeTrue();
        validator.Validate(CreateCommand(SixHours - 1, isScored: true)).IsValid.ShouldBeFalse();
    }

    private static Create.Command CreateCommand(int secondsFromNow, bool isScored) =>
        new(Guid.NewGuid(), "title", null, 1, Now.AddSeconds(secondsFromNow), isScored);

    private static Create.Validator CreateValidator(int scoredToleranceInSeconds = 300)
    {
        var clock = Substitute.For<IDateTimeProvider>();
        clock.UtcNow.Returns(Now);

        var todoSettings = Options.Create(new TodoSettings
        {
            MinimumOverdueIntervalInMinutes = 5,
            DueDateToleranceInSeconds = 30,
            ScoredDueDateToleranceInSeconds = scoredToleranceInSeconds,
            ReminderThreshold = 0.8
        });

        var scoringSettings = Options.Create(new ScoringSettings
        {
            ScoredMinimumDueWindowHours = 6
        });

        return new Create.Validator(clock, todoSettings, scoringSettings);
    }
}
