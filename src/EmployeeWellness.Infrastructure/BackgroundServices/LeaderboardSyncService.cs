using EmployeeWellness.Caching.Services.Interfaces;
using EmployeeWellness.Infrastructure.Persistence;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Hosting;
using Microsoft.Extensions.Logging;

namespace EmployeeWellness.Infrastructure.BackgroundServices;

/// <summary>
/// Background service that periodically syncs leaderboard data from database to Redis.
/// This ensures Redis leaderboard stays consistent with the database even if there are
/// failures in the real-time update path.
/// </summary>
public class LeaderboardSyncService : BackgroundService
{
    private readonly IServiceScopeFactory _scopeFactory;
    private readonly ILogger<LeaderboardSyncService> _logger;
    private readonly TimeSpan _syncInterval;

    public LeaderboardSyncService(
        IServiceScopeFactory scopeFactory,
        ILogger<LeaderboardSyncService> logger,
        IConfiguration configuration)
    {
        _scopeFactory = scopeFactory;
        _logger = logger;

        var intervalMinutes = configuration.GetValue<int>("BackgroundServices:LeaderboardSyncIntervalMinutes", 5);

        _syncInterval = TimeSpan.FromMinutes(intervalMinutes);
    }

    protected override async Task ExecuteAsync(CancellationToken stoppingToken)
    {
        _logger.LogInformation("Leaderboard Sync Service started");

        // Initial delay to let the system stabilize
        await Task.Delay(TimeSpan.FromSeconds(30), stoppingToken);

        while (!stoppingToken.IsCancellationRequested)
        {
            try
            {
                await SyncLeaderboardsAsync(stoppingToken);
            }
            catch (OperationCanceledException) when (stoppingToken.IsCancellationRequested)
            {
                break;
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "Error syncing leaderboards");
            }

            await Task.Delay(_syncInterval, stoppingToken);
        }

        _logger.LogInformation("Leaderboard Sync Service stopped");
    }

    private async Task SyncLeaderboardsAsync(CancellationToken cancellationToken)
    {
        using var scope = _scopeFactory.CreateScope();
        var context = scope.ServiceProvider.GetRequiredService<AppDbContext>();
        var leaderboardService = scope.ServiceProvider.GetRequiredService<ILeaderboardService>();

        var now = DateTime.UtcNow;

        // Get all active challenges
        var activeChallenges = await context.Challenges
            .Where(c => c.IsActive && c.StartDate <= now && c.EndDate >= now)
            .Select(c => new { c.Id, c.EndDate })
            .ToListAsync(cancellationToken);

        _logger.LogDebug("Syncing leaderboards for {Count} active challenges", activeChallenges.Count);

        foreach (var challenge in activeChallenges)
        {
            try
            {
                // Get all participants with their progress
                var participants = await context.Participants
                    .Where(p => p.ChallengeId == challenge.Id)
                    .Select(p => new { p.UserId, p.TotalProgress })
                    .ToListAsync(cancellationToken);

                // Update Redis leaderboard
                foreach (var participant in participants)
                {
                    await leaderboardService.SetScoreAsync(
                        challenge.Id,
                        participant.UserId,
                        participant.TotalProgress);
                }

                // Set expiry on the leaderboard
                await leaderboardService.SetExpiryAsync(challenge.Id, challenge.EndDate);

                _logger.LogDebug(
                    "Synced leaderboard for challenge {ChallengeId} with {Count} participants",
                    challenge.Id,
                    participants.Count);
            }
            catch (Exception ex)
            {
                _logger.LogWarning(
                    ex,
                    "Failed to sync leaderboard for challenge {ChallengeId}",
                    challenge.Id);
            }
        }
    }
}
