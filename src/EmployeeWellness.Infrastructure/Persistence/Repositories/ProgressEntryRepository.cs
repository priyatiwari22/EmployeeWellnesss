using EmployeeWellness.Domain.Entities;
using EmployeeWellness.Infrastructure.Persistence.Repositories.Interfaces;
using Microsoft.EntityFrameworkCore;

namespace EmployeeWellness.Infrastructure.Persistence.Repositories;

public class ProgressEntryRepository : RepositoryBase<ProgressEntry>, IProgressEntryRepository
{
    public ProgressEntryRepository(AppDbContext context) : base(context)
    {
    }

    public async Task<List<ProgressEntry>> GetByParticipantIdAsync(Guid participantId, CancellationToken cancellationToken = default)
    {
        return await _dbSet
            .Where(p => p.ParticipantId == participantId)
            .OrderByDescending(p => p.Timestamp)
            .ToListAsync(cancellationToken);
    }
}
