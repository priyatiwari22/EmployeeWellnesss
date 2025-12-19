namespace EmployeeWellness.Domain.DTOs.Responses;

public class ChallengeResponse
{
    public Guid Id { get; set; }
    public string Name { get; set; } = null!;
    public string Goal { get; set; } = null!;
    public DateTime StartDate { get; set; }
    public DateTime EndDate { get; set; }
    public DateTime CreatedAt { get; set; }
    public bool IsActive { get; set; }
    public int ParticipantCount { get; set; }
}
