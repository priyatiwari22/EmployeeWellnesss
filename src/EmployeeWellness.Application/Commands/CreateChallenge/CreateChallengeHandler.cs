using System.Text.Json;
using EmployeeWellness.Caching.Services.Interfaces;
using EmployeeWellness.Domain.Common;
using EmployeeWellness.Domain.DTOs.Responses;
using EmployeeWellness.Domain.Entities;
using EmployeeWellness.Domain.Events;
using EmployeeWellness.Infrastructure.Persistence.Interfaces;
using EmployeeWellness.Infrastructure.Persistence.Repositories.Interfaces;
using MediatR;
using Microsoft.Extensions.Logging;

namespace EmployeeWellness.Application.Commands.CreateChallenge;

public class CreateChallengeHandler : IRequestHandler<CreateChallengeCommand, Result<ChallengeResponse>>
{
    private readonly IChallengeRepository _challengeRepository;
    private readonly IOutboxRepository _outboxRepository;
    private readonly IUnitOfWork _unitOfWork;
    private readonly ILeaderboardService _leaderboardService;
    private readonly ILogger<CreateChallengeHandler> _logger;

    public CreateChallengeHandler(
        IChallengeRepository challengeRepository,
        IOutboxRepository outboxRepository,
        IUnitOfWork unitOfWork,
        ILeaderboardService leaderboardService,
        ILogger<CreateChallengeHandler> logger)
    {
        _challengeRepository = challengeRepository;
        _outboxRepository = outboxRepository;
        _unitOfWork = unitOfWork;
        _leaderboardService = leaderboardService;
        _logger = logger;
    }

    public async Task<Result<ChallengeResponse>> Handle(CreateChallengeCommand request, CancellationToken cancellationToken)
    {
        var challenge = new Challenge
        {
            Id = Guid.NewGuid(),
            Name = request.Name,
            Goal = request.Goal,
            StartDate = request.StartDate.ToUniversalTime(),
            EndDate = request.EndDate.ToUniversalTime(),
            CreatedAt = DateTime.UtcNow,
            IsActive = true
        };

        await _challengeRepository.AddAsync(challenge, cancellationToken);

        // Create outbox message for the event
        var challengeCreatedEvent = new ChallengeCreatedEvent
        {
            EventId = Guid.NewGuid(),
            OccurredAt = DateTime.UtcNow,
            ChallengeId = challenge.Id,
            Name = challenge.Name,
            Goal = challenge.Goal,
            StartDate = challenge.StartDate,
            EndDate = challenge.EndDate
        };

        var outboxMessage = new OutboxMessage
        {
            Id = Guid.NewGuid(),
            EventType = nameof(ChallengeCreatedEvent),
            Payload = JsonSerializer.Serialize(challengeCreatedEvent),
            CreatedAt = DateTime.UtcNow
        };

        await _outboxRepository.AddAsync(outboxMessage, cancellationToken);

        await _unitOfWork.SaveChangesAsync(cancellationToken);

        // Initialize leaderboard in Redis with expiry
        // This is a non-critical operation - if it fails, the challenge is still created
        // The ChallengeCreatedConsumer will also attempt to initialize the leaderboard
        try
        {
            await _leaderboardService.SetExpiryAsync(challenge.Id, challenge.EndDate);
        }
        catch (Exception ex)
        {
            _logger.LogWarning(ex, "Failed to set leaderboard expiry for challenge {ChallengeId}. This will be retried by the background consumer.", challenge.Id);
        }

        return Result<ChallengeResponse>.Success(new ChallengeResponse
        {
            Id = challenge.Id,
            Name = challenge.Name,
            Goal = challenge.Goal,
            StartDate = challenge.StartDate,
            EndDate = challenge.EndDate,
            CreatedAt = challenge.CreatedAt,
            IsActive = challenge.IsActive,
            ParticipantCount = 0
        });
    }
}
