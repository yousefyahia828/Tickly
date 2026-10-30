using FluentValidation;
using Microsoft.AspNetCore.Mvc;
using Microsoft.Extensions.Options;

namespace Tickly.Api.Todos.Features;

public static class Reopen
{
    public sealed record Request(DateTime? DueOnUtc);

    internal sealed record Command(
        Guid UserId,
        Guid TodoItemId,
        DateTime? DueOnUtc) : ICommand;

    internal sealed class Validator : FailFastValidator<Command>
    {
        private readonly TodoSettings _todoSettings;

        public Validator(
            IDateTimeProvider dateTimeProvider,
            IOptions<TodoSettings> todoSettingsOptions)
        {
            _todoSettings = todoSettingsOptions.Value;

            RuleFor(x => x.DueOnUtc)
                .Must(x =>
                    x >= dateTimeProvider.UtcNow.AddMinutes(
                        _todoSettings.MinimumOverdueIntervalInMinutes))
                .When(x => x.DueOnUtc.HasValue)
                .WithMessage(
                    $"Duo date must be at least {_todoSettings.MinimumOverdueIntervalInMinutes} minute in the future");
        }
    }

    internal sealed class Handler(
        ApplicationDbContext dbContext,
        IDateTimeProvider dateTimeProvider,
        IOptions<TodoSettings> todoSettingsOptions) : ICommandHandler<Command>
    {
        private readonly TodoSettings _todoSettings = todoSettingsOptions.Value;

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
                IUserContext userContext,
                ISender sender,
                CancellationToken cancellation) =>
            {
                var command = request?.ToCommand(userContext.UserId, id)
                    ?? new Command(userContext.UserId, id, null);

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
