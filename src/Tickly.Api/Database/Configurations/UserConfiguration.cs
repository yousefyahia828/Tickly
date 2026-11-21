using Microsoft.EntityFrameworkCore.Metadata.Builders;
using Tickly.Api.Users;

namespace Tickly.Api.Database.Configurations;

internal sealed class UserConfiguration : IEntityTypeConfiguration<User>
{
    public const string UseEmailIndexName = "ix_users_email";
    
    public void Configure(EntityTypeBuilder<User> builder)
    {
        builder.ToTable("users", Schemas.Auth);

        builder.HasKey(x => x.Id);

        builder.Property(x => x.Id).ValueGeneratedNever();

        builder.Property(x => x.FirstName).HasMaxLength(20).IsRequired();
        builder.Property(x => x.FirstName).HasMaxLength(20).IsRequired();

        builder.Property(x => x.Email).HasMaxLength(254).IsRequired();

        builder.HasIndex(x => x.Email).IsUnique().HasDatabaseName(UseEmailIndexName);
    }
}
