using EmployeeWellness.Domain.Entities;

namespace EmployeeWellness.Infrastructure.Persistence.Repositories.Interfaces;

public interface IChallengeRepository : IRepository<Challenge>
{
    Task<List<Challenge>> GetActiveChallengesAsync(CancellationToken cancellationToken = default);
    Task<List<Challenge>> GetActiveChallengesForUserAsync(Guid userId, CancellationToken cancellationToken = default);
    Task<Challenge?> GetByIdWithParticipantsAsync(Guid id, CancellationToken cancellationToken = default);
}
