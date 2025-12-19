namespace EmployeeWellness.Domain.DTOs.Responses;

public class ActiveChallengeDto
{
    public Guid ChallengeId { get; set; }
    public string Name { get; set; } = null!;
    public string Goal { get; set; } = null!;
    public DateTime StartDate { get; set; }
    public DateTime EndDate { get; set; }
    public double UserProgress { get; set; }
    public int? UserRank { get; set; }
    public int TotalParticipants { get; set; }
}
