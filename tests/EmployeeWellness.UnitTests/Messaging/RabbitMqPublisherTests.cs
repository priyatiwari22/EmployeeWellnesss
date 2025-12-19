using System.Text.Json;
using EmployeeWellness.Domain.Events;
using EmployeeWellness.Messaging.Services;
using FluentAssertions;
using MassTransit;
using Moq;
using Xunit;

namespace EmployeeWellness.UnitTests.Messaging;

public class RabbitMqPublisherTests
{
    private readonly Mock<IPublishEndpoint> _publishEndpointMock;
    private readonly RabbitMqPublisher _publisher;

    public RabbitMqPublisherTests()
    {
        _publishEndpointMock = new Mock<IPublishEndpoint>();
        _publisher = new RabbitMqPublisher(_publishEndpointMock.Object);
    }

    [Fact]
    public async Task PublishAsync_ValidProgressSubmittedEvent_PublishesToEndpoint()
    {
        // Arrange
        var progressEvent = new ProgressSubmittedEvent
        {
            EventId = Guid.NewGuid(),
            OccurredAt = DateTime.UtcNow,
            ChallengeId = Guid.NewGuid(),
            UserId = Guid.NewGuid(),
            Value = 100.0,
            Timestamp = DateTime.UtcNow
        };

        var payload = JsonSerializer.Serialize(progressEvent);

        ProgressSubmittedEvent? capturedEvent = null;
        _publishEndpointMock
            .Setup(x => x.Publish(It.IsAny<ProgressSubmittedEvent>(), It.IsAny<CancellationToken>()))
            .Callback<object, CancellationToken>((evt, _) => capturedEvent = evt as ProgressSubmittedEvent)
            .Returns(Task.CompletedTask);

        // Act
        await _publisher.PublishAsync(nameof(ProgressSubmittedEvent), payload, CancellationToken.None);

        // Assert
        _publishEndpointMock.Verify(
            x => x.Publish(It.IsAny<ProgressSubmittedEvent>(), It.IsAny<CancellationToken>()),
            Times.Once);

        capturedEvent.Should().NotBeNull();
        capturedEvent!.EventId.Should().Be(progressEvent.EventId);
        capturedEvent.ChallengeId.Should().Be(progressEvent.ChallengeId);
        capturedEvent.UserId.Should().Be(progressEvent.UserId);
        capturedEvent.Value.Should().Be(progressEvent.Value);
    }

    [Fact]
    public async Task PublishAsync_ValidChallengeCreatedEvent_PublishesToEndpoint()
    {
        // Arrange
        var challengeEvent = new ChallengeCreatedEvent
        {
            EventId = Guid.NewGuid(),
            OccurredAt = DateTime.UtcNow,
            ChallengeId = Guid.NewGuid(),
            Name = "Test Challenge",
            StartDate = DateTime.UtcNow,
            EndDate = DateTime.UtcNow.AddDays(7)
        };

        var payload = JsonSerializer.Serialize(challengeEvent);

        // Act
        await _publisher.PublishAsync(nameof(ChallengeCreatedEvent), payload, CancellationToken.None);

        // Assert
        _publishEndpointMock.Verify(
            x => x.Publish(It.IsAny<ChallengeCreatedEvent>(), It.IsAny<CancellationToken>()),
            Times.Once);
    }

    [Fact]
    public async Task PublishAsync_UnknownEventType_ThrowsArgumentException()
    {
        // Arrange
        var payload = "{}";

        // Act & Assert
        var exception = await Assert.ThrowsAsync<ArgumentException>(() =>
            _publisher.PublishAsync("UnknownEventType", payload, CancellationToken.None));

        exception.Message.Should().Contain("Unknown event type");
        exception.Message.Should().Contain("UnknownEventType");
    }

    [Fact]
    public async Task PublishAsync_InvalidJsonPayload_ThrowsInvalidOperationException()
    {
        // Arrange
        var invalidPayload = "not valid json";

        // Act & Assert
        await Assert.ThrowsAsync<JsonException>(() =>
            _publisher.PublishAsync(nameof(ProgressSubmittedEvent), invalidPayload, CancellationToken.None));

        _publishEndpointMock.Verify(
            x => x.Publish(It.IsAny<ProgressSubmittedEvent>(), It.IsAny<CancellationToken>()),
            Times.Never);
    }

