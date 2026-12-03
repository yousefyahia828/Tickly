using Microsoft.Extensions.Options;

namespace Tickly.Api.Pomodoro.Features;

public static class Complete
{
    internal sealed record Command(Guid UserId, Guid SessionId) : ICommand;

    internal sealed class Handler(
        ApplicationDbContext dbContext,
        IDateTimeProvider dateTimeProvider,
        IOptions<PomodoroSettings> settingsOptions) : ICommandHandler<Command>
    {
        private readonly PomodoroSettings _settings = settingsOptions.Value;

        public async Task<Result> Handle(
            Command command,
            CancellationToken cancellationToken)
        {
            var session = await dbContext.PomodoroSessions.FirstOrDefaultAsync(
                s => s.Id == command.SessionId && s.UserId == command.UserId,
                cancellationToken);

            if (session is null)
            {
                return PomodoroSessionErrors.NotFound(command.SessionId);
            }

            if (session.Status != SessionStatus.Running)
            {
                return PomodoroSessionErrors.NotRunning;
            }

            // The server owns the clock: nobody completes a session before its focus time is over
            var utcNow = dateTimeProvider.UtcNow
                .AddSeconds(_settings.CompleteToleranceInSeconds);

            if (!session.IsFocusOver(utcNow))
            {
                return PomodoroSessionErrors.FocusNotOverYet;
            }

            session.Complete();

            await dbContext.SaveChangesAsync(cancellationToken);

            return Unit.Value;
        }
    }

    public sealed class Endpoint : IEndpoint
    {
        public void MapEndpoint(IEndpointRouteBuilder app)
        {
            app.MapPost("pomodoro/sessions/{id:guid}/complete", async (
                Guid id,
                IUserContext userContext,
                ISender sender,
                CancellationToken cancellationToken) =>
            {
                var command = new Command(userContext.UserId, id);

                var result = await sender.Send(command, cancellationToken);

                return result.Match(Results.NoContent, CustomResults.Problem);
            })
            .WithTags(Tags.Pomodoro)
            .RequireAuthorization(Policies.EmailVerified)
            .ProducesProblem(StatusCodes.Status404NotFound)
            .ProducesProblem(StatusCodes.Status409Conflict)
            .Produces(StatusCodes.Status403Forbidden)
            .Produces(StatusCodes.Status401Unauthorized)
            .Produces(StatusCodes.Status204NoContent);
        }
    }
}
