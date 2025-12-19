namespace EmployeeWellness.Domain.DTOs.Requests;

public class EnrollUserRequest
{
    public Guid AdminUserId { get; set; }
    public Guid UserId { get; set; }
    public Guid ChallengeId { get; set; }
}
