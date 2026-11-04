namespace Tickly.Api.Scoring;

internal interface IScoreService
{
    /// <summary>Awards (or records) the points for a completed scored todo. Safe to call twice.</summary>
    Task AwardCompletionAsync(Guid todoItemId, CancellationToken cancellationToken = default);

    /// <summary>Applies the overdue penalty for a scored todo, once. Safe to call twice.</summary>
    Task ApplyOverduePenaltyAsync(Guid todoItemId, CancellationToken cancellationToken = default);
}
