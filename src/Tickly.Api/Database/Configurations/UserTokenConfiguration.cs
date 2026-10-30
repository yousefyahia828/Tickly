using Microsoft.EntityFrameworkCore.Metadata.Builders;
using Tickly.Api.Users;

namespace Tickly.Api.Database.Configurations;

internal class UserTokenConfiguration<TUserToken>
    : IEntityTypeConfiguration<TUserToken>
    where TUserToken : UserToken
{
    public virtual void Configure(EntityTypeBuilder<TUserToken> builder)
    {
        builder.HasKey(x => x.Id);

        builder.Property(x => x.Id).ValueGeneratedNever();

        builder.HasOne(x => x.User)
               .WithMany()
               .HasForeignKey(x => x.UserId)
               .OnDelete(DeleteBehavior.Cascade);

        builder.HasIndex(x => x.ExpiresOnUtc);
    }
}
