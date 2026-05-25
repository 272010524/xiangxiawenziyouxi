namespace Xiuxian.Infrastructure.Locking;

public interface IDistributedLockService
{
    Task<IAsyncDisposable?> TryAcquireAsync(string key, TimeSpan ttl, CancellationToken cancellationToken = default);
}
