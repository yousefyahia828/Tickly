namespace Tickly.Api.Scoring;

/// <summary>
/// One row per user. Points can go down (overdue penalties), the level never does.
/// Both columns are changed with SQL by <see cref="ScoreService"/>, never directly on the entity.
/// </summary>
public sealed class UserProgress : Entity
{
    private UserProgress() { }

    public Guid UserId { get; private set; }
    public int Points { get; private set; }
    public int Level { get; private set; }
    public DateTime UpdatedOnUtc { get; private set; }
}
