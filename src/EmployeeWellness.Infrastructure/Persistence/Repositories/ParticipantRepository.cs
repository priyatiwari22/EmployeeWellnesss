using EmployeeWellness.Domain.Entities;
using EmployeeWellness.Infrastructure.Persistence.Repositories.Interfaces;
using Microsoft.EntityFrameworkCore;

namespace EmployeeWellness.Infrastructure.Persistence.Repositories;

public class ParticipantRepository : RepositoryBase<Participant>, IParticipantRepository
{
    public ParticipantRepository(AppDbContext context) : base(context)
    {
    }

    public async Task<Participant?> GetByUserAndChallengeAsync(Guid userId, Guid challengeId, CancellationToken cancellationToken = default)
    {
        return await _dbSet
            .FirstOrDefaultAsync(p => p.UserId == userId && p.ChallengeId == challengeId, cancellationToken);
    }

    public async Task<List<Participant>> GetTopParticipantsAsync(Guid challengeId, int count = 10, CancellationToken cancellationToken = default)
    {
        return await _dbSet
            .Where(p => p.ChallengeId == challengeId)
            .OrderByDescending(p => p.TotalProgress)
            .Take(count)
            .ToListAsync(cancellationToken);
    }

    public async Task<List<Participant>> GetUserParticipationsAsync(Guid userId, CancellationToken cancellationToken = default)
    {
        return await _dbSet
            .Include(p => p.Challenge)
            .Where(p => p.UserId == userId)
            .ToListAsync(cancellationToken);
    }

    public async Task<int> GetUserRankAsync(Guid challengeId, Guid userId, CancellationToken cancellationToken = default)
    {
        var userProgress = await _dbSet
            .Where(p => p.ChallengeId == challengeId && p.UserId == userId)
            .Select(p => p.TotalProgress)
            .FirstOrDefaultAsync(cancellationToken);

        if (userProgress == 0)
            return 0;

        // Count participants with higher progress + 1
        var rank = await _dbSet
            .CountAsync(p => p.ChallengeId == challengeId && p.TotalProgress > userProgress, cancellationToken);

        return rank + 1;
    }
}
