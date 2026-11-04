using Microsoft.EntityFrameworkCore.Metadata.Builders;
using Tickly.Api.Scoring;
using Tickly.Api.Users;

namespace Tickly.Api.Database.Configurations;

internal sealed class UserProgressConfiguration : IEntityTypeConfiguration<UserProgress>
{
    public void Configure(EntityTypeBuilder<UserProgress> builder)
    {
        builder.ToTable("user_progress", Schemas.Scoring);

        builder.HasKey(x => x.Id);
        builder.Property(x => x.Id).ValueGeneratedNever();

        builder.Property(x => x.Points).HasDefaultValue(0);
        builder.Property(x => x.Level).HasDefaultValue(1);

        builder.HasIndex(x => x.UserId).IsUnique();

        builder.HasOne<User>()
            .WithMany()
            .HasForeignKey(x => x.UserId)
            .OnDelete(DeleteBehavior.Cascade);
    }
}
