using Microsoft.EntityFrameworkCore.Metadata.Builders;
using Tickly.Api.Pomodoro;
using Tickly.Api.Todos;
using Tickly.Api.Users;

namespace Tickly.Api.Database.Configurations;

internal sealed class PomodoroSessionConfiguration : IEntityTypeConfiguration<PomodoroSession>
{
    public void Configure(EntityTypeBuilder<PomodoroSession> builder)
    {
        builder.ToTable("pomodoro_sessions", Schemas.Pomodoro);

        builder.HasKey(x => x.Id);
        builder.Property(x => x.Id).ValueGeneratedNever();

        builder.Property(x => x.Status)
            .HasConversion<string>()
            .HasMaxLength(20)
            .IsRequired();

        builder.Ignore(x => x.FocusEndsOnUtc);

        builder.HasOne<User>()
            .WithMany()
            .HasForeignKey(x => x.UserId)
            .OnDelete(DeleteBehavior.Cascade);

        builder.HasOne<TodoItem>()
            .WithMany()
            .HasForeignKey(x => x.TodoItemId)
            .OnDelete(DeleteBehavior.Cascade);

        // One running session per user. The database is the final guard against two
        // requests starting a session at the same time.
        builder.HasIndex(x => x.UserId)
            .IsUnique()
            .HasFilter("status = 'Running'")
            .HasDatabaseName("ix_pomodoro_sessions_user_running");

        // History per user, newest first
        builder.HasIndex(x => new { x.UserId, x.StartedOnUtc })
            .IsDescending(false, true);

        // Break lock lookup
        builder.HasIndex(x => new { x.UserId, x.BreakEndsOnUtc });

        // The job scans running sessions only
        builder.HasIndex(x => x.StartedOnUtc)
            .HasFilter("status = 'Running'")
            .HasDatabaseName("ix_pomodoro_sessions_running_started");
    }
}
