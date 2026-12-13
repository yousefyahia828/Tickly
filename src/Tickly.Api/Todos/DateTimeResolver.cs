using Tickly.Api.Common.Extensions;

namespace Tickly.Api.Todos;

internal static class DueDateResolver
{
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

            return (utcNow.AddMinutes(minutes), null);
        }

        return (dueOnUtc?.AsUtc(), null);
    }
}