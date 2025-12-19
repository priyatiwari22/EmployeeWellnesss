using EmployeeWellness.Caching.Services.Interfaces;
using EmployeeWellness.Domain.Common;
using EmployeeWellness.Domain.DTOs.Responses;
using EmployeeWellness.Infrastructure.Persistence.Repositories.Interfaces;
using MediatR;

namespace EmployeeWellness.Application.Queries.GetActiveChallenges;

public class GetActiveChallengesHandler : IRequestHandler<GetActiveChallengesQuery, Result<List<ActiveChallengeDto>>>
{
    private readonly IChallengeRepository _challengeRepository;
    private readonly IParticipantRepository _participantRepository;
    private readonly ILeaderboardService _leaderboardService;
    private readonly ICacheService _cacheService;

    public GetActiveChallengesHandler(
        IChallengeRepository challengeRepository,
        IParticipantRepository participantRepository,
        ILeaderboardService leaderboardService,
        ICacheService cacheService)
    {
        _challengeRepository = challengeRepository;
        _participantRepository = participantRepository;
        _leaderboardService = leaderboardService;
        _cacheService = cacheService;
    }

    public async Task<Result<List<ActiveChallengeDto>>> Handle(GetActiveChallengesQuery request, CancellationToken cancellationToken)
    {
        // Get active challenges where user is participating
        var challenges = await _challengeRepository.GetActiveChallengesForUserAsync(request.UserId, cancellationToken);

        var result = new List<ActiveChallengeDto>();

        foreach (var challenge in challenges)
        {
            var participant = challenge.Participants.FirstOrDefault(p => p.UserId == request.UserId);

            // Get user's rank from Redis (faster) or calculate from DB
            long? userRank = null;
            if (participant != null)
            {
                try
                {
                    userRank = await _leaderboardService.GetUserRankAsync(challenge.Id, request.UserId);
                }
                catch
                {
                    // Redis unavailable, will fall back to database
                    userRank = null;
                }

                // Fallback to database if Redis doesn't have the data or is unavailable
                if (!userRank.HasValue && participant.TotalProgress > 0)
                {
                    userRank = await _participantRepository.GetUserRankAsync(challenge.Id, request.UserId, cancellationToken);
                }
            }

            // Get total participant count
            var totalParticipants = await _participantRepository.CountAsync(
                p => p.ChallengeId == challenge.Id,
                cancellationToken);

            result.Add(new ActiveChallengeDto
            {
                ChallengeId = challenge.Id,
                Name = challenge.Name,
                Goal = challenge.Goal,
                StartDate = challenge.StartDate,
                EndDate = challenge.EndDate,
                UserProgress = participant?.TotalProgress ?? 0,
                UserRank = userRank.HasValue ? (int)userRank.Value : null,
                TotalParticipants = totalParticipants
            });
        }

        return Result<List<ActiveChallengeDto>>.Success(result);
    }
}
