using Microsoft.AspNetCore.Mvc;
using Microsoft.Extensions.Options;
using Tickly.Api.Todos.Extensions;

namespace Tickly.Api.Todos.Features;

public static class Reschedule
{
    public sealed record Request(
        DateTime? DueOnUtc,
        int? DueInMinutes);

    internal sealed record Command(
        Guid UserId,
        Guid TodoItemId,
        DateTime DueOnUtc) : ICommand;

    internal sealed class Validator : FailFastValidator<Command>
    {
        public Validator(
            IDateTimeProvider dateTimeProvider,
            IOptions<TodoSettings> todoSettingsOptions)
        {
            RuleFor(x => x.DueOnUtc)
                .MustBeFarEnoughFromNow(dateTimeProvider, todoSettingsOptions.Value);
        }
    }

    internal sealed class Handler(
        ApplicationDbContext dbContext,
        ITodoModificationGuard todoModificationGuard,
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

            // One way back to "active": Reopen (it also checks the active-todo limit)
            if (todoItem.IsCompleted)
            {
                return TodoItemErrors.CompletedUseReopen;
            }

            if (todoItem.IsScored &&
                await todoModificationGuard.IsLockedAsync(todoItem, cancellationToken))
            {
                return TodoItemErrors.LockedFor(todoItem);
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
                    userContext.UserId, id, due.Value);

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
