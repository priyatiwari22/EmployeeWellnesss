using EmployeeWellness.Application.Commands.SubmitProgress;
using EmployeeWellness.Domain.Entities;
using EmployeeWellness.Infrastructure.Persistence.Interfaces;
using EmployeeWellness.Infrastructure.Persistence.Repositories.Interfaces;
using FluentAssertions;
using Moq;
using Xunit;

namespace EmployeeWellness.UnitTests.Commands;

public class SubmitProgressHandlerTests
{
    private readonly Mock<IChallengeRepository> _challengeRepositoryMock;
    private readonly Mock<IParticipantRepository> _participantRepositoryMock;
    private readonly Mock<IProgressEntryRepository> _progressEntryRepositoryMock;
    private readonly Mock<IUnitOfWork> _unitOfWorkMock;
    private readonly SubmitProgressHandler _handler;

    public SubmitProgressHandlerTests()
    {
        _challengeRepositoryMock = new Mock<IChallengeRepository>();
        _participantRepositoryMock = new Mock<IParticipantRepository>();
        _progressEntryRepositoryMock = new Mock<IProgressEntryRepository>();
        _unitOfWorkMock = new Mock<IUnitOfWork>();

        _handler = new SubmitProgressHandler(
            _challengeRepositoryMock.Object,
            _participantRepositoryMock.Object,
            _progressEntryRepositoryMock.Object,
            _unitOfWorkMock.Object);
    }

    [Fact]
    public async Task Handle_ValidProgress_ReturnsSuccessResponse()
    {
        // Arrange
        var challengeId = Guid.NewGuid();
        var userId = Guid.NewGuid();
        var challenge = new Challenge
        {
            Id = challengeId,
            Name = "Test Challenge",
            IsActive = true,
            StartDate = DateTime.UtcNow.AddDays(-1),
            EndDate = DateTime.UtcNow.AddDays(7)
        };

        var participant = new Participant
        {
            Id = Guid.NewGuid(),
            UserId = userId,
            ChallengeId = challengeId,
            JoinedAt = DateTime.UtcNow.AddDays(-1),
            TotalProgress = 0
        };

        var command = new SubmitProgressCommand(challengeId, userId, 100.0, DateTime.UtcNow);

        _challengeRepositoryMock
            .Setup(x => x.GetByIdAsync(challengeId, It.IsAny<CancellationToken>()))
            .ReturnsAsync(challenge);

        _participantRepositoryMock
            .Setup(x => x.GetByUserAndChallengeAsync(userId, challengeId, It.IsAny<CancellationToken>()))
            .ReturnsAsync(participant);

        ProgressEntry? capturedEntry = null;
        _progressEntryRepositoryMock
            .Setup(x => x.AddAsync(It.IsAny<ProgressEntry>(), It.IsAny<CancellationToken>()))
            .Callback<ProgressEntry, CancellationToken>((entry, _) => capturedEntry = entry)
            .Returns(Task.CompletedTask);

        // Act
        var result = await _handler.Handle(command, CancellationToken.None);

        // Assert
        result.Should().NotBeNull();
        result.IsSuccess.Should().BeTrue();
        result.Value.Should().NotBeNull();
        result.Value!.ChallengeId.Should().Be(challengeId);
        result.Value.UserId.Should().Be(userId);
        result.Value.Message.Should().Contain("successfully");

        capturedEntry.Should().NotBeNull();
        capturedEntry!.ParticipantId.Should().Be(participant.Id);
        capturedEntry.Value.Should().Be(100.0);

        participant.TotalProgress.Should().Be(100.0);

        _unitOfWorkMock.Verify(x => x.SaveChangesAsync(It.IsAny<CancellationToken>()), Times.Once);
    }

    [Fact]
    public async Task Handle_ChallengeNotFound_ReturnsFailure()
    {
        // Arrange
        var challengeId = Guid.NewGuid();
        var command = new SubmitProgressCommand(challengeId, Guid.NewGuid(), 100.0, DateTime.UtcNow);

        _challengeRepositoryMock
            .Setup(x => x.GetByIdAsync(challengeId, It.IsAny<CancellationToken>()))
            .ReturnsAsync((Challenge?)null);

        // Act
        var result = await _handler.Handle(command, CancellationToken.None);

        // Assert
        result.IsFailure.Should().BeTrue();
        result.ErrorMessage.Should().Contain("not found");

        _progressEntryRepositoryMock.Verify(
            x => x.AddAsync(It.IsAny<ProgressEntry>(), It.IsAny<CancellationToken>()),
            Times.Never);
    }

    [Fact]
    public async Task Handle_InactiveChallenge_ReturnsFailure()
    {
        // Arrange
        var challengeId = Guid.NewGuid();
        var challenge = new Challenge
        {
            Id = challengeId,
            Name = "Inactive Challenge",
            IsActive = false,
            StartDate = DateTime.UtcNow.AddDays(-1),
            EndDate = DateTime.UtcNow.AddDays(7)
        };

        var command = new SubmitProgressCommand(challengeId, Guid.NewGuid(), 100.0, DateTime.UtcNow);

        _challengeRepositoryMock
            .Setup(x => x.GetByIdAsync(challengeId, It.IsAny<CancellationToken>()))
            .ReturnsAsync(challenge);

        // Act
        var result = await _handler.Handle(command, CancellationToken.None);

        // Assert
        result.IsFailure.Should().BeTrue();
        result.ErrorMessage.Should().Contain("inactive");
    }

