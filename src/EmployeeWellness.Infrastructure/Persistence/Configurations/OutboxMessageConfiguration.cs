using EmployeeWellness.Domain.Entities;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;

namespace EmployeeWellness.Infrastructure.Persistence.Configurations;

public class OutboxMessageConfiguration : IEntityTypeConfiguration<OutboxMessage>
{
    public void Configure(EntityTypeBuilder<OutboxMessage> builder)
    {
        builder.ToTable("OutboxMessages");

        builder.HasKey(o => o.Id);

        builder.Property(o => o.Id)
            .ValueGeneratedNever();

        builder.Property(o => o.EventType)
            .IsRequired()
            .HasMaxLength(200);

        builder.Property(o => o.Payload)
            .IsRequired()
            .HasColumnType("nvarchar(max)");

        builder.Property(o => o.CreatedAt)
            .IsRequired();

        builder.Property(o => o.ProcessedAt)
            .IsRequired(false);

        builder.Property(o => o.RetryCount)
            .IsRequired()
            .HasDefaultValue(0);

        // Index for processing unprocessed messages
        builder.HasIndex(o => new { o.ProcessedAt, o.CreatedAt })
            .HasDatabaseName("IX_OutboxMessages_Processing");

        // Index for retry logic
        builder.HasIndex(o => new { o.ProcessedAt, o.RetryCount })
            .HasDatabaseName("IX_OutboxMessages_Retry");
    }
}
