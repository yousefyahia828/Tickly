using FluentValidation;
using Microsoft.AspNetCore.Mvc;
using Microsoft.Extensions.Options;
using Tickly.Api.Common.Extensions;
using Tickly.Api.Scoring;
using Tickly.Api.Todos.Extensions;
using Tickly.Api.Users;

namespace Tickly.Api.Todos.Features;

public static class Create
{
    public sealed record Request(
        string Title,
        string? Description,
        int Priority,
        DateTime? DueOnUtc,
        int? DueInMinutes,
        bool IsScored = false);

    internal sealed record Command(
        Guid UserId,
        string Title,
        string? Description,
        int Priority,
        DateTime DueOnUtc,
        bool IsScored) : ICommand<Guid>;

    internal sealed class Validator : FailFastValidator<Command>
    {
        public Validator(
            IDateTimeProvider dateTimeProvider,
            IOptions<TodoSettings> todoSettingsOptions,
            IOptions<ScoringSettings> scoringSettingsOptions)
        {

            RuleFor(x => x.Title)
                .NotEmpty().WithMessage("Title is required")
                .MaximumLength(100).WithMessage("Title is too long");

            RuleFor(x => x.Description)
                .MaximumLength(200).WithMessage("Description is too long")
                .When(x => !string.IsNullOrWhiteSpace(x.Description));

            RuleFor(x => x.DueOnUtc)
                .MustBeFarEnoughFromNow(dateTimeProvider, todoSettingsOptions.Value);

            var scoring = scoringSettingsOptions.Value;

            // The window minus the grace: what the user needs to leave between "now" and the due date
            var scoredMinimumWindow =
                TimeSpan.FromHours(scoring.ScoredMinimumDueWindowHours) -
                TimeSpan.FromSeconds(todoSettingsOptions.Value.ScoredDueDateToleranceInSeconds);

            // Scored todos need a long due window
            RuleFor(x => x.DueOnUtc)
                .Must(due => due - dateTimeProvider.UtcNow >= scoredMinimumWindow)
                .When(x => x.IsScored)
                .WithMessage($"Scored todos need a due date at least {scoring.ScoredMinimumDueWindowHours} hours from now");
        }
    }

    internal sealed class Handler(
        ApplicationDbContext dbContext,
        IDateTimeProvider dateTimeProvider,
        IOptions<TodoSettings> todoSettingOptions,
        IOptions<ScoringSettings> scoringSettingOptions) : ICommandHandler<Command, Guid>
    {
        private readonly TodoSettings _todoSettings = todoSettingOptions.Value;
        private readonly ScoringSettings _scoringSettings = scoringSettingOptions.Value;

        public async Task<Result<Guid>> Handle(
            Command command,
            CancellationToken cancellationToken)
        {
            var user = await dbContext.Users
                .AsNoTracking()
                .FirstOrDefaultAsync(
                    u => u.Id == command.UserId,
                    cancellationToken);

            if (user is null)
            {
                return UserErrors.NotFound(command.UserId);
            }

            // Each level caps how many active todos a user can have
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

            var todoItem = TodoItem.Create(
                command.UserId,
                command.Title.Trim(),
                command.Description?.Trim(),
                command.Priority.FromIndexOrDefault(Priority.Medium),
                dateTimeProvider.UtcNow,
                command.DueOnUtc,
                _todoSettings.ReminderThreshold,
                command.IsScored);

            await dbContext.TodoItems.AddAsync(todoItem, cancellationToken);
            await dbContext.SaveChangesAsync(cancellationToken);

            return todoItem.Id;
        }
    }

    public sealed class Endpoint : IEndpoint
    {
        public void MapEndpoint(IEndpointRouteBuilder app)
        {
            app.MapPost("todos/create", async (
                [FromBody] Request request,
                IDateTimeProvider dateTimeProvider,
                IOptions<TodoSettings> todoSettings,
                IUserContext userContext,
                ISender sender,
                CancellationToken cancellationToken) =>
            {
                var due = DueDateResolver.ResolveRequired(
                    dateTimeProvider.UtcNow,
                    request.DueOnUtc,
                    request.DueInMinutes,
                    todoSettings.Value.MaxDueInMinutes);

                if (due.IsFailure) return CustomResults.Problem(due);

                var command = new Command(
                    userContext.UserId,
                    request.Title,
                    request.Description,
                    request.Priority,
                    due.Value,
                    request.IsScored);

                var result = await sender.Send(command, cancellationToken);

                return result.Match(
                    id => Results.Created($"todos/{id}", id),
                    CustomResults.Problem);
            })
            .WithTags(Tags.Todos)
            .RequireAuthorization(Policies.EmailVerified)
            .ProducesProblem(StatusCodes.Status400BadRequest)
            .ProducesProblem(StatusCodes.Status404NotFound)
            .ProducesProblem(StatusCodes.Status409Conflict)
            .Produces(StatusCodes.Status403Forbidden)
            .Produces(StatusCodes.Status401Unauthorized)
            .Produces<Guid>(StatusCodes.Status201Created);
        }
    }
}
