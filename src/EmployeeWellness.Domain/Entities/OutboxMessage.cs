namespace EmployeeWellness.Domain.Entities;

public class OutboxMessage
{
    public Guid Id { get; set; }
    public string EventType { get; set; } = null!;
    public string Payload { get; set; } = null!;
    public DateTime CreatedAt { get; set; }
    public DateTime? ProcessedAt { get; set; }
    public int RetryCount { get; set; }

    // Domain methods
    public bool IsProcessed => ProcessedAt.HasValue;

    public bool CanRetry(int maxRetries = 5)
    {
        return !IsProcessed && RetryCount < maxRetries;
    }

    public void MarkAsProcessed()
    {
        ProcessedAt = DateTime.UtcNow;
    }

    public void IncrementRetry()
    {
        RetryCount++;
    }
}
