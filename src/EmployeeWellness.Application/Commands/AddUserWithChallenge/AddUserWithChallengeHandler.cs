using EmployeeWellness.Domain.Common;
using EmployeeWellness.Domain.DTOs.Responses;
using EmployeeWellness.Domain.Entities;
using EmployeeWellness.Infrastructure.Persistence.Interfaces;
using EmployeeWellness.Infrastructure.Persistence.Repositories.Interfaces;
using MediatR;
using Microsoft.Extensions.Logging;

namespace EmployeeWellness.Application.Commands.AddUserWithChallenge;

public class AddUserWithChallengeHandler : IRequestHandler<AddUserWithChallengeCommand, Result<UserResponse>>
{
    private readonly IUserRepository _userRepository;
    private readonly IChallengeRepository _challengeRepository;
    private readonly IParticipantRepository _participantRepository;
    private readonly IUnitOfWork _unitOfWork;
    private readonly ILogger<AddUserWithChallengeHandler> _logger;

    public AddUserWithChallengeHandler(
        IUserRepository userRepository,
        IChallengeRepository challengeRepository,
        IParticipantRepository participantRepository,
        IUnitOfWork unitOfWork,
        ILogger<AddUserWithChallengeHandler> logger)
    {
        _userRepository = userRepository;
        _challengeRepository = challengeRepository;
        _participantRepository = participantRepository;
        _unitOfWork = unitOfWork;
        _logger = logger;
    }

    public async Task<Result<UserResponse>> Handle(AddUserWithChallengeCommand request, CancellationToken cancellationToken)
    {
        // Verify user exists
        var user = await _userRepository.GetWithRolesAsync(request.UserId, cancellationToken);
        if (user == null)
        {
            return Result<UserResponse>.Failure($"User with ID '{request.UserId}' was not found.");
        }

        // Verify challenge exists
        var challenge = await _challengeRepository.GetByIdAsync(request.ChallengeId, cancellationToken);
        if (challenge == null)
        {
            return Result<UserResponse>.Failure($"Challenge with ID '{request.ChallengeId}' was not found.");
        }

        // Check if user is already enrolled in this challenge
        var existingParticipant = await _participantRepository.GetByUserAndChallengeAsync(
            request.UserId,
            request.ChallengeId,
            cancellationToken);

        if (existingParticipant != null)
        {
            return Result<UserResponse>.Failure("User is already enrolled in this challenge.");
        }

        // Create participant for the challenge
        var participant = new Participant
        {
            Id = Guid.NewGuid(),
            UserId = user.Id,
            ChallengeId = request.ChallengeId,
            JoinedAt = DateTime.UtcNow,
            TotalProgress = 0
        };

        await _participantRepository.AddAsync(participant, cancellationToken);
        await _unitOfWork.SaveChangesAsync(cancellationToken);

        _logger.LogInformation(
            "Admin enrolled user {Username} (ID: {UserId}) in challenge {ChallengeName} (ID: {ChallengeId})",
            user.Username,
            user.Id,
            challenge.Name,
            request.ChallengeId);

        return Result<UserResponse>.Success(new UserResponse
        {
            Id = user.Id,
            Username = user.Username,
            Email = user.Email,
            FirstName = user.FirstName,
            LastName = user.LastName,
            IsActive = user.IsActive,
            CreatedAt = user.CreatedAt,
            Roles = user.UserRoles.Select(ur => ur.Role.Name).ToList(),
            ParticipantId = participant.Id,
            ChallengeId = challenge.Id,
            ChallengeName = challenge.Name
        });
    }
}
