namespace EmployeeWellness.Domain.DTOs.Requests;

public class AddUserWithChallengeRequest
{
    public Guid UserId { get; set; }
    public Guid ChallengeId { get; set; }
}
