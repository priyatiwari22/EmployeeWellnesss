namespace EmployeeWellness.Domain.DTOs.Responses;

public class ProgressResponse
{
    public Guid ChallengeId { get; set; }
    public Guid UserId { get; set; }
    public string Message { get; set; } = null!;
    public DateTime AcceptedAt { get; set; }
}
