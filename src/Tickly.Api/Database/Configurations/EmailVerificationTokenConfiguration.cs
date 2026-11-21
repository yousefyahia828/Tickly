using Microsoft.EntityFrameworkCore.Metadata.Builders;
using Tickly.Api.Users;

namespace Tickly.Api.Database.Configurations;

internal sealed class EmailVerificationTokenConfiguration
    : UserTokenConfiguration<EmailVerificationToken>
{
    public override void Configure(EntityTypeBuilder<EmailVerificationToken> builder)
    {
        base.Configure(builder);

        builder.ToTable("email_verification_tokens", Schemas.Auth);

        builder.Property(x => x.Type).HasConversion<string>(
            x => x.ToString(),
            x => Enum.Parse<EmailVerificationTokenType>(x));
    }
}