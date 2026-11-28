namespace Vispl_Kapson.DL.ITF;

/// <summary>
/// Multi-instance distributed lock contract so horizontally scaled Kapson nodes
/// (Azure App Service / VMSS / AKS) never double-process background outbox events.
/// </summary>
public interface IDistributedWorkerLock
{
    Task<IAsyncDisposable?> TryAcquireAsync(string lockName, CancellationToken ct = default);
}
