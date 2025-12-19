namespace EmployeeWellness.Domain.DTOs.Responses;

public class UserResponse
{
    public Guid Id { get; set; }
    public string Username { get; set; } = null!;
    public string Email { get; set; } = null!;
    public string FirstName { get; set; } = null!;
    public string LastName { get; set; } = null!;
    public bool IsActive { get; set; }
    public DateTime CreatedAt { get; set; }
    public List<string> Roles { get; set; } = new();
    public Guid? ParticipantId { get; set; }
    public Guid? ChallengeId { get; set; }
    public string? ChallengeName { get; set; }
}
