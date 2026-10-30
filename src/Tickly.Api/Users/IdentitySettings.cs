using System.ComponentModel.DataAnnotations;

namespace Tickly.Api.Users;

public sealed class IdentitySettings
{
    public const string SectionName = "Identity";

    [Range(1, 3)]
    public int AccountActivationTokenLifetimeInDays { get; init; }

    [Range(1, 3)]
    public int EmailChangeTokenLifetimeInDays { get; init; }

    [Range(5, 30)]
    public int PasswordResetTokenLifetimeInMinutes { get; init; }
}