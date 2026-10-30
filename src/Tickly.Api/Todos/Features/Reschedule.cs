using FluentValidation;
using Microsoft.AspNetCore.Mvc;
using Microsoft.Extensions.Options;

namespace Tickly.Api.Todos.Features;

public static class Reschedule
{
    public sealed record Request(DateTime DueOnUtc);

    internal sealed record Command(
        Guid UserId,
        Guid TodoItemId,
        DateTime DueOnUtc) : ICommand;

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
                t => t.Id == command.TodoItemId && t.UserId == command.UserId,
                cancellationToken);

            if (todoItem is null)
            {
                return TodoItemErrors.NotFound(command.TodoItemId);
            }

            todoItem.Reschedule(
                utcNow: dateTimeProvider.UtcNow,
                dueOnUtc: command.DueOnUtc,
                reminderThreshold: _todoSettings.ReminderThreshold);

            await dbContext.SaveChangesAsync(cancellationToken);

            return Unit.Value;
        }
    }

    public sealed class Endpoint : IEndpoint
    {
        public void MapEndpoint(IEndpointRouteBuilder app)
        {
            app.MapPut("todos/{id:guid}/due-date", async (
                Guid id,
                [FromBody] Request request,
                IUserContext userContext,
                ISender sender,
                CancellationToken cancellationToken) =>
            {
                var command = request.ToCommand(userContext.UserId, id);

                var result = await sender.Send(command, cancellationToken);

                return result.Match(Results.NoContent, CustomResults.Problem);
            })
            .WithTags(Tags.Todos)
            .RequireAuthorization(Policies.EmailVerified)
            .ProducesProblem(StatusCodes.Status400BadRequest)
            .ProducesProblem(StatusCodes.Status404NotFound)
            .Produces(StatusCodes.Status403Forbidden)
            .Produces(StatusCodes.Status401Unauthorized)
            .Produces(StatusCodes.Status204NoContent);
        }
    }
}
