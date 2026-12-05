using System.ComponentModel.DataAnnotations;

namespace Tickly.Api.Scoring;

public sealed class LevelDefinition
{
    public int Level { get; init; }

    /// <summary>Lifetime points needed to reach this level.</summary>
    public int MinPoints { get; init; }

    /// <summary>How many active (not completed) todos a user can have at this level.</summary>
    public int MaxActiveTodos { get; init; }
}

public sealed class DailyReductionTier
{
    /// <summary>The tier applies once this many scored completions already earned points today (UTC day).</summary>
    public int AfterCompletions { get; init; }

    /// <summary>Share of the points still earned from then on (above 0, below 1).</summary>
    public double PointsRatio { get; init; }
}

public sealed class ScoringSettings : IValidatableObject
{
    public const string SectionName = "Scoring";

    /// <summary>A scored todo must be due at least this many hours from now.</summary>
    [Range(1, 24 * 365)]
    public int ScoredMinimumDueWindowHours { get; init; }

    /// <summary>Completing a scored todo sooner than this after creating it earns no points.</summary>
    [Range(0, 24 * 60)]
    public int MinimumAgeToEarnPointsInMinutes { get; init; }

    [Range(0, 10_000)]
    public int LowPoints { get; init; }

    [Range(0, 10_000)]
    public int MediumPoints { get; init; }

    [Range(0, 10_000)]
    public int HighPoints { get; init; }

    /// <summary>Share of the base points earned when finishing after the due date.</summary>
    [Range(0.0, 1.0)]
    public double LateCompletionRatio { get; init; }

    /// <summary>Extra share of the base points for finishing early (scaled by the time left).</summary>
    [Range(0.0, 2.0)]
    public double MaxEarlyBonusRatio { get; init; }

    /// <summary>Share of the base points lost when a scored todo becomes overdue.</summary>
    [Range(0.0, 2.0)]
    public double OverduePenaltyRatio { get; init; }

    /// <summary>
    /// Fewer points for every scored completion beyond a daily number, so a day full of throwaway todos
    /// cannot buy a level. Empty means no daily limit.
    /// </summary>
    public List<DailyReductionTier> DailyReductionTiers { get; init; } = [];

    [Required, MinLength(1)]
    public List<LevelDefinition> Levels { get; init; } = [];

    public IEnumerable<ValidationResult> Validate(ValidationContext validationContext)
    {
        DailyReductionTier? previousTier = null;

        foreach (var tier in DailyReductionTiers)
        {
            var isValid =
                tier.AfterCompletions >= 1 &&
                tier.PointsRatio is > 0 and < 1 &&
                (previousTier is null ||
                 (tier.AfterCompletions > previousTier.AfterCompletions &&
                  tier.PointsRatio < previousTier.PointsRatio));

            if (!isValid)
            {
                yield return new ValidationResult(
                    "Daily reduction tiers must start at 1 or more completions, use a ratio above 0 and below 1, " +
                    "and get stricter one after another (more completions, lower ratio).",
                    [nameof(DailyReductionTiers)]);
            }

            previousTier = tier;
        }

        if (Levels.Count == 0)
        {
            yield break; // MinLength already reports it
        }

        if (Levels[0].Level != 1 || Levels[0].MinPoints != 0 || Levels[0].MaxActiveTodos < 1)
        {
            yield return new ValidationResult(
                "The first level must be level 1 with 0 minimum points and at least 1 active todo.",
                [nameof(Levels)]);
        }

        for (var i = 1; i < Levels.Count; i++)
        {
            var previous = Levels[i - 1];
            var current = Levels[i];

            if (current.Level != previous.Level + 1 ||
                current.MinPoints <= previous.MinPoints ||
                current.MaxActiveTodos <= previous.MaxActiveTodos)
            {
                yield return new ValidationResult(
                    $"Level {current.Level} must follow level {previous.Level} and raise both the points and the active todo limit.",
                    [nameof(Levels)]);
            }
        }
    }
}
