using Microsoft.Extensions.Options;

namespace Tickly.Api.Pomodoro.Features;

public static class GetCurrent
{
    public const string Idle = "Idle";
    public const string Focusing = "Focusing";
    public const string Break = "Break";

    // The client counts down from these timestamps. ServerNowUtc lets it correct clock drift.
    public sealed record Response(
        string State,
        Guid? SessionId,
        Guid? TodoItemId,
        DateTime? StartedOnUtc,
        DateTime? FocusEndsOnUtc,
        DateTime? BreakEndsOnUtc,
        DateTime ServerNowUtc);

    internal sealed record Query(Guid UserId) : IQuery<Response>;

    internal sealed class Handler(
        ApplicationDbContext dbContext,
        IDateTimeProvider dateTimeProvider,
        IOptions<PomodoroSettings> settingsOptions) : IQueryHandler<Query, Response>
    {
        private readonly PomodoroSettings _settings = settingsOptions.Value;

        public async Task<Result<Response>> Handle(
            Query query,
            CancellationToken cancellationToken)
        {
            var now = dateTimeProvider.UtcNow;

            var running = await dbContext.PomodoroSessions
                .AsNoTracking()
                .FirstOrDefaultAsync(
                    s => s.UserId == query.UserId && s.Status == SessionStatus.Running,
                    cancellationToken);

            if (running is not null && !running.IsFocusOver(now))
            {
                return new Response(
                    Focusing,
                    running.Id,
                    running.TodoItemId,
                    running.StartedOnUtc,
                    running.FocusEndsOnUtc,
                    null,
                    now);
            }

            DateTime? breakEnd;

            if (running is not null)
            {
                // Focus is over but the job has not closed it yet
                breakEnd = SessionRules.IsAbandoned(running, now, _settings)
                    ? null
                    : running.FocusEndsOnUtc + running.BreakDuration;
            }
            else
            {
                breakEnd = await dbContext.PomodoroSessions
                    .AsNoTracking()
                    .Where(s => s.UserId == query.UserId && s.BreakEndsOnUtc != null)
                    .OrderByDescending(s => s.BreakEndsOnUtc)
                    .Select(s => s.BreakEndsOnUtc)
                    .FirstOrDefaultAsync(cancellationToken);
            }

            return breakEnd > now
                ? new Response(Break, null, null, null, null, breakEnd, now)
                : new Response(Idle, null, null, null, null, null, now);
        }
    }

    public sealed class Endpoint : IEndpoint
    {
        public void MapEndpoint(IEndpointRouteBuilder app)
        {
            app.MapGet("pomodoro/current", async (
                IUserContext userContext,
                ISender sender,
                CancellationToken cancellationToken) =>
            {
                var result = await sender.Send(new Query(userContext.UserId), cancellationToken);

                return result.Value;
            })
            .WithTags(Tags.Pomodoro)
            .RequireAuthorization(Policies.EmailVerified)
            .Produces(StatusCodes.Status403Forbidden)
            .Produces(StatusCodes.Status401Unauthorized)
            .Produces<Response>();
        }
    }
}
