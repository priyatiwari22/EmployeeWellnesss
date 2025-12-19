using EmployeeWellness.Caching.Services.Interfaces;
using EmployeeWellness.Domain.Entities;
using EmployeeWellness.Domain.Events;
using EmployeeWellness.Infrastructure.Persistence;
using MassTransit;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Logging;
using StackExchange.Redis;
using RedisDatabase = StackExchange.Redis.IDatabase;

namespace EmployeeWellness.Infrastructure.Messaging.Consumers;

public class ProgressSubmittedConsumer : IConsumer<ProgressSubmittedEvent>
{
    private readonly IServiceScopeFactory _scopeFactory;
    private readonly RedisDatabase _redis;
    private readonly ILeaderboardService _leaderboardService;
    private readonly ILogger<ProgressSubmittedConsumer> _logger;

    public ProgressSubmittedConsumer(
        IServiceScopeFactory scopeFactory,
        IConnectionMultiplexer redis,
        ILeaderboardService leaderboardService,
        ILogger<ProgressSubmittedConsumer> logger)
    {
        _scopeFactory = scopeFactory;
        _redis = redis.GetDatabase();
        _leaderboardService = leaderboardService;
        _logger = logger;
    }

    public async Task Consume(ConsumeContext<ProgressSubmittedEvent> context)
    {
        var message = context.Message;
        var idempotencyKey = $"processed:progress:{message.EventId}";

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
                "Progress event {EventId} already processed, skipping",
                message.EventId);
            return;
        }

        try
        {
            await ProcessProgressAsync(message, context.CancellationToken);

            _logger.LogInformation(
                "Successfully processed progress for user {UserId} in challenge {ChallengeId}, value: {Value}",
                message.UserId,
                message.ChallengeId,
                message.Value);
        }
        catch (Exception ex)
        {
            // Remove idempotency key on failure so it can be retried
            await _redis.KeyDeleteAsync(idempotencyKey);

            _logger.LogError(
                ex,
                "Failed to process progress for user {UserId} in challenge {ChallengeId}",
                message.UserId,
                message.ChallengeId);

            throw; // Re-throw to trigger MassTransit retry
        }
    }

    private async Task ProcessProgressAsync(ProgressSubmittedEvent message, CancellationToken cancellationToken)
    {
        using var scope = _scopeFactory.CreateScope();
        var context = scope.ServiceProvider.GetRequiredService<AppDbContext>();

        // Use deterministic ID based on EventId to prevent duplicates on retry
        var progressEntryId = GenerateDeterministicGuid(message.EventId, "progress-entry");

        // Check if this progress entry already exists (idempotency at DB level)
        var existingEntry = await context.ProgressEntries
            .AnyAsync(p => p.Id == progressEntryId, cancellationToken);

        if (existingEntry)
        {
            _logger.LogInformation(
                "Progress entry {ProgressEntryId} already exists in database, updating leaderboard only",
                progressEntryId);

            // Entry exists, just ensure Redis is updated
            await _leaderboardService.IncrementScoreAsync(
                message.ChallengeId,
                message.UserId,
                message.Value);
            return;
        }

        // Use a transaction to ensure atomicity of database operations
        await using var transaction = await context.Database.BeginTransactionAsync(cancellationToken);

        try
        {
            // Retrieve participant by ParticipantId from event (validated in handler)
            var participant = await context.Participants
                .FirstOrDefaultAsync(
                    p => p.Id == message.ParticipantId,
                    cancellationToken);

            if (participant == null)
            {
                _logger.LogError(
                    "Participant {ParticipantId} not found for user {UserId} in challenge {ChallengeId}.",
                    message.ParticipantId,
                    message.UserId,
                    message.ChallengeId);
                throw new InvalidOperationException(
                    $"Participant {message.ParticipantId} not found. User must be enrolled in the challenge before submitting progress.");
            }

            // Add progress entry with deterministic ID using ParticipantId from event
            var progressEntry = new ProgressEntry
            {
                Id = progressEntryId,
                ParticipantId = message.ParticipantId,
                Value = message.Value,
                Timestamp = message.Timestamp,
                ProcessedAt = DateTime.UtcNow
            };
            context.ProgressEntries.Add(progressEntry);

            // Note: TotalProgress is already updated in SubmitProgressHandler for immediate feedback
            // This consumer only creates the detailed ProgressEntry record
            await context.SaveChangesAsync(cancellationToken);

            // Commit the transaction before updating Redis
            await transaction.CommitAsync(cancellationToken);

            // Update Redis leaderboard (outside transaction - eventual consistency)
            // If this fails, the data is still consistent in DB, and leaderboard sync service will fix Redis
            try
            {
                await _leaderboardService.IncrementScoreAsync(
                    message.ChallengeId,
                    message.UserId,
                    message.Value);
            }
            catch (Exception redisEx)
            {
                // Log but don't fail - LeaderboardSyncService will reconcile
                _logger.LogWarning(
                    redisEx,
                    "Failed to update Redis leaderboard for user {UserId} in challenge {ChallengeId}. LeaderboardSyncService will reconcile.",
                    message.UserId,
                    message.ChallengeId);
            }
        }
        catch
        {
            await transaction.RollbackAsync(cancellationToken);
            throw;
        }
    }

    /// <summary>
    /// Generates a deterministic GUID based on input parameters to ensure idempotency
    /// </summary>
    private static Guid GenerateDeterministicGuid(Guid eventId, string prefix)
    {
        using var md5 = System.Security.Cryptography.MD5.Create();
        var input = $"{prefix}:{eventId}";
        var hash = md5.ComputeHash(System.Text.Encoding.UTF8.GetBytes(input));
        return new Guid(hash);
    }
}
