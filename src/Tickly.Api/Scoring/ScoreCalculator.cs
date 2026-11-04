using Tickly.Api.Todos;

namespace Tickly.Api.Scoring;

internal static class ScoreCalculator
{
    public static int BasePoints(Priority priority, ScoringSettings settings) => priority switch
    {
        Priority.High => settings.HighPoints,
        Priority.Medium => settings.MediumPoints,
        _ => settings.LowPoints
    };

    /// <summary>
    /// On time: base points plus an early bonus that shrinks as the due date gets closer.
    /// Late: a fraction of the base points, no bonus.
    /// Too soon after creation: nothing.
    /// </summary>
    public static int CompletionPoints(TodoItem todo, ScoringSettings settings)
    {
        if (todo.CompletedOnUtc is not { } completedOn)
        {
            return 0;
        }

        var minimumAge = TimeSpan.FromMinutes(settings.MinimumAgeToEarnPointsInMinutes);
        if (completedOn - todo.CreatedOnUtc < minimumAge)
        {
            return 0;
        }

        var basePoints = BasePoints(todo.Priority, settings);

        if (completedOn > todo.DueOnUtc)
        {
            return Round(basePoints * settings.LateCompletionRatio);
        }

        var window = todo.DueWindow.TotalSeconds;
        var timeLeft = window <= 0
            ? 0
            : Math.Clamp((todo.DueOnUtc - completedOn).TotalSeconds / window, 0, 1);

        return Round(basePoints * (1 + timeLeft * settings.MaxEarlyBonusRatio));
    }

    public static int OverduePenalty(TodoItem todo, ScoringSettings settings) =>
        -Round(BasePoints(todo.Priority, settings) * settings.OverduePenaltyRatio);

    public static int LevelFor(int points, IReadOnlyList<LevelDefinition> levels)
    {
        var level = 1;

        foreach (var definition in levels.OrderBy(l => l.MinPoints))
        {
            if (points >= definition.MinPoints)
            {
                level = definition.Level;
            }
        }

        return level;
    }

    /// <summary>Level 0 or a level beyond the table falls back to the nearest defined one.</summary>
    public static int MaxActiveTodosFor(int level, IReadOnlyList<LevelDefinition> levels)
    {
        var requested = Math.Max(level, 1);

        var definition = levels
            .Where(l => l.Level <= requested)
            .OrderByDescending(l => l.Level)
            .FirstOrDefault() ?? levels.OrderBy(l => l.Level).First();

        return definition.MaxActiveTodos;
    }

    public static LevelDefinition? NextLevel(int level, IReadOnlyList<LevelDefinition> levels) =>
        levels.OrderBy(l => l.Level).FirstOrDefault(l => l.Level > level);

    private static int Round(double value) => (int)Math.Round(value, MidpointRounding.AwayFromZero);
}
