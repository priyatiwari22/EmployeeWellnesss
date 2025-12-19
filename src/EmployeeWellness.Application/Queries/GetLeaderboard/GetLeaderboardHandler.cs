using EmployeeWellness.Caching.Services.Interfaces;
using EmployeeWellness.Domain.Common;
using EmployeeWellness.Domain.DTOs.Responses;
using EmployeeWellness.Infrastructure.Persistence.Repositories.Interfaces;
using MediatR;

namespace EmployeeWellness.Application.Queries.GetLeaderboard;

public class GetLeaderboardHandler : IRequestHandler<GetLeaderboardQuery, Result<LeaderboardResponse>>
{
    private readonly IChallengeRepository _challengeRepository;
    private readonly IParticipantRepository _participantRepository;
    private readonly ILeaderboardService _leaderboardService;
    private readonly ICacheService _cacheService;

    public GetLeaderboardHandler(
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

    public async Task<Result<LeaderboardResponse>> Handle(GetLeaderboardQuery request, CancellationToken cancellationToken)
    {
        // Validate challenge exists
        var challenge = await _challengeRepository.GetByIdAsync(request.ChallengeId, cancellationToken);

        if (challenge == null)
        {
            return Result<LeaderboardResponse>.Failure($"Challenge with ID '{request.ChallengeId}' was not found.");
        }

        // Try to get leaderboard from Redis first (real-time data)
        List<LeaderboardEntryDto> leaderboardEntries;
        try
        {
            leaderboardEntries = await _leaderboardService.GetTopAsync(request.ChallengeId, request.Count);
        }
        catch
        {
            // Redis unavailable, fall back to database
            leaderboardEntries = new List<LeaderboardEntryDto>();
        }

        // If Redis is empty or unavailable, fall back to database
        if (leaderboardEntries.Count == 0)
        {
            leaderboardEntries = await GetLeaderboardFromDatabaseAsync(request.ChallengeId, request.Count, cancellationToken);
        }

        return Result<LeaderboardResponse>.Success(new LeaderboardResponse
        {
            ChallengeId = challenge.Id,
            ChallengeName = challenge.Name,
            Entries = leaderboardEntries,
            GeneratedAt = DateTime.UtcNow
        });
    }

    private async Task<List<LeaderboardEntryDto>> GetLeaderboardFromDatabaseAsync(
        Guid challengeId,
        int count,
        CancellationToken cancellationToken)
    {
        var participants = await _participantRepository.GetTopParticipantsAsync(challengeId, count, cancellationToken);

        return participants.Select((p, index) => new LeaderboardEntryDto
        {
            Rank = index + 1,
            UserId = p.UserId,
            TotalProgress = p.TotalProgress
        }).ToList();
    }
}
