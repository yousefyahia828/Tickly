using FluentValidation;

namespace Tickly.Api.Todos.Extensions;

public static class TodoValidationRules
{
    public static IRuleBuilderOptions<T, DateTime> MustBeFarEnoughFromNow<T>(
        this IRuleBuilder<T, DateTime> rule,
        IDateTimeProvider clock,
        TodoSettings settings) =>
        rule.Must(due => IsFarEnough(due, clock, settings))
            .WithMessage(Message(settings));

    // for optional dates (Reopen): null is valid
    public static IRuleBuilderOptions<T, DateTime?> MustBeFarEnoughFromNow<T>(
        this IRuleBuilder<T, DateTime?> rule,
        IDateTimeProvider clock,
        TodoSettings settings) =>
        rule.Must(due => due is null || IsFarEnough(due.Value, clock, settings))
            .WithMessage(Message(settings));

    private static bool IsFarEnough(
        DateTime due,
        IDateTimeProvider clock,
        TodoSettings settings) =>
        due >= clock.UtcNow
            .AddMinutes(settings.MinimumOverdueIntervalInMinutes)
            .AddSeconds(-settings.DueDateToleranceInSeconds);

    private static string Message(TodoSettings settings) =>
        $"Due date must be at least {settings.MinimumOverdueIntervalInMinutes} minutes from now.";
}