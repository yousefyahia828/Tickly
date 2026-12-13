using FluentValidation;
using Microsoft.AspNetCore.Mvc;
using Microsoft.Extensions.Options;
using Tickly.Api.Scoring;
using Tickly.Api.Todos.Extensions;

namespace Tickly.Api.Todos.Features;

public static class Reopen
{
    public sealed record Request(
        DateTime? DueOnUtc,
        int? DueInMinutes);

    internal sealed record Command(
        Guid UserId,
        Guid TodoItemId,
        DateTime? DueOnUtc) : ICommand;

    internal sealed class Validator : FailFastValidator<Command>
    {
        public Validator(
            IDateTimeProvider dateTimeProvider,
            IOptions<TodoSettings> todoSettingsOptions)
        {
            RuleFor(x => x.DueOnUtc)
                .MustBeFarEnoughFromNow(dateTimeProvider, todoSettingsOptions.Value)
                .When(x => x.DueOnUtc.HasValue);
        }
    }

    internal sealed class Handler(
        ApplicationDbContext dbContext,
        ITodoModificationGuard todoModificationGuard,
        IDateTimeProvider dateTimeProvider,
        IOptions<TodoSettings> todoSettingsOptions,
        IOptions<ScoringSettings> scoringSettingOptions) : ICommandHandler<Command>
    {
        private readonly TodoSettings _todoSettings = todoSettingsOptions.Value;
        private readonly ScoringSettings _scoringSettings = scoringSettingOptions.Value;

        public async Task<Result> Handle(
            Command command,
            CancellationToken cancellationToken)
        {
            var todoItem = await dbContext.TodoItems.FirstOrDefaultAsync(
                t => t.UserId == command.UserId && t.Id == command.TodoItemId,
                cancellationToken);

            if (todoItem is null)
            {
                return TodoItemErrors.NotFound(command.TodoItemId);
            }

            if (!todoItem.IsCompleted)
            {
                return TodoItemErrors.NotCompleted;
            }

            if (todoItem.IsScored &&
                await todoModificationGuard.IsLockedAsync(todoItem, cancellationToken))
            {
                return TodoItemErrors.LockedFor(todoItem);
            }

            var level = await dbContext.UserProgresses
                .AsNoTracking()
                .Where(p => p.UserId == command.UserId)
                .Select(p => p.Level)
                .FirstOrDefaultAsync(cancellationToken);

            var maxActive = ScoreCalculator.MaxActiveTodosFor(level, _scoringSettings.Levels);
            var activeCount = await dbContext.TodoItems.CountAsync(
                t => t.UserId == command.UserId && !t.IsCompleted,
                cancellationToken);

            if (activeCount >= maxActive)
            {
                return TodoItemErrors.LimitReached;
            }

            todoItem.Reopen(
                utcNow: dateTimeProvider.UtcNow,
                remiderThreshold: _todoSettings.ReminderThreshold,
                command.DueOnUtc);

            await dbContext.SaveChangesAsync(cancellationToken);

            return Unit.Value;
        }
    }

    public sealed class Endpoint : IEndpoint
    {
        public void MapEndpoint(IEndpointRouteBuilder app)
        {
            app.MapPost("todos/{id:guid}/reopen", async (
                Guid id,
                [FromBody] Request? request,
                IDateTimeProvider dateTimeProvider,
                IOptions<TodoSettings> todoSettings,
                IUserContext userContext,
                ISender sender,
                CancellationToken cancellation) =>
            {
                var due = DueDateResolver.ResolveOptional(
                     dateTimeProvider.UtcNow,
                     request?.DueOnUtc,
                     request?.DueInMinutes,
                     todoSettings.Value.MaxDueInMinutes);

                if (due.IsFailure) return CustomResults.Problem(due);

                var command = new Command(
                    userContext.UserId, id, due.Value);

                var result = await sender.Send(command, cancellation);

                return result.Match(Results.NoContent, CustomResults.Problem);
            })
            .WithTags(Tags.Todos)
            .RequireAuthorization()
            .ProducesProblem(StatusCodes.Status404NotFound)
            .ProducesProblem(StatusCodes.Status403Forbidden)
            .Produces(StatusCodes.Status401Unauthorized)
            .Produces(StatusCodes.Status204NoContent);
        }
    }
}
