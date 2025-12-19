namespace EmployeeWellness.Domain.DTOs.Responses;

public class LeaderboardResponse
{
    public Guid ChallengeId { get; set; }
    public string ChallengeName { get; set; } = null!;
    public List<LeaderboardEntryDto> Entries { get; set; } = new();
    public DateTime GeneratedAt { get; set; }
}
