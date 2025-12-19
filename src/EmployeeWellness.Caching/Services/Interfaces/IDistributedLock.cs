namespace EmployeeWellness.Caching.Services.Interfaces;

public interface IDistributedLock
{
    Task<IAsyncDisposable?> AcquireAsync(
        string resource,
        TimeSpan expiry,
        TimeSpan? wait = null,
        CancellationToken cancellationToken = default);
}
