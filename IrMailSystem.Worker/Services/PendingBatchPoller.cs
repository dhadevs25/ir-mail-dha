using IrMailSystem.Shared;
using IrMailSystem.Shared.WorkerServices;
using Microsoft.EntityFrameworkCore;

namespace IrMailSystem.Worker.Services;

public class PendingBatchPoller : BackgroundService
{
    private readonly IServiceProvider _provider;
    private readonly ILogger<PendingBatchPoller> _logger;
    private readonly int _batchSize;
    private readonly TimeSpan _noWorkDelay;

    public PendingBatchPoller(IServiceProvider provider, IConfiguration config, ILogger<PendingBatchPoller> logger)
    {
        _provider = provider;
        _logger = logger;
        _batchSize = config.GetValue<int?>("Worker:BatchSize") ?? 200;
        _noWorkDelay = TimeSpan.FromSeconds(config.GetValue<int?>("Worker:PollIntervalSeconds") ?? 1);
    }

    protected override async Task ExecuteAsync(CancellationToken stoppingToken)
    {
        _logger.LogInformation("PendingBatchPoller started (batchSize={BatchSize})", _batchSize);

        while (!stoppingToken.IsCancellationRequested)
        {
            try
            {
                using var scope = _provider.CreateScope();
                var db = scope.ServiceProvider.GetRequiredService<IrMailSystemDbContext>();

                // 1) find an execution with Pending details
                var execId = await db.CampaignExecutionDetails
                    .Where(d => d.Status == Shared.Constants.Enum.EmailStatus.Pending)
                    .OrderBy(d => d.Id)
                    .Select(d => d.CampaignExecutionId)
                    .FirstOrDefaultAsync(stoppingToken);

                if (execId == 0)
                {
                    await Task.Delay(_noWorkDelay, stoppingToken);
                    continue;
                }

                // 2) take up to batchSize pending ids
                var ids = await db.CampaignExecutionDetails
                    .Where(d => d.CampaignExecutionId == execId && d.Status == Shared.Constants.Enum.EmailStatus.Pending)
                    .OrderBy(d => d.Id)
                    .Select(d => d.Id)
                    .Take(_batchSize)
                    .ToListAsync(stoppingToken);

                if (ids.Count == 0)
                {
                    await Task.Delay(_noWorkDelay, stoppingToken);
                    continue;
                }

                // 3) attempt to atomically claim these ids by updating Status from Pending -> Sending
                var now = DateTime.UtcNow;
                var affected = await db.CampaignExecutionDetails
                    .Where(d => ids.Contains(d.Id) && d.Status == Shared.Constants.Enum.EmailStatus.Pending)
                    .ExecuteUpdateAsync(s => s
                        .SetProperty(d => d.Status, Shared.Constants.Enum.EmailStatus.Sending)
                        .SetProperty(d => d.LastTriedAt, now), cancellationToken: stoppingToken);

                if (affected == 0)
                {
                    // lost race
                    continue;
                }

                // compute range
                var fromId = ids.Min();
                var toId = ids.Max();

                // 4) process the range
                var processor = scope.ServiceProvider.GetRequiredService<IEmailProcessorService>();
                try
                {
                    await processor.ProcessExecutionRangeAsync(execId, fromId, toId, stoppingToken);
                }
                catch (OperationCanceledException) when (stoppingToken.IsCancellationRequested)
                {
                    // graceful shutdown: leave claimed rows as Sending so they can be retried later (or you may implement LockUntil)
                    _logger.LogInformation("Shutdown requested while processing {ExecutionId} [{From}..{To}]", execId, fromId, toId);
                    break;
                }
                catch (Exception ex)
                {
                    _logger.LogError(ex, "Error processing execution {ExecutionId} [{From}..{To}]", execId, fromId, toId);
                    // On failure, mark those details as Failed and increment RetryCount
                    await db.CampaignExecutionDetails
                        .Where(d => d.CampaignExecutionId == execId && d.Id >= fromId && d.Id <= toId)
                        .ExecuteUpdateAsync(s => s
                            .SetProperty(d => d.Status, Shared.Constants.Enum.EmailStatus.Failed)
                            .SetProperty(d => d.RetryCount, d => d.RetryCount + 1), cancellationToken: stoppingToken);
                }
            }
            catch (OperationCanceledException) when (stoppingToken.IsCancellationRequested)
            {
                break;
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "PendingBatchPoller loop error");
                await Task.Delay(TimeSpan.FromSeconds(5), stoppingToken);
            }
        }

        _logger.LogInformation("PendingBatchPoller stopped");
    }
}
