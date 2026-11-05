using FluentValidation;
using Microsoft.AspNetCore.Mvc;

namespace Tickly.Api.Todos.Features;

public static class Update
{
    public sealed record Request(string? Title, string? Description, int? Priority);

    internal sealed record Command(
        Guid UserId,
        Guid TodoItemId,
        string? Title,
        string? Description,
        int? Priority) : ICommand;

    internal sealed class Validator : FailFastValidator<Command>
    {
        public Validator()
        {
            RuleFor(x => x.Title)
               .MaximumLength(100).WithMessage("Title is too long")
               .When(x => !string.IsNullOrWhiteSpace(x.Title));

            RuleFor(x => x.Description)
                .MaximumLength(200).WithMessage("Description is too long")
                .When(x => !string.IsNullOrWhiteSpace(x.Description));
        }
    }

    internal sealed class Handler(
        ApplicationDbContext dbContext,
        ITodoModificationGuard todoModificationGuard) : ICommandHandler<Command>
    {
        private static readonly Priority[] Priorities = Enum.GetValues<Priority>();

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

            if (todoItem.IsScored &&
                await todoModificationGuard.IsLockedAsync(todoItem, cancellationToken))
            {
                return TodoItemErrors.ScoredTodoIsLocked;
            }

            Priority? priority = null;
            if (command.Priority.HasValue &&
                IsValidPriorityIndex(command.Priority.Value))
            {
                priority = Priorities[command.Priority.Value];
            }

            priority ??= todoItem.Priority;

            todoItem.Update(
                command.Title ?? todoItem.Title,
                command.Description,
                priority.Value);

            await dbContext.SaveChangesAsync(cancellationToken);

            return Unit.Value;
        }

        private static bool IsValidPriorityIndex(int index)
        {
            return index >= 0 && index < Priorities.Length;
        }
    }

    public sealed class Endpoint : IEndpoint
    {
        public void MapEndpoint(IEndpointRouteBuilder app)
        {
            app.MapPut("todos/{id:guid}", async (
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
