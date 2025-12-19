using EmployeeWellness.Caching.Services.Interfaces;
using EmployeeWellness.Domain.DTOs.Responses;
using StackExchange.Redis;

namespace EmployeeWellness.Caching.Services;

public class RedisLeaderboardService : ILeaderboardService
{
    private readonly IDatabase _db;

    public RedisLeaderboardService(IConnectionMultiplexer redis)
    {
        _db = redis.GetDatabase();
    }

    private static string LeaderboardKey(Guid challengeId) => $"leaderboard:{challengeId}";

    public async Task<List<LeaderboardEntryDto>> GetTopAsync(Guid challengeId, int count = 10)
    {
        var entries = await _db.SortedSetRangeByRankWithScoresAsync(
            LeaderboardKey(challengeId),
            start: 0,
            stop: count - 1,
            order: Order.Descending
        );

        return entries.Select((entry, index) => new LeaderboardEntryDto
        {
            Rank = index + 1,
            UserId = Guid.Parse(entry.Element!),
            TotalProgress = entry.Score
        }).ToList();
    }

    public async Task IncrementScoreAsync(Guid challengeId, Guid userId, double increment)
    {
        await _db.SortedSetIncrementAsync(
            LeaderboardKey(challengeId),
            userId.ToString(),
            increment
        );
    }

    public async Task SetScoreAsync(Guid challengeId, Guid userId, double score)
    {
        await _db.SortedSetAddAsync(
            LeaderboardKey(challengeId),
            userId.ToString(),
            score
        );
    }

    public async Task<long?> GetUserRankAsync(Guid challengeId, Guid userId)
    {
        var rank = await _db.SortedSetRankAsync(
            LeaderboardKey(challengeId),
            userId.ToString(),
            Order.Descending
        );

        // Redis ranks are 0-based, convert to 1-based
        return rank.HasValue ? rank.Value + 1 : null;
    }

    public async Task<double?> GetUserScoreAsync(Guid challengeId, Guid userId)
    {
        var score = await _db.SortedSetScoreAsync(
            LeaderboardKey(challengeId),
            userId.ToString()
        );

        return score;
    }

    public async Task SetExpiryAsync(Guid challengeId, DateTime endDate)
    {
        // Keep leaderboard data for 7 days after challenge ends
        var expiry = endDate.AddDays(7) - DateTime.UtcNow;

        if (expiry > TimeSpan.Zero)
        {
            await _db.KeyExpireAsync(LeaderboardKey(challengeId), expiry);
        }
    }

    public async Task RemoveAsync(Guid challengeId)
    {
        await _db.KeyDeleteAsync(LeaderboardKey(challengeId));
    }
}
