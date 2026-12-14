using Josephan.CQRS;
using Tickly.Api.Todos;

namespace Tickly.UnitTests.Todos;

public sealed class DueDateResolverTests
{
    private static readonly DateTime Now = new(2026, 12, 13, 10, 0, 0, DateTimeKind.Utc);
    private const int MaxMinutes = 525_600;

    private static readonly Error BothGiven = Error.Validation(
        "DueInMinutes",
        "Provide either dueOnUtc or dueInMinutes, not both.");

    private static readonly Error NeitherGiven = Error.Validation(
        "DueOnUtc",
        "Provide either dueOnUtc or dueInMinutes.");

    private static readonly Error MinutesOutOfRange = Error.Validation(
        "DueInMinutes",
        $"dueInMinutes must be between 1 and {MaxMinutes}.");

    // ---------- ResolveRequired (Create and Reschedule)

    [Fact]
    public void ResolveRequired_Should_ReturnTheDate_WhenOnlyADateIsGiven()
    {
        var due = Now.AddDays(1);

        var result = DueDateResolver.ResolveRequired(Now, due, null, MaxMinutes);

        result.IsSuccess.ShouldBeTrue();
        result.Value.ShouldBe(due);
    }

    [Theory]
    [InlineData(1)]
    [InlineData(120)]
    [InlineData(180)]
    [InlineData(240)]
    [InlineData(1440)]
    [InlineData(MaxMinutes)]
    public void ResolveRequired_Should_AddTheMinutesToNow_WhenOnlyMinutesAreGiven(int minutes)
    {
        var result = DueDateResolver.ResolveRequired(Now, null, minutes, MaxMinutes);

        result.IsSuccess.ShouldBeTrue();
        result.Value.ShouldBe(Now.AddMinutes(minutes));
    }

    // "in 5 minutes" lands on a whole minute: up to 10 seconds past the minute are dropped, more rounds up
    [Theory]
    [InlineData(0, 5)]  // already on a whole minute
    [InlineData(5, 5)]  // 5 s past the minute: dropped
    [InlineData(10, 5)] // exactly 10 s: still dropped
    [InlineData(11, 6)] // 11 s: rounds up
    [InlineData(36, 6)]
    [InlineData(59, 6)]
    public void ResolveRequired_Should_RoundTheDueTimeToAWholeMinute_WhenOnlyMinutesAreGiven(
        int secondsPastTheMinute,
        int expectedMinutesFromTheMinute)
    {
        var now = Now.AddSeconds(secondsPastTheMinute);

        var result = DueDateResolver.ResolveRequired(now, null, 5, MaxMinutes);

        result.IsSuccess.ShouldBeTrue();
        result.Value.ShouldBe(Now.AddMinutes(expectedMinutesFromTheMinute));
    }

    [Fact]
    public void ResolveRequired_Should_KeepTheExactDate_WhenADateWithSecondsIsGiven()
    {
        var due = Now.AddDays(1).AddSeconds(37);

        var result = DueDateResolver.ResolveRequired(Now.AddSeconds(36), due, null, MaxMinutes);

        result.IsSuccess.ShouldBeTrue();
        result.Value.ShouldBe(due);
    }

    [Fact]
    public void ResolveRequired_Should_Fail_WhenBothAreGiven()
    {
        var result = DueDateResolver.ResolveRequired(Now, Now.AddDays(1), 120, MaxMinutes);

        result.IsFailure.ShouldBeTrue();
        result.Errors.ShouldContainThatItem(BothGiven);
    }

    [Fact]
    public void ResolveRequired_Should_Fail_WhenNeitherIsGiven()
    {
        var result = DueDateResolver.ResolveRequired(Now, null, null, MaxMinutes);

        result.IsFailure.ShouldBeTrue();
        result.Errors.ShouldContainThatItem(NeitherGiven);
    }

    [Theory]
    [InlineData(0)]
    [InlineData(-1)]
    [InlineData(MaxMinutes + 1)]
    [InlineData(int.MinValue)]
    [InlineData(int.MaxValue)] // must be rejected before it can overflow the date
    public void ResolveRequired_Should_Fail_WhenTheMinutesAreOutOfRange(int minutes)
    {
        var result = DueDateResolver.ResolveRequired(Now, null, minutes, MaxMinutes);

        result.IsFailure.ShouldBeTrue();
        result.Errors.ShouldContainThatItem(MinutesOutOfRange);
    }

