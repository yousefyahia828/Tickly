namespace Tickly.Api.Users;

public static class SessionErrors
{
    public static Error NotFound(Guid sessionId) =>
        Error.NotFound(
            "Users.SessionNotFound",
            $"No session was found with the ID '{sessionId}'.");

    public static readonly Error CannotRevokeCurrent =
        Error.Conflict(
            "Users.CannotRevokeCurrentSession",
            "The current session cannot be signed out from here. Use Sign out instead.");
}
