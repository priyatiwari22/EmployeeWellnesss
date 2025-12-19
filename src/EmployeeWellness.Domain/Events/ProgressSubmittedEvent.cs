namespace EmployeeWellness.Domain.Events;

public class ProgressSubmittedEvent : IDomainEvent
{
    public Guid EventId { get; set; } = Guid.NewGuid();
    public DateTime OccurredAt { get; set; } = DateTime.UtcNow;
    public Guid ChallengeId { get; set; }
    public Guid UserId { get; set; }
    public Guid ParticipantId { get; set; }
    public double Value { get; set; }
    public DateTime Timestamp { get; set; }
}
