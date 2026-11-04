using Microsoft.EntityFrameworkCore.Metadata.Builders;
using NpgsqlTypes;
using Tickly.Api.Todos;
using Tickly.Api.Users;

namespace Tickly.Api.Database.Configurations;

internal sealed class TodoItemConfiguration : IEntityTypeConfiguration<TodoItem>
{
    public void Configure(EntityTypeBuilder<TodoItem> builder)
    {
        builder.ToTable("todo_items", Schemas.Todos);

        builder.HasKey(x => x.Id);

        builder.Property(x => x.Id).ValueGeneratedNever();

        builder.Property(x => x.Title).HasMaxLength(100);
        builder.Property(x => x.Description).HasMaxLength(200);

        builder.Property(x => x.Priority).HasConversion(
            x => x.ToString(), x =>
            Enum.Parse<Priority>(x));

        builder.Property(x => x.OverdueReminderCount).HasDefaultValue(0);
        builder.Property(x => x.IsScored).HasDefaultValue(false);

        builder.Property<NpgsqlTsVector>("SearchVector").HasComputedColumnSql(
            """
            setweight(to_tsvector('simple', coalesce("title", '')), 'A') ||
            setweight(to_tsvector('simple', coalesce("description", '')), 'B')
            """,
            stored: true);

        builder.HasIndex("SearchVector").HasMethod("GIN");

        builder.HasOne<User>().WithMany().HasForeignKey(x => x.UserId).IsRequired();

        builder.HasIndex(t => new { t.UserId, t.DueOnUtc })
            .HasFilter("is_completed = false")
            .HasDatabaseName("ix_todo_items_due_active");
    }
}
