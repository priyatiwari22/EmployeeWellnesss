namespace EmployeeWellness.Domain.Entities;

public class ProgressEntry
{
    public Guid Id { get; set; }
    public Guid ParticipantId { get; set; }
    public double Value { get; set; }
    public DateTime Timestamp { get; set; }
    public DateTime ProcessedAt { get; set; }

    // Navigation properties
    public Participant Participant { get; set; } = null!;
}
