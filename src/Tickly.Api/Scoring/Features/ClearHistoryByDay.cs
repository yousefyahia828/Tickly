using FluentValidation;
using Tickly.Api.Common.Extensions;

namespace Tickly.Api.Scoring.Features;

public static class ClearHistoryByDay
{
    public sealed record Request(DateTime FromUtc, DateTime ToUtc);
    internal sealed record Response(int ClearedCount);
    internal sealed record Command(Guid UserId, DateTime FromUtc, DateTime ToUtc)
        : ICommand<Response>;

    internal sealed class Validator : FailFastValidator<Command>
    {
        // A local day is 24 hours, or 23 / 25 on a daylight saving change
        private static readonly TimeSpan MaximumDayLength = TimeSpan.FromHours(25);

        public Validator()
        {
            RuleFor(x => x.ToUtc)
                .GreaterThan(x => x.FromUtc)
                .WithMessage("The end of the day must be after its start.")
                .Must((command, to) => to - command.FromUtc <= MaximumDayLength)
                .WithMessage("The range can't be longer than one day.");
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
            var count = await dbContext.ScoreEvents
                .Where(e => e.UserId == command.UserId)
                .Where(e => e.CreatedOnUtc >= command.FromUtc)
                .Where(e => e.CreatedOnUtc < command.ToUtc)
                .Where(e => e.HiddenOnUtc == null)
                .ExecuteUpdateAsync(builder =>
                {
                    builder.SetProperty(e => e.HiddenOnUtc, dateTimeProvider.UtcNow);
                }, cancellationToken);

            return new Response(count);
        }
    }

    public sealed class Endpoint : IEndpoint
    {
        public void MapEndpoint(IEndpointRouteBuilder app)
        {
            app.MapPost("progress/history/clear-by-day", async (
                Request request,
                IUserContext userContext,
                ISender sender,
                CancellationToken cancellationToken) =>
            {
                var command = new Command(
                    userContext.UserId,
                    request.FromUtc.AsUtc(),
                    request.ToUtc.AsUtc());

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
