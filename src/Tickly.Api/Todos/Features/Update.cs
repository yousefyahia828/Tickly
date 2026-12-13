using FluentValidation;
using Microsoft.AspNetCore.Mvc;

namespace Tickly.Api.Todos.Features;

public static class Update
{
    public sealed record Request(string? Title, string? Description);

    internal sealed record Command(
        Guid UserId,
        Guid TodoItemId,
        string? Title,
        string? Description) : ICommand;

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
        ApplicationDbContext dbContext) : ICommandHandler<Command>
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

            todoItem.Update(
                string.IsNullOrWhiteSpace(command.Title) ? todoItem.Title : command.Title.Trim(),
                command.Description?.Trim());

            await dbContext.SaveChangesAsync(cancellationToken);

            return Unit.Value;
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
                var command = new Command(
                    userContext.UserId,
                    id,
                    request.Title,
                    request.Description);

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
