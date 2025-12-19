using EmployeeWellness.Domain.Entities;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;

namespace EmployeeWellness.Infrastructure.Persistence.Configurations;

public class ChallengeConfiguration : IEntityTypeConfiguration<Challenge>
{ 
    public void Configure(EntityTypeBuilder<Challenge> builder)
    {
        builder.ToTable("Challenges");

        builder.HasKey(c => c.Id);

        builder.Property(c => c.Id)
            .ValueGeneratedNever();

        builder.Property(c => c.Name)
            .IsRequired()
            .HasMaxLength(200);

        builder.Property(c => c.Goal)
            .IsRequired()
            .HasMaxLength(500);

        builder.Property(c => c.StartDate)
            .IsRequired();

        builder.Property(c => c.EndDate)
            .IsRequired();

        builder.Property(c => c.CreatedAt)
            .IsRequired();

        builder.Property(c => c.IsActive)
            .IsRequired()
            .HasDefaultValue(true);

        // Indexes for query optimization
        builder.HasIndex(c => new { c.StartDate, c.EndDate })
            .HasDatabaseName("IX_Challenges_DateRange");

        builder.HasIndex(c => c.IsActive)
            .HasDatabaseName("IX_Challenges_IsActive");

        builder.HasIndex(c => new { c.IsActive, c.StartDate, c.EndDate })
            .HasDatabaseName("IX_Challenges_Active_DateRange");
    }
}
