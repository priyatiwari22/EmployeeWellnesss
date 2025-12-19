namespace EmployeeWellness.Messaging.Services.Interfaces;

public interface IMessagePublisher
{
    Task PublishAsync<T>(T message, CancellationToken cancellationToken = default) where T : class;
    Task PublishAsync(string eventType, string payload, CancellationToken cancellationToken = default);
}