    [Fact]
    public void ResolveRequired_Should_UseTheConfiguredMaximum()
    {
        DueDateResolver.ResolveRequired(Now, null, 60, maxDueInMinutes: 60).IsSuccess.ShouldBeTrue();
        DueDateResolver.ResolveRequired(Now, null, 61, maxDueInMinutes: 60).IsFailure.ShouldBeTrue();
    }

    [Fact]
    public void ResolveRequired_Should_TreatAnUnspecifiedDateAsUtc()
    {
        var unspecified = new DateTime(2026, 12, 14, 9, 30, 0, DateTimeKind.Unspecified);

        var result = DueDateResolver.ResolveRequired(Now, unspecified, null, MaxMinutes);

        result.IsSuccess.ShouldBeTrue();
        result.Value.Kind.ShouldBe(DateTimeKind.Utc);
        result.Value.Ticks.ShouldBe(unspecified.Ticks);
    }

    [Fact]
    public void ResolveRequired_Should_ConvertALocalDateToUtc()
    {
        var local = new DateTime(2026, 12, 14, 9, 30, 0, DateTimeKind.Local);

        var result = DueDateResolver.ResolveRequired(Now, local, null, MaxMinutes);

        result.IsSuccess.ShouldBeTrue();
        result.Value.Kind.ShouldBe(DateTimeKind.Utc);
        result.Value.ShouldBe(local.ToUniversalTime());
    }

    [Fact]
    public void ResolveRequired_Should_NotJudgeADateInThePast()
    {
        // The resolver only picks the value: the minimum interval is the validator's job
        var past = Now.AddDays(-1);

        var result = DueDateResolver.ResolveRequired(Now, past, null, MaxMinutes);

        result.IsSuccess.ShouldBeTrue();
        result.Value.ShouldBe(past);
    }

    // ---------- ResolveOptional (Reopen)

    [Fact]
    public void ResolveOptional_Should_ReturnNull_WhenNeitherIsGiven()
    {
        var result = DueDateResolver.ResolveOptional(Now, null, null, MaxMinutes);

        result.IsSuccess.ShouldBeTrue();
        result.Value.ShouldBeNull();
    }

    [Fact]
    public void ResolveOptional_Should_ReturnTheDate_WhenOnlyADateIsGiven()
    {
        var due = Now.AddDays(2);

        var result = DueDateResolver.ResolveOptional(Now, due, null, MaxMinutes);

        result.IsSuccess.ShouldBeTrue();
        result.Value.ShouldBe(due);
    }

    [Fact]
    public void ResolveOptional_Should_AddTheMinutesToNow_WhenOnlyMinutesAreGiven()
    {
        var result = DueDateResolver.ResolveOptional(Now, null, 90, MaxMinutes);

        result.IsSuccess.ShouldBeTrue();
        result.Value.ShouldBe(Now.AddMinutes(90));
    }

    [Fact]
    public void ResolveOptional_Should_RoundTheDueTimeToAWholeMinute_WhenOnlyMinutesAreGiven()
    {
        var result = DueDateResolver.ResolveOptional(Now.AddSeconds(36), null, 90, MaxMinutes);

        result.IsSuccess.ShouldBeTrue();
        result.Value.ShouldBe(Now.AddMinutes(91));
    }

    [Fact]
    public void ResolveOptional_Should_Fail_WhenBothAreGiven()
    {
        var result = DueDateResolver.ResolveOptional(Now, Now.AddDays(1), 120, MaxMinutes);

        result.IsFailure.ShouldBeTrue();
        result.Errors.ShouldContainThatItem(BothGiven);
    }

    [Theory]
    [InlineData(0)]
    [InlineData(-5)]
    [InlineData(MaxMinutes + 1)]
    public void ResolveOptional_Should_Fail_WhenTheMinutesAreOutOfRange(int minutes)
    {
        var result = DueDateResolver.ResolveOptional(Now, null, minutes, MaxMinutes);

        result.IsFailure.ShouldBeTrue();
        result.Errors.ShouldContainThatItem(MinutesOutOfRange);
    }
}
