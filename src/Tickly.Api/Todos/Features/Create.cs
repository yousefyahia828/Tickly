using FluentValidation;
using Microsoft.AspNetCore.Mvc;
using Microsoft.Extensions.Options;
using Tickly.Api.Common.Extensions;
using Tickly.Api.Users;

namespace Tickly.Api.Todos.Features;

public static class Create
{
    public sealed record Request(
        string Title,
        string? Description,
        int Priority,
        DateTime DueOnUtc);

    internal sealed record Command(
        Guid UserId,
        string Title,
        string? Description,
        int Priority,
        DateTime DueOnUtc) : ICommand<Guid>;

    internal sealed class Validator : FailFastValidator<Command>
    {
        private readonly TodoSettings _todoSettings;

        public Validator(
            IDateTimeProvider dateTimeProvider,
            IOptions<TodoSettings> todoSettingsOptions)
        {
            _todoSettings = todoSettingsOptions.Value;

            RuleFor(x => x.Title)
                .NotEmpty().WithMessage("Title is required")
                .MaximumLength(100).WithMessage("Title is too long");

            RuleFor(x => x.Description)
                .MaximumLength(200).WithMessage("Description is too long")
                .When(x => !string.IsNullOrWhiteSpace(x.Description));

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
        IOptions<TodoSettings> todoSettingOptions) : ICommandHandler<Command, Guid>
    {
        private readonly TodoSettings _todoSettings = todoSettingOptions.Value;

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

            var todoItem = TodoItem.Create(
                command.UserId,
                command.Title.Trim(),
                command.Description?.Trim(),
                command.Priority.FromIndexOrDefault(Priority.Medium),
                dateTimeProvider.UtcNow,
                command.DueOnUtc,
                _todoSettings.ReminderThreshold);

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
                IUserContext userContext,
                ISender sender,
                CancellationToken cancellationToken) =>
            {
                var command = request.ToCommand(userContext.UserId);

                var result = await sender.Send(command, cancellationToken);

                return result.Match(
                    id => Results.Created($"todos/{id}", id),
                    CustomResults.Problem);
            })
            .WithTags(Tags.Todos)
            .RequireAuthorization(Policies.EmailVerified)
            .ProducesProblem(StatusCodes.Status400BadRequest)
            .ProducesProblem(StatusCodes.Status404NotFound)
            .Produces(StatusCodes.Status403Forbidden)
            .Produces(StatusCodes.Status401Unauthorized)
            .Produces<Guid>(StatusCodes.Status201Created);
        }
    }
}
