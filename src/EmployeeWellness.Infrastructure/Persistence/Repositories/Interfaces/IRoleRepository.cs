using EmployeeWellness.Domain.Entities;

namespace EmployeeWellness.Infrastructure.Persistence.Repositories.Interfaces;

public interface IRoleRepository : IRepository<Role>
{
    Task<Role?> GetByNameAsync(string name, CancellationToken cancellationToken = default);
}
