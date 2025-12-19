using System.Text.Json;
using EmployeeWellness.Domain.Events;
using EmployeeWellness.Messaging.Services.Interfaces;
using MassTransit;

namespace EmployeeWellness.Messaging.Services;

public class RabbitMqPublisher : IMessagePublisher
{
    private readonly IPublishEndpoint _publishEndpoint;
    private readonly JsonSerializerOptions _jsonOptions;

    public RabbitMqPublisher(IPublishEndpoint publishEndpoint)
    {
        _publishEndpoint = publishEndpoint;
        _jsonOptions = new JsonSerializerOptions
        {
            PropertyNameCaseInsensitive = true
        };
    }

    public async Task PublishAsync<T>(T message, CancellationToken cancellationToken = default) where T : class
    {
        await _publishEndpoint.Publish(message, cancellationToken);
    }

    public async Task PublishAsync(string eventType, string payload, CancellationToken cancellationToken = default)
    {
        // Deserialize and publish based on event type
        switch (eventType)
        {
            case nameof(ProgressSubmittedEvent):
                var progressEvent = JsonSerializer.Deserialize<ProgressSubmittedEvent>(payload, _jsonOptions)
                    ?? throw new InvalidOperationException($"Failed to deserialize {nameof(ProgressSubmittedEvent)} from payload: {payload}");
                await _publishEndpoint.Publish(progressEvent, cancellationToken);
                break;

            case nameof(ChallengeCreatedEvent):
                var challengeEvent = JsonSerializer.Deserialize<ChallengeCreatedEvent>(payload, _jsonOptions)
                    ?? throw new InvalidOperationException($"Failed to deserialize {nameof(ChallengeCreatedEvent)} from payload: {payload}");
                await _publishEndpoint.Publish(challengeEvent, cancellationToken);
                break;

            default:
                throw new ArgumentException($"Unknown event type: {eventType}", nameof(eventType));
        }
    }
}
