using Microsoft.AspNetCore.Mvc;

namespace Tickly.Api.Scoring.Features;

public static class ClearSelectedHistoryEntries
{
    internal sealed record Request(List<Guid> Ids);

    internal sealed record Command(Guid UserId, List<Guid> Ids) : ICommand;

    internal sealed class Handler(
        ApplicationDbContext dbContext,
        IDateTimeProvider dateTimeProvider) : ICommandHandler<Command>
    {
        public async Task<Result> Handle(
            Command command,
            CancellationToken cancellationToken)
        {
            // Ignore Not-Owned and Not-Found Entries
            var uniqueIds = command.Ids.Distinct().ToArray();
            if (uniqueIds.Length > 0)
            {
                await dbContext.ScoreEvents
                    .Where(e => e.UserId == command.UserId)
                    .Where(e => uniqueIds.Contains(e.Id))
                    .Where(e => e.HiddenOnUtc == null)
                    .ExecuteUpdateAsync(builder =>
                    {
                        builder.SetProperty(e => e.HiddenOnUtc, dateTimeProvider.UtcNow);
                    }, cancellationToken);
            }

            return Unit.Value;
        }
    }

    public sealed class Endpoint : IEndpoint
    {
        void IEndpoint.MapEndpoint(IEndpointRouteBuilder app)
        {
            app.MapPost("progress/history/delete-selected", async (
                [FromBody] Request request,
                IUserContext userContext,
                ISender sender,
                CancellationToken cancellationToken) =>
            {
                var command = new Command(userContext.UserId, request.Ids);

                var result = await sender.Send(command, cancellationToken);

                return result.Match(Results.NoContent, CustomResults.Problem);
            })
            .WithTags(Tags.Progress)
            .RequireAuthorization(Policies.EmailVerified)
            .Produces(StatusCodes.Status401Unauthorized)
            .Produces(StatusCodes.Status204NoContent);
        }
    }
}
