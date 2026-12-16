using Tickly.Api.Users.Features.Auth;
using Tickly.Api.Users.Features.Info;

namespace Tickly.Api.Users.Features;

internal static class Mappings
{
    public static ResetPassword.Command ToCommand(
        this ResetPassword.Request request,
        Guid userId,
        Guid tokenId)
    {
        return new(userId, tokenId, request.Password, request.ConfirmPassword);
    }

    public static ChangePassword.Command ToCommand(
        this ChangePassword.Request request,
        Guid userId,
        Guid? currentSessionId)
    {
        return new(
            userId,
            request.CurrentPassword,
            request.NewPassword,
            request.ConfirmNewPassword,
            request.RevokeOtherSessions,
            currentSessionId);
    }
}
