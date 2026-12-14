using Tickly.Api.Common.Extensions;

namespace Tickly.Api.Todos;

internal static class DueDateResolver
{
    // The UI shows a due time without seconds, so "in N minutes" is moved onto a whole minute: up to this many
    // seconds past the minute are dropped, anything more rounds up to the next minute. That keeps the shown time,
    // the label and the moment the todo becomes overdue the same, and never takes more than this off the window.
    private const int RoundingGraceSeconds = 10;

    // The codes match the request fields, so the UI shows the message under the right input
    private const string DueOnUtcField = "DueOnUtc";
    private const string DueInMinutesField = "DueInMinutes";

    // Create and Reschedule: a due date is required
    public static Result<DateTime> ResolveRequired(
        DateTime utcNow,
        DateTime? dueOnUtc,
        int? dueInMinutes,
        int maxDueInMinutes)
    {
        var (value, error) = Resolve(utcNow, dueOnUtc, dueInMinutes, maxDueInMinutes);

        if (error is not null) return error;

        return value ?? (Result<DateTime>)Error.Validation(
            DueOnUtcField,
            "Provide either dueOnUtc or dueInMinutes.");
    }

    // Reopen: no due date is fine, the todo keeps its own
    public static Result<DateTime?> ResolveOptional(
        DateTime utcNow,
        DateTime? dueOnUtc,
        int? dueInMinutes,
        int maxDueInMinutes)
    {
        var (value, error) = Resolve(utcNow, dueOnUtc, dueInMinutes, maxDueInMinutes);

        if (error is not null) return error;

        return value;
    }

    private static (DateTime? Value, Error? Error) Resolve(
        DateTime utcNow,
        DateTime? dueOnUtc,
        int? dueInMinutes,
        int maxDueInMinutes)
    {
        if (dueOnUtc is not null && dueInMinutes is not null)
        {
            return (null, Error.Validation(
                DueInMinutesField,
                "Provide either dueOnUtc or dueInMinutes, not both."));
        }

        if (dueInMinutes is { } minutes)
        {
            if (minutes < 1 || minutes > maxDueInMinutes)
            {
                return (null, Error.Validation(
                    DueInMinutesField,
                    $"dueInMinutes must be between 1 and {maxDueInMinutes}."));
            }

            return (ToWholeMinute(utcNow.AddMinutes(minutes)), null);
        }

        return (dueOnUtc?.AsUtc(), null);
    }

    private static DateTime ToWholeMinute(DateTime due)
    {
        var shifted = due.AddSeconds(-RoundingGraceSeconds);
        var pastTheMinute = shifted.Ticks % TimeSpan.TicksPerMinute;

        return pastTheMinute == 0
            ? shifted
            : shifted.AddTicks(TimeSpan.TicksPerMinute - pastTheMinute);
    }
}