using EmployeeWellness.Domain.Common;
using EmployeeWellness.Domain.DTOs.Responses;
using EmployeeWellness.Domain.Entities;
using EmployeeWellness.Infrastructure.Persistence.Interfaces;
using EmployeeWellness.Infrastructure.Persistence.Repositories.Interfaces;
using MediatR;

namespace EmployeeWellness.Application.Commands.SubmitProgress;

public class SubmitProgressHandler : IRequestHandler<SubmitProgressCommand, Result<ProgressResponse>>
{
    private readonly IChallengeRepository _challengeRepository;
    private readonly IParticipantRepository _participantRepository;
    private readonly IProgressEntryRepository _progressEntryRepository;
    private readonly IUnitOfWork _unitOfWork;

    public SubmitProgressHandler(
        IChallengeRepository challengeRepository,
        IParticipantRepository participantRepository,
        IProgressEntryRepository progressEntryRepository,
        IUnitOfWork unitOfWork)
    {
        _challengeRepository = challengeRepository;
        _participantRepository = participantRepository;
        _progressEntryRepository = progressEntryRepository;
        _unitOfWork = unitOfWork;
    }

    public async Task<Result<ProgressResponse>> Handle(SubmitProgressCommand request, CancellationToken cancellationToken)
    {
        // Validate challenge exists
        var challenge = await _challengeRepository.GetByIdAsync(request.ChallengeId, cancellationToken);

        if (challenge == null)
        {
            return Result<ProgressResponse>.Failure($"Challenge with ID '{request.ChallengeId}' was not found.");
        }

        // Validate challenge is active
        if (!challenge.IsActive)
        {
            return Result<ProgressResponse>.Failure("Cannot submit progress to an inactive challenge.");
        }

        var now = DateTime.UtcNow;

        if (now < challenge.StartDate)
        {
            return Result<ProgressResponse>.Failure("Challenge has not started yet.");
        }

        if (now > challenge.EndDate)
        {
            return Result<ProgressResponse>.Failure("Challenge has already ended.");
        }

        // Validate participant exists - user must be enrolled in the challenge first
        var participant = await _participantRepository.GetByUserAndChallengeAsync(
            request.UserId,
            request.ChallengeId,
            cancellationToken);

        if (participant == null)
        {
            return Result<ProgressResponse>.Failure("User is not enrolled in this challenge. Please join the challenge before submitting progress.");
        }

        // Update participant's total progress
        participant.AddProgress(request.Value);

        // Create progress entry directly
        var progressEntry = new ProgressEntry
        {
            Id = Guid.NewGuid(),
            ParticipantId = participant.Id,
            Value = request.Value,
            Timestamp = request.Timestamp.ToUniversalTime(),
            ProcessedAt = DateTime.UtcNow
        };

        await _progressEntryRepository.AddAsync(progressEntry, cancellationToken);
        await _unitOfWork.SaveChangesAsync(cancellationToken);

        return Result<ProgressResponse>.Success(new ProgressResponse
        {
            ChallengeId = request.ChallengeId,
            UserId = request.UserId,
            Message = "Progress submitted successfully.",
            AcceptedAt = DateTime.UtcNow
        });
    }
}
