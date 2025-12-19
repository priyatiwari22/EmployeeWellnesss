namespace EmployeeWellness.Domain.DTOs.Requests;

public class SubmitProgressRequest
{
    public Guid UserId { get; set; }
    public double Value { get; set; }
    public DateTime Timestamp { get; set; }
}
