using Microsoft.Extensions.Options;
using Tickly.Api.Settings;
using Tickly.Api.Users.Features.Auth;
using Tickly.Api.Users.Features.Info;

namespace Tickly.Api.Users;

internal sealed class LinkFactory(
    LinkGenerator linkGenerator,
    IOptions<AppSettings> options)
{
    private readonly AppSettings _appSettings = options.Value;

    public string CreateEmailActivationLink(Guid userId, Guid tokenId)
    {
        var path = linkGenerator.GetPathByName(
                       VerifyEmail.Endpoint.RouteName,
                       new { userId, tokenId })
                   ?? throw new InvalidOperationException("Could not create account activation link");

        return ConstructLink(path);
    }

    public string CreateEmailChangeActivationLink(Guid userId, Guid tokenId)
    {
        var path = linkGenerator.GetPathByName(
                       VerifyPendingEmail.Endpoint.RouteName,
                       new { userId, tokenId })
                   ?? throw new InvalidOperationException("Could not create account activation link");

        return ConstructLink(path);
    }

    public string CreatePasswordResetLink(Guid userId, Guid tokenId)
    {
        var path = linkGenerator.GetPathByName(
                       ResetPassword.Endpoint.RouteName,
                       new { userId, tokenId })
                   ?? throw new InvalidOperationException("Could not create password reset link");

        return ConstructLink(path);
    }

    private string ConstructLink(string path)
    {
        return $"{_appSettings.BaseUrl.TrimEnd('/')}/{path.TrimStart('/')}";
    }
}