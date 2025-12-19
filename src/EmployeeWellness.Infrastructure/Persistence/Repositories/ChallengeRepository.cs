using EmployeeWellness.Domain.Entities;
using EmployeeWellness.Infrastructure.Persistence.Repositories.Interfaces;
using Microsoft.EntityFrameworkCore;

namespace EmployeeWellness.Infrastructure.Persistence.Repositories;

public class ChallengeRepository : RepositoryBase<Challenge>, IChallengeRepository
{
    public ChallengeRepository(AppDbContext context) : base(context)
    {
    }

    public async Task<List<Challenge>> GetActiveChallengesAsync(CancellationToken cancellationToken = default)
    {
        var now = DateTime.UtcNow;

        return await _dbSet
            .Where(c => c.IsActive && c.StartDate <= now && c.EndDate >= now)
            .OrderBy(c => c.EndDate)
            .ToListAsync(cancellationToken);
    }

    public async Task<List<Challenge>> GetActiveChallengesForUserAsync(Guid userId, CancellationToken cancellationToken = default)
    {
        var now = DateTime.UtcNow;

        return await _dbSet
            .Include(c => c.Participants.Where(p => p.UserId == userId))
            .Where(c => c.IsActive && c.StartDate <= now && c.EndDate >= now)
            .Where(c => c.Participants.Any(p => p.UserId == userId))
            .OrderBy(c => c.EndDate)
            .ToListAsync(cancellationToken);
    }

    public async Task<Challenge?> GetByIdWithParticipantsAsync(Guid id, CancellationToken cancellationToken = default)
    {
        return await _dbSet
            .Include(c => c.Participants)
            .FirstOrDefaultAsync(c => c.Id == id, cancellationToken);
    }
}
