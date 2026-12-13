using FluentValidation;
using Microsoft.AspNetCore.Mvc;

namespace Tickly.Api.Notifications.Features;

public static class ClearSelectedNotifications
{
    internal sealed record Request(List<Guid> Ids);
    internal sealed record Response(int ClearedCount);
    internal sealed record Command(Guid UserId, List<Guid> Ids) : ICommand<Response>;

    internal sealed class Validator : FailFastValidator<Command>
    {
        public Validator()
        {
            RuleFor(x => x.Ids)
                .NotNull().WithMessage("Ids are required.")
                .Must(ids => ids.Count <= 200).WithMessage("You can select up to 200 items at once.")
                .When(x => x.Ids is not null);
        }
    }

    internal sealed class Handler(
        ApplicationDbContext dbContext) : ICommandHandler<Command, Response>
    {
        public async Task<Result<Response>> Handle(
            Command command,
            CancellationToken cancellationToken)
        {
            var uniqueIds = command.Ids
                .Where(id => id != Guid.Empty)
                .Distinct()
                .ToArray();

            // Ignore Not-Owned or Not-Founds Notifications
            var count = 0;
            if (uniqueIds.Length > 0)
            {
                count = await dbContext.Notifications
                    .Where(n => n.UserId == command.UserId)
                    .Where(n => uniqueIds.Contains(n.Id))
                    .ExecuteDeleteAsync(cancellationToken);
            }

            return new Response(count);
        }
    }

    public sealed class Endpoint : IEndpoint
    {
        public void MapEndpoint(IEndpointRouteBuilder app)
        {
            app.MapPost("notifications/clear-selected", async (
                [FromBody] Request request,
                IUserContext userContext,
                ISender sender,
                CancellationToken cancellationToken) =>
            {
                var command = new Command(userContext.UserId, request.Ids ?? []);

                var result = await sender.Send(command, cancellationToken);

                return result.Match(Results.Ok, CustomResults.Problem);
            })
            .WithTags(Tags.Notifications)
            .RequireAuthorization()
            .Produces(StatusCodes.Status401Unauthorized)
            .Produces<Response>();
        }
    }
}
