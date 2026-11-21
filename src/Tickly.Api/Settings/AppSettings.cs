using System.ComponentModel.DataAnnotations;

namespace Tickly.Api.Settings;

public sealed class AppSettings
{
    public const string SectionName = "App";

    [Url]
    public string BaseUrl { get; init; } = string.Empty;

    [Url]
    public string FrontendUrl { get; init; } = string.Empty;
}