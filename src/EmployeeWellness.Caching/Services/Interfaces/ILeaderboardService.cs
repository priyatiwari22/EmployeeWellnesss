using EmployeeWellness.Domain.DTOs.Responses;

namespace EmployeeWellness.Caching.Services.Interfaces;

public interface ILeaderboardService
{
    Task<List<LeaderboardEntryDto>> GetTopAsync(Guid challengeId, int count = 10);
    Task IncrementScoreAsync(Guid challengeId, Guid userId, double increment);
    Task SetScoreAsync(Guid challengeId, Guid userId, double score);
    Task<long?> GetUserRankAsync(Guid challengeId, Guid userId);
    Task<double?> GetUserScoreAsync(Guid challengeId, Guid userId);
    Task SetExpiryAsync(Guid challengeId, DateTime endDate);
    Task RemoveAsync(Guid challengeId);
}
