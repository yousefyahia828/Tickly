using System.ComponentModel.DataAnnotations;

namespace Tickly.Api.Authentication;

public sealed class RefreshTokenSettings
{
    public const string SectionName = "Refresh";

    [Range(1, 7)]
    public int ExpirationInDays { get; init; }
}