    [Fact]
    public async Task Handle_ChallengeNotStarted_ReturnsFailure()
    {
        // Arrange
        var challengeId = Guid.NewGuid();
        var challenge = new Challenge
        {
            Id = challengeId,
            Name = "Future Challenge",
            IsActive = true,
            StartDate = DateTime.UtcNow.AddDays(1),
            EndDate = DateTime.UtcNow.AddDays(7)
        };

        var command = new SubmitProgressCommand(challengeId, Guid.NewGuid(), 100.0, DateTime.UtcNow);

        _challengeRepositoryMock
            .Setup(x => x.GetByIdAsync(challengeId, It.IsAny<CancellationToken>()))
            .ReturnsAsync(challenge);

        // Act
        var result = await _handler.Handle(command, CancellationToken.None);

        // Assert
        result.IsFailure.Should().BeTrue();
        result.ErrorMessage.Should().Contain("not started");
    }

    [Fact]
    public async Task Handle_ChallengeEnded_ReturnsFailure()
    {
        // Arrange
        var challengeId = Guid.NewGuid();
        var challenge = new Challenge
        {
            Id = challengeId,
            Name = "Ended Challenge",
            IsActive = true,
            StartDate = DateTime.UtcNow.AddDays(-7),
            EndDate = DateTime.UtcNow.AddDays(-1)
        };

        var command = new SubmitProgressCommand(challengeId, Guid.NewGuid(), 100.0, DateTime.UtcNow);

        _challengeRepositoryMock
            .Setup(x => x.GetByIdAsync(challengeId, It.IsAny<CancellationToken>()))
            .ReturnsAsync(challenge);

        // Act
        var result = await _handler.Handle(command, CancellationToken.None);

        // Assert
        result.IsFailure.Should().BeTrue();
        result.ErrorMessage.Should().Contain("ended");
    }

    [Fact]
    public async Task Handle_CreatesProgressEntryWithCorrectValues()
    {
        // Arrange
        var challengeId = Guid.NewGuid();
        var userId = Guid.NewGuid();
        var challenge = new Challenge
        {
            Id = challengeId,
            Name = "Test Challenge",
            IsActive = true,
            StartDate = DateTime.UtcNow.AddDays(-1),
            EndDate = DateTime.UtcNow.AddDays(7)
        };

        var participant = new Participant
        {
            Id = Guid.NewGuid(),
            UserId = userId,
            ChallengeId = challengeId,
            JoinedAt = DateTime.UtcNow.AddDays(-1),
            TotalProgress = 50.0
        };

        var timestamp = DateTime.UtcNow;
        var command = new SubmitProgressCommand(challengeId, userId, 50.0, timestamp);

        _challengeRepositoryMock
            .Setup(x => x.GetByIdAsync(challengeId, It.IsAny<CancellationToken>()))
            .ReturnsAsync(challenge);

        _participantRepositoryMock
            .Setup(x => x.GetByUserAndChallengeAsync(userId, challengeId, It.IsAny<CancellationToken>()))
            .ReturnsAsync(participant);

        ProgressEntry? capturedEntry = null;
        _progressEntryRepositoryMock
            .Setup(x => x.AddAsync(It.IsAny<ProgressEntry>(), It.IsAny<CancellationToken>()))
            .Callback<ProgressEntry, CancellationToken>((entry, _) => capturedEntry = entry)
            .Returns(Task.CompletedTask);

        // Act
        var result = await _handler.Handle(command, CancellationToken.None);

        // Assert
        result.IsSuccess.Should().BeTrue();
        capturedEntry.Should().NotBeNull();
        capturedEntry!.ParticipantId.Should().Be(participant.Id);
        capturedEntry.Value.Should().Be(50.0);
        capturedEntry.Id.Should().NotBeEmpty();
        capturedEntry.ProcessedAt.Should().BeCloseTo(DateTime.UtcNow, TimeSpan.FromSeconds(5));

        // Verify participant progress was updated
        participant.TotalProgress.Should().Be(100.0); // 50 + 50
    }

    [Fact]
    public async Task Handle_ParticipantNotFound_ReturnsFailure()
    {
        // Arrange
        var challengeId = Guid.NewGuid();
        var userId = Guid.NewGuid();
        var challenge = new Challenge
        {
            Id = challengeId,
            Name = "Test Challenge",
            IsActive = true,
            StartDate = DateTime.UtcNow.AddDays(-1),
            EndDate = DateTime.UtcNow.AddDays(7)
        };

        var command = new SubmitProgressCommand(challengeId, userId, 100.0, DateTime.UtcNow);

        _challengeRepositoryMock
            .Setup(x => x.GetByIdAsync(challengeId, It.IsAny<CancellationToken>()))
            .ReturnsAsync(challenge);

        _participantRepositoryMock
            .Setup(x => x.GetByUserAndChallengeAsync(userId, challengeId, It.IsAny<CancellationToken>()))
            .ReturnsAsync((Participant?)null);

        // Act
        var result = await _handler.Handle(command, CancellationToken.None);

        // Assert
        result.IsFailure.Should().BeTrue();
        result.ErrorMessage.Should().Contain("not enrolled");

        _progressEntryRepositoryMock.Verify(
            x => x.AddAsync(It.IsAny<ProgressEntry>(), It.IsAny<CancellationToken>()),
            Times.Never);
    }
}
