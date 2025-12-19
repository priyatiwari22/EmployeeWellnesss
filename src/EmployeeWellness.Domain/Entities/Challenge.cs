namespace EmployeeWellness.Domain.Entities;

public class Challenge
{
    public Guid Id { get; set; }
    public string Name { get; set; } = null!;
    public string Goal { get; set; } = null!;
    public DateTime StartDate { get; set; }
    public DateTime EndDate { get; set; }
    public DateTime CreatedAt { get; set; }
    public bool IsActive { get; set; }

    // Navigation properties
    public ICollection<Participant> Participants { get; set; } = new List<Participant>();

    // Domain methods
    public bool IsCurrentlyActive()
    {
        var now = DateTime.UtcNow;
        return IsActive && now >= StartDate && now <= EndDate;
    }

    public bool HasEnded()
    {
        return DateTime.UtcNow > EndDate;
    }

    public bool HasStarted()
    {
        return DateTime.UtcNow >= StartDate;
    }
}
