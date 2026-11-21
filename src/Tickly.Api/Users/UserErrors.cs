namespace Tickly.Api.Users;

public static class UserErrors
{
    public static Error NotFound(Guid userId) =>
        Error.NotFound(
            "Users.NotFound",
            $"No user was found with the ID '{userId}'.");

    public static Error Unauthorized() =>
            Error.Forbidden(
                "Users.Unauthorized",
                "You are not authorized to perform this user operation.");

    public static readonly Error InvalidCredentials =
            Error.Unauthorized(
                "Users.InvalidCredentials",
                "The email address or password is incorrect.");

    public static readonly Error EmailNotUnique =
            Error.Conflict(
                "Users.EmailNotUnique",
                "The email address is already associated with another account.");

    public static readonly Error EmailNotVerified =
            Error.Forbidden(
                "Users.EmailNotVerified",
                "The email address has not been verified. Please verify your email before continuing.");

    public static readonly Error InvalidRefreshToken =
            Error.Unauthorized(
                "Users.InvalidRefreshToken",
                "The refresh token is invalid, expired, or has already been revoked.");

    public static readonly Error InvalidEmailVerificationToken =
            Error.Failure(
                "Users.InvalidEmailVerificationToken",
                "The email verification link is invalid or has expired. Please request a new verification email.");
    
    public static readonly Error AlreadyHasEmailChangeRequest = 
           Error.Conflict(
               "Users.AlreadyHasEmailChangeRequest",
               "This account already has an email change request.");
    
    public static readonly Error InvalidPasswordResetToken =
            Error.Failure(
                "Users.InvalidPasswordResetToken",
                "The password reset link is invalid or has expired. Please request a new password reset link.");

    public static readonly Error EmailAlreadyVerified =
            Error.Conflict(
                "Users.EmailAlreadyVerified",
                "This email address has already been verified.");

    public static readonly Error InvalidPassword =
            Error.Unauthorized(
                "Users.InvalidPassword",
                "The current password is incorrect.");

    public static readonly Error SameUsername =
            Error.Conflict(
                "Users.SameUsername",
                "The new username must be different from the current username.");

    public static readonly Error SamePassword =
            Error.Conflict(
                "Users.SamePassword",
                "The new password must be different from the current password.");

    public static readonly Error SameEmail =
            Error.Conflict(
                "Users.SameEmail",
                "The new email address must be different from the current email address.");

    public static readonly Error NoPendingEmailFound =
            Error.NotFound(
                "Users.NoPendingEmailFound",
                "There is no pending email-change request for this account.");
}
