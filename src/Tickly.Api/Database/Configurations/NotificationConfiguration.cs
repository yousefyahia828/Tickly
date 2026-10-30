using Microsoft.EntityFrameworkCore.Metadata.Builders;
using Tickly.Api.Notifications;
using Tickly.Api.Users;

namespace Tickly.Api.Database.Configurations;

internal sealed class NotificationConfiguration
    : IEntityTypeConfiguration<Notification>
{
    public void Configure(EntityTypeBuilder<Notification> builder)
    {
        builder.ToTable("notifications", Schemas.Notifications);

        builder.HasKey(x => x.Id);
        builder.Property(x => x.Id).ValueGeneratedNever();

        builder.Property(x => x.UserId).IsRequired();

        builder.Property(x => x.Type)
            .IsRequired()
            .HasMaxLength(100);

        builder.Property(x => x.Title)
            .IsRequired()
            .HasMaxLength(200);

        builder.Property(x => x.Body)
            .HasMaxLength(2000);

        builder.Property(x => x.SubjectType)
            .HasMaxLength(100);

        builder.Property(x => x.DeduplicationKey)
            .HasMaxLength(200);

        builder.Property(x => x.CreatedOnUtc).IsRequired();

        builder.HasOne<User>()
            .WithMany()
            .HasForeignKey(x => x.UserId)
            .OnDelete(DeleteBehavior.Cascade);

        // Idempotent producers: one notification per (user, key).
        builder.HasIndex(x => new { x.UserId, x.DeduplicationKey })
            .IsUnique()
            .HasFilter("\"deduplication_key\" IS NOT NULL");

        // "Unread notifications for this user, newest first" and the unread badge count.
        builder.HasIndex(x => new { x.Id, x.UserId })
            .HasDatabaseName("ix_notifications_id_user_id_unread")
            .HasFilter("\"read_on_utc\" IS NULL");

        // Full history listing, paginated newest first.
        builder.HasIndex(x => new { x.Id, x.UserId })
            .HasDatabaseName("ix_notifications_id_user_id")
            .IsDescending(false, true);

        // Unread notifications count
        builder.HasIndex(x => new { x.UserId, x.ReadOnUtc })
            .HasDatabaseName("ix_notificatons_unread_count_user_id_read_on_utc")
            .HasFilter("\"read_on_utc\" IS NULL");
    }
}