using EmployeeWellness.Domain.Entities;

namespace EmployeeWellness.Infrastructure.Persistence.Repositories.Interfaces;

public interface IProgressEntryRepository : IRepository<ProgressEntry>
{
    Task<List<ProgressEntry>> GetByParticipantIdAsync(Guid participantId, CancellationToken cancellationToken = default);
}
