using FluentValidation;
using Microsoft.AspNetCore.Mvc;

namespace Tickly.Api.Scoring.Features;

public static class ClearSelectedHistoryEntries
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
        ApplicationDbContext dbContext,
        IDateTimeProvider dateTimeProvider) : ICommandHandler<Command, Response>
    {
        public async Task<Result<Response>> Handle(
            Command command,
            CancellationToken cancellationToken)
        {
            // Ignore Not-Owned and Not-Found Entries
            var uniqueIds = command.Ids
                .Where(id => id != Guid.Empty)
                .Distinct()
                .ToArray();

            int count = 0;
            if (uniqueIds.Length > 0)
            {
                count = await dbContext.ScoreEvents
                .Where(e => e.UserId == command.UserId)
                .Where(e => uniqueIds.Contains(e.Id))
                .Where(e => e.HiddenOnUtc == null)
                .ExecuteUpdateAsync(builder =>
                {
                    builder.SetProperty(e => e.HiddenOnUtc, dateTimeProvider.UtcNow);
                }, cancellationToken);
            }


            return new Response(count);
        }
    }

    public sealed class Endpoint : IEndpoint
    {
        void IEndpoint.MapEndpoint(IEndpointRouteBuilder app)
        {
            app.MapPost("progress/history/clear-selected", async (
                [FromBody] Request request,
                IUserContext userContext,
                ISender sender,
                CancellationToken cancellationToken) =>
            {
                var command = new Command(userContext.UserId, request.Ids ?? []);

                var result = await sender.Send(command, cancellationToken);

                return result.Match(Results.Ok, CustomResults.Problem);
            })
            .WithTags(Tags.Progress)
            .RequireAuthorization(Policies.EmailVerified)
            .Produces(StatusCodes.Status401Unauthorized)
            .Produces<Response>();
        }
    }
}
