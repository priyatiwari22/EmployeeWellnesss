using EmployeeWellness.Domain.Entities;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;

namespace EmployeeWellness.Infrastructure.Persistence.Configurations;

public class ParticipantConfiguration : IEntityTypeConfiguration<Participant>
{
    public void Configure(EntityTypeBuilder<Participant> builder)
    {
        builder.ToTable("Participants");

        builder.HasKey(p => p.Id);

        builder.Property(p => p.Id)
            .ValueGeneratedNever();

        builder.Property(p => p.UserId)
            .IsRequired();

        builder.Property(p => p.ChallengeId)
            .IsRequired();

        builder.Property(p => p.JoinedAt)
            .IsRequired();

        builder.Property(p => p.TotalProgress)
            .IsRequired()
            .HasDefaultValue(0);

        // Optimistic concurrency token
        builder.Property(p => p.RowVersion)
            .IsRowVersion()
            .IsConcurrencyToken();

        // Unique constraint: one user per challenge
        builder.HasIndex(p => new { p.UserId, p.ChallengeId })
            .IsUnique()
            .HasDatabaseName("IX_Participants_UserChallenge");

        // Index for leaderboard queries (descending by progress)
        builder.HasIndex(p => new { p.ChallengeId, p.TotalProgress })
            .IsDescending(false, true)
            .HasDatabaseName("IX_Participants_Leaderboard");

        // Index for user's participations
        builder.HasIndex(p => p.UserId)
            .HasDatabaseName("IX_Participants_UserId");

        // Relationship with Challenge
        builder.HasOne(p => p.Challenge)
            .WithMany(c => c.Participants)
            .HasForeignKey(p => p.ChallengeId)
            .OnDelete(DeleteBehavior.Cascade);

        // Relationship with User
        builder.HasOne(p => p.User)
            .WithMany(u => u.Participants)
            .HasForeignKey(p => p.UserId)
            .OnDelete(DeleteBehavior.Cascade);
    }
}
