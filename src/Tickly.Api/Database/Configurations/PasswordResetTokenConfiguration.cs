using Microsoft.EntityFrameworkCore.Metadata.Builders;
using Tickly.Api.Users;

namespace Tickly.Api.Database.Configurations;

internal sealed class PasswordResetTokenConfiguration
    : UserTokenConfiguration<PasswordResetToken>
{
    public override void Configure(EntityTypeBuilder<PasswordResetToken> builder)
    {
        base.Configure(builder);

        builder.ToTable("password_reset_tokens", Schemas.Auth);
    }
}