    [Fact]
    public async Task PublishAsync_NullDeserializationResult_ThrowsInvalidOperationException()
    {
        // Arrange - "null" is valid JSON that deserializes to null
        var nullPayload = "null";

        // Act & Assert
        var exception = await Assert.ThrowsAsync<InvalidOperationException>(() =>
            _publisher.PublishAsync(nameof(ProgressSubmittedEvent), nullPayload, CancellationToken.None));

        exception.Message.Should().Contain("Failed to deserialize");
        exception.Message.Should().Contain(nameof(ProgressSubmittedEvent));

        _publishEndpointMock.Verify(
            x => x.Publish(It.IsAny<ProgressSubmittedEvent>(), It.IsAny<CancellationToken>()),
            Times.Never);
    }

    [Fact]
    public async Task PublishAsync_EmptyJsonObject_DeserializesWithDefaults()
    {
        // Arrange - "{}" is valid JSON that creates an object with default values
        var emptyObjectPayload = "{}";

        ProgressSubmittedEvent? capturedEvent = null;
        _publishEndpointMock
            .Setup(x => x.Publish(It.IsAny<ProgressSubmittedEvent>(), It.IsAny<CancellationToken>()))
            .Callback<object, CancellationToken>((evt, _) => capturedEvent = evt as ProgressSubmittedEvent)
            .Returns(Task.CompletedTask);

        // Act
        await _publisher.PublishAsync(nameof(ProgressSubmittedEvent), emptyObjectPayload, CancellationToken.None);

        // Assert - Should publish with default values (not null)
        _publishEndpointMock.Verify(
            x => x.Publish(It.IsAny<ProgressSubmittedEvent>(), It.IsAny<CancellationToken>()),
            Times.Once);

        capturedEvent.Should().NotBeNull();
    }

    [Fact]
    public async Task PublishAsync_GenericMethod_PublishesDirectly()
    {
        // Arrange
        var progressEvent = new ProgressSubmittedEvent
        {
            EventId = Guid.NewGuid(),
            ChallengeId = Guid.NewGuid(),
            UserId = Guid.NewGuid(),
            Value = 50.0,
            Timestamp = DateTime.UtcNow
        };

        // Act
        await _publisher.PublishAsync(progressEvent, CancellationToken.None);

        // Assert
        _publishEndpointMock.Verify(
            x => x.Publish(progressEvent, It.IsAny<CancellationToken>()),
            Times.Once);
    }

    [Fact]
    public async Task PublishAsync_CaseInsensitiveDeserialization_WorksCorrectly()
    {
        // Arrange - Use lowercase property names to test case insensitivity
        var eventId = Guid.NewGuid();
        var challengeId = Guid.NewGuid();
        var userId = Guid.NewGuid();

        var lowercasePayload = $@"{{
            ""eventid"": ""{eventId}"",
            ""challengeid"": ""{challengeId}"",
            ""userid"": ""{userId}"",
            ""value"": 75.5,
            ""timestamp"": ""{DateTime.UtcNow:O}""
        }}";

        ProgressSubmittedEvent? capturedEvent = null;
        _publishEndpointMock
            .Setup(x => x.Publish(It.IsAny<ProgressSubmittedEvent>(), It.IsAny<CancellationToken>()))
            .Callback<object, CancellationToken>((evt, _) => capturedEvent = evt as ProgressSubmittedEvent)
            .Returns(Task.CompletedTask);

        // Act
        await _publisher.PublishAsync(nameof(ProgressSubmittedEvent), lowercasePayload, CancellationToken.None);

        // Assert
        capturedEvent.Should().NotBeNull();
        capturedEvent!.EventId.Should().Be(eventId);
        capturedEvent.ChallengeId.Should().Be(challengeId);
        capturedEvent.UserId.Should().Be(userId);
        capturedEvent.Value.Should().Be(75.5);
    }
}
