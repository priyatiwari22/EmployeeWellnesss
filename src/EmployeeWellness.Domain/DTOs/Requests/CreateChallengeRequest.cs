namespace EmployeeWellness.Domain.DTOs.Requests;

public class CreateChallengeRequest
{
    public Guid RequestingUserId { get; set; }
    public string Name { get; set; } = null!;
    public string Goal { get; set; } = null!;
    public DateTime StartDate { get; set; }
    public DateTime EndDate { get; set; }
}
