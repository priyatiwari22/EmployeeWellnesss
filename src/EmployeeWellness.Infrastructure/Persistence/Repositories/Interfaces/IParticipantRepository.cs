using EmployeeWellness.Domain.Entities;

namespace EmployeeWellness.Infrastructure.Persistence.Repositories.Interfaces;

public interface IParticipantRepository : IRepository<Participant>
{
    Task<Participant?> GetByUserAndChallengeAsync(Guid userId, Guid challengeId, CancellationToken cancellationToken = default);
    Task<List<Participant>> GetTopParticipantsAsync(Guid challengeId, int count = 10, CancellationToken cancellationToken = default);
    Task<List<Participant>> GetUserParticipationsAsync(Guid userId, CancellationToken cancellationToken = default);
    Task<int> GetUserRankAsync(Guid challengeId, Guid userId, CancellationToken cancellationToken = default);
}
