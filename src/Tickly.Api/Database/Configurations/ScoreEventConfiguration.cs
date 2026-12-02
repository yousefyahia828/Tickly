using Microsoft.EntityFrameworkCore.Metadata.Builders;
using Tickly.Api.Scoring;
using Tickly.Api.Users;

namespace Tickly.Api.Database.Configurations;

internal sealed class ScoreEventConfiguration : IEntityTypeConfiguration<ScoreEvent>
{
    public void Configure(EntityTypeBuilder<ScoreEvent> builder)
    {
        builder.ToTable("score_events", Schemas.Scoring);

        builder.HasKey(x => x.Id);
        builder.Property(x => x.Id).ValueGeneratedNever();

        builder.Property(x => x.Type).IsRequired().HasMaxLength(50);
        builder.Property(x => x.Description).IsRequired().HasMaxLength(200);

        builder.Property(x => x.HiddenOnUtc).IsRequired(false);

        builder.HasOne<User>()
            .WithMany()
            .HasForeignKey(x => x.UserId)
            .OnDelete(DeleteBehavior.Cascade);

        // One completion row and one overdue row per todo: awarding is idempotent.
        builder.HasIndex(x => new { x.TodoItemId, x.Type }).IsUnique();

        // History per user, newest first
        builder.HasIndex(x => new { x.UserId, x.CreatedOnUtc })
            .IsDescending(false, true);
    }
}
