using Microsoft.EntityFrameworkCore.Metadata.Builders;
using Tickly.Api.Outbox;

namespace Tickly.Api.Database.Configurations;

internal sealed class OutboxMessageConfiguration : IEntityTypeConfiguration<OutboxMessage>
{
    public void Configure(EntityTypeBuilder<OutboxMessage> builder)
    {
        builder.ToTable("outbox_messages", Schemas.Messaging);

        builder.HasKey(x => x.Id);

        builder.Property(x => x.Id).ValueGeneratedNever();

        builder.Property(x => x.Error).HasMaxLength(4000);

        builder.HasIndex(x => new { x.ProcessedOnUtc, x.RetryCount, })
            .IncludeProperties(x => x.CreatedOnUtc);
    }
}