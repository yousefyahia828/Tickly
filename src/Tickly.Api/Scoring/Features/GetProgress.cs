using Microsoft.Extensions.Options;

namespace Tickly.Api.Scoring.Features;

public static class GetProgress
{
    public sealed record Response(
        int Points,
        int Level,
        int? NextLevel,
        int? PointsToNextLevel,
        int MaxActiveTodos,
        int ActiveTodos,
        int CompletionsToday,
        int? FullPointsPerDay,
        double DailyPointsRatio);

    internal sealed record Query(Guid UserId) : IQuery<Response>;

    internal sealed class Handler(
        ApplicationDbContext dbContext,
        IOptions<ScoringSettings> options,
        IDateTimeProvider dateTimeProvider) : IQueryHandler<Query, Response>
    {
        public async Task<Result<Response>> Handle(
            Query query,
            CancellationToken cancellationToken)
        {
            var settings = options.Value;
            var levels = settings.Levels;

            var progress = await dbContext.UserProgresses
                .AsNoTracking()
                .Where(p => p.UserId == query.UserId)
                .Select(p => new { p.Points, p.Level })
                .FirstOrDefaultAsync(cancellationToken);

            var points = progress?.Points ?? 0;
            var level = progress?.Level ?? 1;
            var next = ScoreCalculator.NextLevel(level, levels);

            var activeTodos = await dbContext.TodoItems.CountAsync(
                t => t.UserId == query.UserId && !t.IsCompleted,
                cancellationToken);

            var tiers = settings.DailyReductionTiers;
            var completionsToday = await DailyCompletions.CountAsync(
                dbContext, query.UserId, dateTimeProvider.UtcNow, cancellationToken);

            return new Response(
                points,
                level,
                next?.Level,
                next is null ? null : Math.Max(next.MinPoints - points, 0),
                ScoreCalculator.MaxActiveTodosFor(level, levels),
                activeTodos,
                completionsToday,
                tiers.Count == 0 ? null : tiers.Min(t => t.AfterCompletions),
                ScoreCalculator.DailyRatio(completionsToday, tiers));
        }
    }

    public sealed class Endpoint : IEndpoint
    {
        public void MapEndpoint(IEndpointRouteBuilder app)
        {
            app.MapGet("progress", async (
                IUserContext userContext,
                ISender sender,
                CancellationToken cancellationToken) =>
            {
                var result = await sender.Send(new Query(userContext.UserId), cancellationToken);

                return result.Value;
            })
            .WithTags(Tags.Progress)
            .RequireAuthorization(Policies.EmailVerified)
            .Produces<Response>();
        }
    }
}
