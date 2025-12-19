using EmployeeWellness.Domain.Entities;

namespace EmployeeWellness.Infrastructure.Persistence.Repositories.Interfaces;

public interface IOutboxRepository : IRepository<OutboxMessage>
{
    Task<List<OutboxMessage>> GetUnprocessedMessagesAsync(int batchSize, CancellationToken cancellationToken = default);
    Task MarkAsProcessedAsync(Guid messageId, CancellationToken cancellationToken = default);
}
