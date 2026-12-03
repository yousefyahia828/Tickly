using FluentValidation;
using Microsoft.AspNetCore.Mvc;
using Microsoft.Extensions.Options;
using Tickly.Api.Todos;

namespace Tickly.Api.Pomodoro.Features;

public static class Start
{
    public sealed record Request(Guid TodoItemId, int? FocusMinutes);

    public sealed record Response(Guid Id, DateTime StartedOnUtc, DateTime FocusEndsOnUtc);

    internal sealed record Command(
        Guid UserId,
        Guid TodoItemId,
        int? FocusMinutes) : ICommand<Response>;

    internal sealed class Validator : FailFastValidator<Command>
    {
        public Validator(IOptions<PomodoroSettings> settingsOptions)
        {
            var settings = settingsOptions.Value;

            RuleFor(x => x.FocusMinutes)
                .InclusiveBetween(settings.MinimumFocusMinutes, settings.MaximumFocusMinutes)
                .When(x => x.FocusMinutes.HasValue)
                .WithMessage(
                    $"Focus time must be between {settings.MinimumFocusMinutes} and {settings.MaximumFocusMinutes} minutes");
        }
    }

    internal sealed class Handler(
        ApplicationDbContext dbContext,
        IDateTimeProvider dateTimeProvider,
        IOptions<PomodoroSettings> settingsOptions) : ICommandHandler<Command, Response>
    {
        private readonly PomodoroSettings _settings = settingsOptions.Value;

        public async Task<Result<Response>> Handle(
            Command command,
            CancellationToken cancellationToken)
        {
            var utcNow = dateTimeProvider.UtcNow;

            var todo = await dbContext.TodoItems
                .AsNoTracking()
                .Where(t => t.Id == command.TodoItemId && t.UserId == command.UserId)
                .Select(t => new { t.IsCompleted })
                .FirstOrDefaultAsync(cancellationToken);

            if (todo is null)
            {
                return TodoItemErrors.NotFound(command.TodoItemId);
            }

            if (todo.IsCompleted)
            {
                return PomodoroSessionErrors.TodoAlreadyCompleted;
            }

            var running = await dbContext.PomodoroSessions
                .FirstOrDefaultAsync(
                    s => s.UserId == command.UserId && s.Status == SessionStatus.Running,
                    cancellationToken);

            if (running is not null)
            {
                if (!running.IsFocusOver(utcNow))
                {
                    return PomodoroSessionErrors.AlreadyRunning;
                }

                // Focus time is over but nobody closed it and the job has not reached it yet.
                // Closing it here keeps the rules right even if the job is late.
                if (SessionRules.IsAbandoned(running, utcNow, _settings))
                {
                    running.Abandon(utcNow);
                }
                else
                {
                    running.Complete();
                }

                // Saved on its own: the unique index must see this one closed before a new one is inserted
                await dbContext.SaveChangesAsync(cancellationToken);
            }

            var breakEndsOnUtc = await GetActiveBreakEndAsync(command.UserId, utcNow, cancellationToken);

            if (breakEndsOnUtc is { } breakEnd)
            {
                return PomodoroSessionErrors.BreakInProgress(breakEnd, utcNow);
            }

            var session = PomodoroSession.Start(
                command.UserId,
                command.TodoItemId,
                utcNow,
                TimeSpan.FromMinutes(command.FocusMinutes ?? _settings.DefaultFocusMinutes),
                TimeSpan.FromMinutes(_settings.BreakMinutes));

            dbContext.PomodoroSessions.Add(session);

            try
            {
                await dbContext.SaveChangesAsync(cancellationToken);
            }
            catch (DbUpdateException)
            {
                // The unique index lets only one running session per user in.
                // If we lost a race, report it as such. Anything else is a real failure.
                var raced = await dbContext.PomodoroSessions
                    .AsNoTracking()
                    .AnyAsync(
                        s => s.UserId == command.UserId &&
                             s.Status == SessionStatus.Running &&
                             s.Id != session.Id,
                        cancellationToken);

                if (!raced)
                {
                    throw;
                }

                return PomodoroSessionErrors.AlreadyRunning;
            }

            return new Response(session.Id, session.StartedOnUtc, session.FocusEndsOnUtc);
        }

        private async Task<DateTime?> GetActiveBreakEndAsync(
            Guid userId,
            DateTime utcNow,
            CancellationToken cancellationToken)
        {
            var lastBreakEnd = await dbContext.PomodoroSessions
                .AsNoTracking()
                .Where(s => s.UserId == userId && s.BreakEndsOnUtc != null)
                .OrderByDescending(s => s.BreakEndsOnUtc)
                .Select(s => s.BreakEndsOnUtc)
                .FirstOrDefaultAsync(cancellationToken);

            return lastBreakEnd > utcNow ? lastBreakEnd : null;
        }
    }

    public sealed class Endpoint : IEndpoint
    {
        public void MapEndpoint(IEndpointRouteBuilder app)
        {
            app.MapPost("pomodoro/sessions", async (
                [FromBody] Request request,
                IUserContext userContext,
                ISender sender,
                CancellationToken cancellationToken) =>
            {
                var command = new Command(
                    userContext.UserId,
                    request.TodoItemId,
                    request.FocusMinutes);

                var result = await sender.Send(command, cancellationToken);

                return result.Match(
                    response => Results.Created($"pomodoro/sessions/{response.Id}", response),
                    CustomResults.Problem);
            })
            .WithTags(Tags.Pomodoro)
            .RequireAuthorization(Policies.EmailVerified)
            .ProducesProblem(StatusCodes.Status400BadRequest)
            .ProducesProblem(StatusCodes.Status404NotFound)
            .ProducesProblem(StatusCodes.Status409Conflict)
            .Produces(StatusCodes.Status403Forbidden)
            .Produces(StatusCodes.Status401Unauthorized)
            .Produces<Response>(StatusCodes.Status201Created);
        }
    }
}
