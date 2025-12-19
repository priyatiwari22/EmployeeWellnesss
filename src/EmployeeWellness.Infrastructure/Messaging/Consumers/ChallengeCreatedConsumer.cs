using EmployeeWellness.Caching.Services.Interfaces;
using EmployeeWellness.Domain.Events;
using MassTransit;
using Microsoft.Extensions.Logging;
using StackExchange.Redis;

namespace EmployeeWellness.Infrastructure.Messaging.Consumers;

public class ChallengeCreatedConsumer : IConsumer<ChallengeCreatedEvent>
{
    private readonly IDatabase _redis;
    private readonly ILeaderboardService _leaderboardService;
    private readonly ILogger<ChallengeCreatedConsumer> _logger;

    public ChallengeCreatedConsumer(
        IConnectionMultiplexer redis,
        ILeaderboardService leaderboardService,
        ILogger<ChallengeCreatedConsumer> logger)
    {
        _redis = redis.GetDatabase();
        _leaderboardService = leaderboardService;
        _logger = logger;
    }

    public async Task Consume(ConsumeContext<ChallengeCreatedEvent> context)
    {
        var message = context.Message;
        var idempotencyKey = $"processed:challenge-created:{message.EventId}";

        // Idempotency check - prevent duplicate processing
        var isNew = await _redis.StringSetAsync(
            idempotencyKey,
            "1",
            TimeSpan.FromHours(24),
            When.NotExists
        );

        if (!isNew)
        {
            _logger.LogInformation(
                "Challenge created event {EventId} already processed, skipping",
                message.EventId);
            return;
        }

        try
        {
            await ProcessChallengeCreatedAsync(message);

            _logger.LogInformation(
                "Successfully processed challenge created event for challenge {ChallengeId}: {ChallengeName}",
                message.ChallengeId,
                message.Name);
        }
        catch (Exception ex)
        {
            // Remove idempotency key on failure so it can be retried
            await _redis.KeyDeleteAsync(idempotencyKey);

            _logger.LogError(
                ex,
                "Failed to process challenge created event for challenge {ChallengeId}",
                message.ChallengeId);

            throw; // Re-throw to trigger MassTransit retry
        }
    }

    private async Task ProcessChallengeCreatedAsync(ChallengeCreatedEvent message)
    {
        // Initialize the leaderboard for the new challenge
        // This ensures the Redis sorted set exists and has proper expiry

        // Set expiry for the leaderboard (7 days after challenge ends)
        await _leaderboardService.SetExpiryAsync(message.ChallengeId, message.EndDate);

        _logger.LogDebug(
            "Initialized leaderboard for challenge {ChallengeId} with expiry after {EndDate}",
            message.ChallengeId,
            message.EndDate);
    }
}
