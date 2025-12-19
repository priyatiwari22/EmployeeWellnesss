using EmployeeWellness.Domain.Entities;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;

namespace EmployeeWellness.Infrastructure.Persistence.Configurations;

public class ProgressEntryConfiguration : IEntityTypeConfiguration<ProgressEntry>
{
    public void Configure(EntityTypeBuilder<ProgressEntry> builder)
    {
        builder.ToTable("ProgressEntries");

        builder.HasKey(p => p.Id);

        builder.Property(p => p.Id)
            .ValueGeneratedNever();

        builder.Property(p => p.ParticipantId)
            .IsRequired();

        builder.Property(p => p.Value)
            .IsRequired();

        builder.Property(p => p.Timestamp)
            .IsRequired();

        builder.Property(p => p.ProcessedAt)
            .IsRequired();

        // Index for querying progress by participant and time (optimized for high-volume writes)
        builder.HasIndex(p => new { p.ParticipantId, p.Timestamp })
            .HasDatabaseName("IX_ProgressEntries_ParticipantTimestamp");

        // Index for batch processing queries
        builder.HasIndex(p => p.ProcessedAt)
            .HasDatabaseName("IX_ProgressEntries_ProcessedAt");

        // Relationship with Participant
        builder.HasOne(p => p.Participant)
            .WithMany(pt => pt.ProgressEntries)
            .HasForeignKey(p => p.ParticipantId)
            .OnDelete(DeleteBehavior.Cascade);
    }
}
