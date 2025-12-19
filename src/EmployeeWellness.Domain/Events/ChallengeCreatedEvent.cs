namespace EmployeeWellness.Domain.Events;

public class ChallengeCreatedEvent : IDomainEvent
{
    public Guid EventId { get; set; } = Guid.NewGuid();
    public DateTime OccurredAt { get; set; } = DateTime.UtcNow;
    public Guid ChallengeId { get; set; }
    public string Name { get; set; } = null!;
    public string Goal { get; set; } = null!;
    public DateTime StartDate { get; set; }
    public DateTime EndDate { get; set; }
}
