namespace IrMailSystem.Shared.WorkerServices;

/// <summary>
/// Service xử lý việc gửi email cho CampaignExecution. 
/// Từ phiên bản mới, entry-point chuẩn cho Hangfire là theo <b>ID-range</b>.
/// </summary>
public interface IEmailProcessorService : IEmailBatchProcessor
{
    /// <summary>
    /// [Compat] Xử lý gửi email toàn bộ cho một CampaignExecution theo cơ chế tuần tự.
    /// Khuyến nghị: sử dụng cơ chế range-based qua Hangfire thay thế.
    /// </summary>
    [Obsolete("Use range-based processing (ProcessExecutionRangeAsync) via Hangfire; kept for backward compatibility.")]
    Task ProcessCampaignExecutionAsync(int executionId, CancellationToken cancellationToken);
}
