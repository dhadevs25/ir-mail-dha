using Microsoft.Extensions.Logging;
using IrMailSystem.Shared.Repositories;
using IrMailSystem.Shared.Extensions;

namespace IrMailSystem.Shared.Services.Jobs;

public interface IEmailJobService
{
    Task CleanupOldExecutionsAsync();
    Task RetryFailedEmailsAsync();
}
public class EmailJobService : IEmailJobService
{
    private readonly ICampaignExecutionRepository _executionRepo;
    private readonly ICampaignExecutionDetailRepository _detailRepo;

    public EmailJobService(ICampaignExecutionRepository executionRepo, ICampaignExecutionDetailRepository detailRepo)
    {
        _executionRepo = executionRepo;
        _detailRepo = detailRepo;
    }

    public async Task CleanupOldExecutionsAsync()
    {
        SharedSerilog.Information("EmailJobService.CleanupOldExecutionsAsync started");
        // Minimal implementation: placeholder for real cleanup logic
        await Task.CompletedTask;
        SharedSerilog.Information("EmailJobService.CleanupOldExecutionsAsync finished");
    }

    public async Task RetryFailedEmailsAsync()
    {
        SharedSerilog.Information("EmailJobService.RetryFailedEmailsAsync started");
        // Placeholder: real retry logic should inspect CampaignSendRetries or execution details
        await Task.CompletedTask;
        SharedSerilog.Information("EmailJobService.RetryFailedEmailsAsync finished");
    }
}
