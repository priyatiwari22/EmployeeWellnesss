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

namespace EmployeeWellness.Application.Commands.CreateChallengeWithAccess;

public class CreateChallengeWithAccessHandler : IRequestHandler<CreateChallengeWithAccessCommand, Result<ChallengeResponse>>
{
    private readonly IUserRepository _userRepository;
    private readonly IChallengeRepository _challengeRepository;
    private readonly IOutboxRepository _outboxRepository;
    private readonly IUnitOfWork _unitOfWork;
    private readonly ILeaderboardService _leaderboardService;
    private readonly ILogger<CreateChallengeWithAccessHandler> _logger;

    public CreateChallengeWithAccessHandler(
        IUserRepository userRepository,
        IChallengeRepository challengeRepository,
        IOutboxRepository outboxRepository,
        IUnitOfWork unitOfWork,
        ILeaderboardService leaderboardService,
        ILogger<CreateChallengeWithAccessHandler> logger)
    {
        _userRepository = userRepository;
        _challengeRepository = challengeRepository;
        _outboxRepository = outboxRepository;
        _unitOfWork = unitOfWork;
        _leaderboardService = leaderboardService;
        _logger = logger;
    }

    public async Task<Result<ChallengeResponse>> Handle(CreateChallengeWithAccessCommand request, CancellationToken cancellationToken)
    {
        // Check if user exists and get their roles
        var user = await _userRepository.GetWithRolesAsync(request.RequestingUserId, cancellationToken);
        if (user == null)
        {
            return Result<ChallengeResponse>.Failure($"User with ID '{request.RequestingUserId}' was not found.");
        }

        // Check if user has Admin role
        if (!user.IsAdmin())
        {
            _logger.LogWarning(
                "User {UserId} attempted to create challenge without Admin access",
                request.RequestingUserId);

            return Result<ChallengeResponse>.Failure("Access denied. Only Admin users can create challenges.");
        }

        // Create challenge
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

        // Initialize leaderboard in Redis
        try
        {
            await _leaderboardService.SetExpiryAsync(challenge.Id, challenge.EndDate);
        }
        catch (Exception ex)
        {
            _logger.LogWarning(ex, "Failed to set leaderboard expiry for challenge {ChallengeId}", challenge.Id);
        }

        _logger.LogInformation(
            "Admin {UserId} created challenge {ChallengeName} (ID: {ChallengeId})",
            request.RequestingUserId,
            challenge.Name,
            challenge.Id);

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
