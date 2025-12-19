namespace EmployeeWellness.Domain.Entities;

public class Participant
{
    public Guid Id { get; set; }
    public Guid UserId { get; set; }
    public Guid ChallengeId { get; set; }
    public DateTime JoinedAt { get; set; }
    public double TotalProgress { get; set; }

    // Concurrency token for optimistic locking
    public byte[] RowVersion { get; set; } = null!;

    // Navigation properties
    public User User { get; set; } = null!;
    public Challenge Challenge { get; set; } = null!;
    public ICollection<ProgressEntry> ProgressEntries { get; set; } = new List<ProgressEntry>();

    // Domain methods
    public void AddProgress(double value)
    {
        if (value < 0)
            throw new ArgumentException("Progress value cannot be negative.", nameof(value));

        TotalProgress += value;
    }
}
