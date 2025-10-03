using System;
using System.Threading;
using System.Threading.Tasks;

namespace IrMailSystem.Shared.WorkerServices;

/// <summary>
/// Concrete proxy used for Hangfire jobs. Stored job type is this concrete class so Hangfire
/// can instantiate it. It simply delegates calls to the real <see cref="IEmailProcessorService"/>
/// resolved from DI at runtime (Worker registers the concrete implementation).
/// </summary>
public class EmailProcessorProxy
{
    private readonly IEmailProcessorService _inner;

    public EmailProcessorProxy(IEmailProcessorService inner)
    {
        _inner = inner ?? throw new ArgumentNullException(nameof(inner));
    }

    public Task ProcessExecutionRangeAsync(int executionId, int fromId, int toId, CancellationToken cancellationToken)
        => _inner.ProcessExecutionRangeAsync(executionId, fromId, toId, cancellationToken);

    [Obsolete("Compat: keep batch API for older callers")]
    public Task ProcessExecutionBatchAsync(int executionId, int skip, int take, CancellationToken cancellationToken)
        => _inner.ProcessExecutionBatchAsync(executionId, skip, take, cancellationToken);

    [Obsolete("Compat: keep per-execution API for older callers")]
    public Task ProcessCampaignExecutionAsync(int executionId, CancellationToken cancellationToken)
        => _inner.ProcessCampaignExecutionAsync(executionId, cancellationToken);
}
