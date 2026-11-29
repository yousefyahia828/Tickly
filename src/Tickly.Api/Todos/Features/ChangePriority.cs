using FluentValidation;
using Microsoft.AspNetCore.Mvc;
using Tickly.Api.Common.Extensions;

namespace Tickly.Api.Todos.Features;

public static class ChangePriority
{
    public sealed record Request(int Priority);

    internal sealed record Command(
        Guid UserId,
        Guid TodoItemId,
        int Priority) : ICommand;

    internal sealed class Validator : FailFastValidator<Command>
    {
        public Validator()
        {
            RuleFor(x => x.Priority)
                .InclusiveBetween(0, Enum.GetValues<Priority>().Length - 1)
                .WithMessage("Priority is not valid");
        }
    }

    internal sealed class Handler(
        ApplicationDbContext dbContext,
        ITodoModificationGuard todoModificationGuard) : ICommandHandler<Command>
    {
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

            // The priority decides the points, so a scored todo can only change it once its points are recorded
            if (todoItem.IsScored &&
                await todoModificationGuard.IsLockedAsync(todoItem, cancellationToken))
            {
                return TodoItemErrors.LockedFor(todoItem);
            }

            todoItem.ChangePriority(command.Priority.FromIndexOrDefault(todoItem.Priority));

            await dbContext.SaveChangesAsync(cancellationToken);

            return Unit.Value;
        }
    }

    public sealed class Endpoint : IEndpoint
    {
        public void MapEndpoint(IEndpointRouteBuilder app)
        {
            app.MapPut("todos/{id:guid}/priority", async (
                Guid id,
                [FromBody] Request request,
                IUserContext userContext,
                ISender sender,
                CancellationToken cancellationToken) =>
            {
                var command = new Command(userContext.UserId, id, request.Priority);

                var result = await sender.Send(command, cancellationToken);

                return result.Match(Results.NoContent, CustomResults.Problem);
            })
            .WithTags(Tags.Todos)
            .RequireAuthorization(Policies.EmailVerified)
            .ProducesProblem(StatusCodes.Status400BadRequest)
            .ProducesProblem(StatusCodes.Status404NotFound)
            .ProducesProblem(StatusCodes.Status409Conflict)
            .Produces(StatusCodes.Status403Forbidden)
            .Produces(StatusCodes.Status401Unauthorized)
            .Produces(StatusCodes.Status204NoContent);
        }
    }
}
