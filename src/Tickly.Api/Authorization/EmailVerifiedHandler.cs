using Microsoft.AspNetCore.Authorization;
using Microsoft.IdentityModel.JsonWebTokens;

namespace Tickly.Api.Authorization;

public sealed class EmailVerifiedHandler : AuthorizationHandler<EmailVerifiedRequirement>
{
    protected override Task HandleRequirementAsync(
        AuthorizationHandlerContext context,
        EmailVerifiedRequirement requirement)
    {
        if (context.User.Identity is { IsAuthenticated: true })
        {
            var claim = context.User.FindFirst(JwtRegisteredClaimNames.EmailVerified);

            if (claim is not null && bool.TryParse(claim.Value, out var isVerified) && isVerified)
            {
                context.Succeed(requirement);
            }
        }

        return Task.CompletedTask;
    }
}