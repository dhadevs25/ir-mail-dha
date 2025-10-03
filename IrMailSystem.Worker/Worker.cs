using IrMailSystem.Shared;
using IrMailSystem.Shared.Constants;
using IrMailSystem.Shared.Constants.Enum;
using IrMailSystem.Shared.Services.Campaigns;
using IrMailSystem.Worker.Services;
using IrMailSystem.Shared.WorkerServices;
using Microsoft.EntityFrameworkCore;

namespace IrMailSystem.Worker;

public class Worker : BackgroundService
{
    private readonly ILogger<Worker> _logger;
    private readonly IServiceProvider _serviceProvider;

    public Worker(ILogger<Worker> logger, IServiceProvider serviceProvider)
    {
        _logger = logger;
        _serviceProvider = serviceProvider;
    }

    protected override async Task ExecuteAsync(CancellationToken stoppingToken)
    {
        _logger.LogInformation("IrMailSystem Worker started");

        while (!stoppingToken.IsCancellationRequested)
        {
            try
            {
                await ProcessPendingExecutionsAsync(stoppingToken);
            }
            catch (OperationCanceledException)
            {
                _logger.LogInformation("Worker is stopping...");
                break;
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "Error in worker main loop");
            }

            // Chờ 5 giây trước khi check lại
            await Task.Delay(5000, stoppingToken);
        }

        _logger.LogInformation("IrMailSystem Worker stopped");
    }

    private async Task ProcessPendingExecutionsAsync(CancellationToken stoppingToken)
    {
        using var scope = _serviceProvider.CreateScope();
        var context = scope.ServiceProvider.GetRequiredService<IrMailSystemDbContext>();
        var emailProcessor = scope.ServiceProvider.GetRequiredService<IEmailProcessorService>();

        // Tìm các execution đang được enqueue (Queued) — ExecutionService creates executions with Status = Queued
        var pendingExecutions = await context.CampaignExecutions
            .Where(e => e.Status == ExecutionStatus.Queued && !e.IsDeleted)
            .OrderBy(e => e.CreatedAt)
            .Take(5)
            .ToListAsync(stoppingToken);

        if (!pendingExecutions.Any())
        {
            return;
        }

        _logger.LogInformation("Found {Count} pending executions to process", pendingExecutions.Count);

        // Xử lý song song các execution (với giới hạn)
        var tasks = pendingExecutions.Select(execution =>
            ProcessExecutionWithSeparateScope(execution.Id, stoppingToken))
            .ToArray();

        await Task.WhenAll(tasks);
    }

    private async Task ProcessExecutionWithSeparateScope(int executionId, CancellationToken stoppingToken)
    {
        try
        {
            using var scope = _serviceProvider.CreateScope();
            var emailProcessor = scope.ServiceProvider.GetRequiredService<IEmailProcessorService>();

            _logger.LogInformation("Starting to process execution {ExecutionId}", executionId);

            // Use range-based processing API (process a single id as a range) instead of the obsolete per-execution method.
            await emailProcessor.ProcessExecutionRangeAsync(executionId, executionId, executionId, stoppingToken);

            _logger.LogInformation("Completed processing execution {ExecutionId}", executionId);
        }
        catch (OperationCanceledException)
        {
            _logger.LogWarning("Processing execution {ExecutionId} was cancelled", executionId);
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Error processing execution {ExecutionId}", executionId);
        }
    }
}
