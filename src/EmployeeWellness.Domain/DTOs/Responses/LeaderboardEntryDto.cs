namespace EmployeeWellness.Domain.DTOs.Responses;

public class LeaderboardEntryDto
{
    public int Rank { get; set; }
    public Guid UserId { get; set; }
    public string? UserName { get; set; }
    public double TotalProgress { get; set; }
}
