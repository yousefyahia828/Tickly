using Microsoft.EntityFrameworkCore.Metadata.Builders;
using Tickly.Api.Users;

namespace Tickly.Api.Database.Configurations;

internal sealed class RefreshTokenConfiguration
    : UserTokenConfiguration<RefreshToken>
{
    public override void Configure(EntityTypeBuilder<RefreshToken> builder)
    {
        base.Configure(builder);

        builder.ToTable("refresh_tokens", Schemas.Auth);

        builder.Property(x => x.Token).HasMaxLength(100);

        builder.Property(x => x.DeviceName).HasMaxLength(100);

        builder.HasIndex(x => new { x.UserId, x.DeviceId }).IsUnique();

        builder.HasIndex(x => x.Token).IsUnique();
    }
}
