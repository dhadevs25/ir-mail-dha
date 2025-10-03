namespace IrMailSystem.Worker.Services
{
    using IrMailSystem.Shared.WorkerServices;

    using System;
    using System.Collections.Concurrent;
    using System.Collections.Generic;
    using System.Dynamic;
    using System.Linq;
    using System.Linq.Expressions;
    using System.Threading;
    using System.Threading.Tasks;
    using Microsoft.EntityFrameworkCore;
    using Microsoft.Extensions.Caching.Memory;
    using IrMailSystem.Shared;
    using IrMailSystem.Shared.Constants.Enum;
    using IrMailSystem.Shared.Entities.Campaigns;
    using IrMailSystem.Shared.Entities.Systems;
    using IrMailSystem.Shared.Entities.RecipientConfigs;
    using IrMailSystem.Shared.Models;
    using IrMailSystem.Shared.Services.Campaigns;
    using Hangfire;
    using IrMailSystem.Shared.Services.EmailSender;
    using IrMailSystem.Shared.Models.Campaigns;
    using IrMailSystem.Shared.Extensions;

    public sealed class EmailProcessorService : IEmailProcessorService
    {
        // ======================= Tuning constants (đưa vào IOptions trong thực tế) =======================
        private const int PerSmtpMaxAttempts = 3;
        private const int FailurePauseThreshold = 5;
        private const int PauseMinutes = 5;
        private const int FailureWindowMinutes = 60;      // reset fail counter nếu quá lâu
        private const int AllPausedIdleDelayMs = 5_000;
        private const int BatchSizeDefault = 200;
        private const int DelayBetweenBatchesMs = 300;
        private const int QuotaPauseMinutes = 180;

        // ======================= Static state (per worker process) =======================
        private static readonly ConcurrentDictionary<int, (int Failures, DateTime? PauseUntil)> _smtpHealth = new();
        private static readonly ConcurrentDictionary<int, SemaphoreSlim> _smtpSemaphores = new();
        private static readonly ConcurrentDictionary<int, DateTime> _smtpLastSentUtc = new();
        private static readonly ConcurrentDictionary<int, DateTime> _smtpLastFailureUtc = new();
        private static readonly ConcurrentDictionary<(Type, string), Func<object, object?>> _accessorCache = new();

        // Cache file đính kèm (per-process)
        private static readonly MemoryCache _attachCache = new(new MemoryCacheOptions
        {
            SizeLimit = 128 * 1024 * 1024 // 128 MB
        });

        // ======================= Dependencies =======================
        private readonly IrMailSystemDbContext _db;
        private readonly IEmailSenderService _sender;
        private readonly IExecutionService _execService;
        private readonly IRenderService _render;
        private readonly IAudienceService _audienceService;
        private readonly IBackgroundJobClient _backgroundJobClient;

        public EmailProcessorService(
            IrMailSystemDbContext db,
            IEmailSenderService sender,
            IExecutionService execService,
            IRenderService render,
            IAudienceService audienceService,
            IBackgroundJobClient backgroundJobClient)
        {
            _db = db;
            _sender = sender;
            _execService = execService;
            _render = render;
            _audienceService = audienceService;
            _backgroundJobClient = backgroundJobClient;
        }

        // Cho phép bên ngoài reset health của một SMTP sau khi thay đổi/activate
        public static void ResetSmtpHealth(int smtpId)
        {
            _smtpHealth.TryRemove(smtpId, out _);
            _smtpSemaphores.TryRemove(smtpId, out _);
            _smtpLastSentUtc.TryRemove(smtpId, out _);
            _smtpLastFailureUtc.TryRemove(smtpId, out _);
        }

        // ======================= Entry wrappers =======================

        // Wrapper cho batch cũ: chuyển skip/take thành dải ID gần đúng để tránh trượt dữ liệu khi chạy song song
        public async Task ProcessExecutionBatchAsync(int executionId, int skip, int take, CancellationToken ct)
        {
            SharedSerilog.Information("[Compat] Batch exec {Id} skip={Skip} take={Take}", executionId, skip, take);
            var idWindow = await _db.CampaignExecutionDetails
                .Where(d => d.CampaignExecutionId == executionId)
                .OrderBy(d => d.Id)
                .Skip(skip)
                .Take(take <= 0 ? BatchSizeDefault : take)
                .Select(d => d.Id)
                .ToListAsync(ct);

            if (idWindow.Count == 0)
            {
                await CheckAndCompleteExecutionAsync(executionId, ct);
                return;
            }

            await ProcessExecutionRangeAsync(executionId, idWindow.First(), idWindow.Last(), ct);
        }

        // Hangfire-friendly overload (no CancellationToken)
        public Task ProcessExecutionRangeAsync(int executionId, int fromId, int toId)
            => ProcessExecutionRangeAsync(executionId, fromId, toId, CancellationToken.None);

        // ======================= Entry-point theo ID-range =======================
        public async Task ProcessExecutionRangeAsync(int executionId, int fromId, int toId, CancellationToken ct)
        {
            SharedSerilog.Information("Range exec {Id} [{From}..{To}]", executionId, fromId, toId);

            var execution = await _db.CampaignExecutions
                .Include(e => e.Campaign).ThenInclude(c => c.MailContent)
                .Include(e => e.Campaign).ThenInclude(c => c.CampaignAttachments)
                .AsNoTracking()
                .FirstOrDefaultAsync(e => e.Id == executionId && !e.IsDeleted, ct);

            if (execution == null)
            {
                SharedSerilog.Warning("Execution {Id} not found", executionId);
                return;
            }

            if (execution.Status == ExecutionStatus.Queued)
                await _execService.UpdateExecutionStatusAsync(executionId, ExecutionStatus.Running);

            // Nếu user vừa stop/cancel → bỏ qua
            var latestStatus = await _db.CampaignExecutions
                .Where(e => e.Id == executionId)
                .Select(e => e.Status)
                .FirstOrDefaultAsync(ct);
            if (latestStatus == ExecutionStatus.Stopped || latestStatus == ExecutionStatus.Canceled)
            {
                SharedSerilog.Warning("Execution {ExecId} is {Status}; aborting range processing", executionId, latestStatus);
                return;
            }

            var smtpConfigs = await _db.SmtpConfigs
                .Where(s => s.IsActive && !s.IsDeleted)
                .OrderBy(s => s.Order).ThenBy(s => s.CreatedAt)
                .AsNoTracking()
                .ToListAsync(ct);

            if (smtpConfigs.Count == 0)
            {
                SharedSerilog.Error(new Exception("No active SMTP configs"), "No active SMTP configs for execution {Id}", executionId);
                await _execService.UpdateExecutionStatusAsync(executionId, ExecutionStatus.Failed, DateTime.UtcNow);
                return;
            }

            // Nếu mọi SMTP đều đang pause thì đừng claim, lên lịch retry
            if (AllSmtpsPaused(smtpConfigs, out var earliestResume))
            {
                SharedSerilog.Warning("All SMTPs paused; skip range. Earliest resume at {ResumeAt:u}", earliestResume?.ToString("u") ?? "none");

                var shortPoll = TimeSpan.FromMinutes(1);
                try
                {
                    _backgroundJobClient.Schedule<EmailProcessorService>(
                        svc => svc.ProcessExecutionRangeAsync(executionId, fromId, toId),
                        shortPoll);
                }
                catch (Exception ex)
                {
                    SharedSerilog.Error(ex, "Failed to schedule short-poll range retry {ExecId}", executionId);
                }

                if (earliestResume.HasValue)
                {
                    var delay = earliestResume.Value - DateTime.UtcNow;
                    if (delay < TimeSpan.FromSeconds(15)) delay = TimeSpan.FromSeconds(15);
                    if (delay > TimeSpan.FromHours(6)) delay = TimeSpan.FromHours(6);
                    try
                    {
                        _backgroundJobClient.Schedule<EmailProcessorService>(
                            svc => svc.ProcessExecutionRangeAsync(executionId, fromId, toId),
                            delay);
                    }
                    catch (Exception ex)
                    {
                        SharedSerilog.Error(ex, "Failed to schedule range retry {ExecId}", executionId);
                    }
                }

                return;
            }

            // Trước khi claim, check lại trạng thái để tránh claim khi đã stop/cancel
            var statusBeforeClaim = await _db.CampaignExecutions
                .Where(e => e.Id == executionId)
                .Select(e => e.Status)
                .FirstOrDefaultAsync(ct);
            if (statusBeforeClaim == ExecutionStatus.Stopped || statusBeforeClaim == ExecutionStatus.Canceled)
            {
                SharedSerilog.Warning("Execution {ExecId} is {Status}; skipping claim for range [{From}..{To}]", executionId, statusBeforeClaim, fromId, toId);
                return;
            }

            // Claim: Pending -> Sending cho dải ID
            await _db.CampaignExecutionDetails
                .Where(d => d.CampaignExecutionId == executionId
                            && d.Id >= fromId && d.Id <= toId
                            && d.Status == EmailStatus.Pending)
                .ExecuteUpdateAsync(s => s.SetProperty(d => d.Status, EmailStatus.Sending)
                                          .SetProperty(d => d.LastTriedAt, DateTime.UtcNow), ct);

            var details = await _db.CampaignExecutionDetails
                .Where(d => d.CampaignExecutionId == executionId
                            && d.Id >= fromId && d.Id <= toId
                            && d.Status == EmailStatus.Sending)
                .OrderBy(d => d.Id)
                .ToListAsync(ct);

            if (details.Count == 0)
            {
                await CheckAndCompleteExecutionAsync(executionId, ct);
                return;
            }

            var globals = await LoadGlobalVariablesAsync(ct);
            var userVarEntities = await LoadUserVariableEntitiesAsync(ct);
            var attachments = PrepareAttachments(execution.Campaign);

            // CC/BCC từ config chiến dịch
            List<string>? ccList = null;
            List<string>? bccList = null;
            try
            {
                if (execution.Campaign.CcConfigId.HasValue && execution.Campaign.CcConfigId.Value > 0)
                {
                    var (ccs, _) = await _audienceService.BuildAsync(execution.Campaign.CcConfigId.Value, validOnly: true, groupId: null, take: 10000, ct);
                    ccList = ccs;
                }
                if (execution.Campaign.BccConfigId.HasValue && execution.Campaign.BccConfigId.Value > 0)
                {
                    var (bccs, _) = await _audienceService.BuildAsync(execution.Campaign.BccConfigId.Value, validOnly: true, groupId: null, take: 10000, ct);
                    bccList = bccs;
                }
            }
            catch (Exception ex)
            {
                SharedSerilog.Warning(ex, "Failed to build CC/BCC lists for execution {ExecId}", executionId);
            }

            // Notify initial stats
            try
            {
                var stats = await _execService.GetStatsAsync(executionId, ct);
                var dto = new ExecutionStatusDto
                {
                    ExecutionId = executionId,
                    Total = stats.Total,
                    Success = stats.Success,
                    Failed = stats.Failed,
                    Pending = stats.Pending,
                    InProgress = stats.InProgress,
                    TimestampUtc = DateTime.UtcNow
                };
            }
            catch { }

            // Prefetch clients để tránh N+1
            var clientIds = details.Where(d => d.ClientId.HasValue).Select(d => d.ClientId!.Value).Distinct().ToList();
            var clients = await _db.ImportedClients
                .Where(c => clientIds.Contains(c.Id))
                .AsNoTracking()
                .ToDictionaryAsync(c => c.Id, ct);

            var processedSinceNotify = 0;

            foreach (var detail in details)
            {
                try
                {
                    // Nếu user stop/cancel giữa chừng, revert các bản ghi còn Sending trong range về Pending
                    var curStatus = await _db.CampaignExecutions
                        .Where(e => e.Id == executionId)
                        .Select(e => e.Status)
                        .FirstOrDefaultAsync(ct);
                    if (curStatus == ExecutionStatus.Stopped || curStatus == ExecutionStatus.Canceled)
                    {
                        SharedSerilog.Warning("Execution {ExecId} changed to {Status}; revert remaining Sending to Pending and abort.", executionId, curStatus);

                        await _db.CampaignExecutionDetails
                            .Where(d => d.CampaignExecutionId == executionId && d.Id >= fromId && d.Id <= toId && d.Status == EmailStatus.Sending)
                            .ExecuteUpdateAsync(s => s.SetProperty(d => d.Status, EmailStatus.Pending), ct);
                        return;
                    }

                    // Build biến
                    clients.TryGetValue(detail.ClientId ?? 0, out var client);
                    var variables = BuildVariables(globals, userVarEntities, client);

                    // Render
                    var (subject, body) = await RenderEmailAsync(
                        contentId: execution.Campaign.MailContent?.Id ?? 0,
                        subjectTemplate: execution.Campaign.EmailSubject ?? string.Empty,
                        defaultBodyHtml: execution.Campaign.MailContent?.HtmlContent ?? DefaultBody(execution.Campaign),
                        variables,
                        ct);

                    // Gửi và cập nhật trạng thái atomically
                    await ProcessDetailCoreAsync(executionId, execution.Campaign, detail, smtpConfigs, variables, attachments, ccList, bccList, ct);

                    // periodic notify (mỗi 50)
                    processedSinceNotify++;
                    if (processedSinceNotify >= 50)
                    {
                        processedSinceNotify = 0;
                        try
                        {
                            var stats = await _execService.GetStatsAsync(executionId, ct);
                            var dto = new ExecutionStatusDto
                            {
                                ExecutionId = executionId,
                                Total = stats.Total,
                                Success = stats.Success,
                                Failed = stats.Failed,
                                Pending = stats.Pending,
                                InProgress = stats.InProgress,
                                LatestDetail = new ExecutionLatestDetailDto { DetailId = detail.Id, Email = detail.Email, Status = detail.Status.ToString(), Reason = null },
                                TimestampUtc = DateTime.UtcNow
                            };
                        }
                        catch { }
                    }
                }
                catch (OperationCanceledException) { throw; }
                catch (Exception ex)
                {
                    SharedSerilog.Error(ex, "Error detail {DetailId} exec {ExecId}", detail.Id, executionId);
                }
            }

            await CheckAndCompleteExecutionAsync(executionId, ct);

            try
            {
                var stats = await _execService.GetStatsAsync(executionId, ct);
                var dto = new ExecutionStatusDto
                {
                    ExecutionId = executionId,
                    Total = stats.Total,
                    Success = stats.Success,
                    Failed = stats.Failed,
                    Pending = stats.Pending,
                    InProgress = stats.InProgress,
                    TimestampUtc = DateTime.UtcNow
                };
            }
            catch { }
        }

        // ======================= Main flow (chạy nối tiếp) =======================
        private async Task ProcessPendingAsync(int executionId, Campaign campaign, List<SmtpConfig> smtps, CancellationToken ct)
        {
            var globals = await LoadGlobalVariablesAsync(ct);
            var userVarEntities = await LoadUserVariableEntitiesAsync(ct);
            var attachments = PrepareAttachments(campaign);

            while (true)
            {
                if (AllSmtpsPaused(smtps, out var earliestResume))
                {
                    SharedSerilog.Warning("All SMTPs paused; stop loop. Earliest resume at {ResumeAt:u}", earliestResume?.ToString("u") ?? "none");
                    await Task.Delay(AllPausedIdleDelayMs, ct);
                    return;
                }

                // Claim một lượt nhỏ Pending -> Sending (TOP N)
                await _db.CampaignExecutionDetails
                    .Where(d => d.CampaignExecutionId == executionId && d.Status == EmailStatus.Pending)
                    .OrderBy(d => d.Id)
                    .Take(BatchSizeDefault)
                    .ExecuteUpdateAsync(s => s.SetProperty(d => d.Status, EmailStatus.Sending)
                                              .SetProperty(d => d.LastTriedAt, DateTime.UtcNow), ct);

                var details = await _db.CampaignExecutionDetails
                    .Where(d => d.CampaignExecutionId == executionId && d.Status == EmailStatus.Sending)
                    .OrderBy(d => d.Id)
                    .Take(BatchSizeDefault)
                    .ToListAsync(ct);

                if (details.Count == 0) break;

                // CC/BCC từ config chiến dịch (sequential)
                List<string>? ccList = null;
                List<string>? bccList = null;
                try
                {
                    if (campaign.CcConfigId.HasValue && campaign.CcConfigId.Value > 0)
                    {
                        var (ccs, _) = await _audienceService.BuildAsync(campaign.CcConfigId.Value, validOnly: true, groupId: null, take: 10000, ct);
                        ccList = ccs;
                    }
                    if (campaign.BccConfigId.HasValue && campaign.BccConfigId.Value > 0)
                    {
                        var (bccs, _) = await _audienceService.BuildAsync(campaign.BccConfigId.Value, validOnly: true, groupId: null, take: 10000, ct);
                        bccList = bccs;
                    }
                }
                catch (Exception ex)
                {
                    SharedSerilog.Warning(ex, "Failed to build CC/BCC lists for execution {ExecId}", executionId);
                }

                // Prefetch clients
                var clientIds = details.Where(d => d.ClientId.HasValue).Select(d => d.ClientId!.Value).Distinct().ToList();
                var clients = await _db.ImportedClients
                    .Where(c => clientIds.Contains(c.Id))
                    .AsNoTracking()
                    .ToDictionaryAsync(c => c.Id, ct);

                foreach (var d in details)
                {
                    ct.ThrowIfCancellationRequested();
                    clients.TryGetValue(d.ClientId ?? 0, out var client);
                    var variables = BuildVariables(globals, userVarEntities, client);
                    await ProcessDetailCoreAsync(executionId, campaign, d, smtps, variables, attachments, ccList, bccList, ct);
                }

                await Task.Delay(DelayBetweenBatchesMs, ct);
            }
        }

        private async Task ProcessDetailCoreAsync(
            int executionId,
            Campaign campaign,
            CampaignExecutionDetail detail,
            List<SmtpConfig> smtpConfigs,
            IDictionary<string, object> variables,
            List<EmailAttachment>? attachments,
            List<string>? cc,
            List<string>? bcc,
            CancellationToken ct)
        {
            var (subject, body) = await RenderEmailAsync(
                contentId: campaign.MailContent?.Id ?? 0,
                subjectTemplate: campaign.EmailSubject ?? string.Empty,
                defaultBodyHtml: campaign.MailContent?.HtmlContent ?? DefaultBody(campaign),
                variables,
                ct);

            var (success, message, smtpUsed, attemptsUsed) = await TrySendWithRetriesAsync(
                smtpConfigs, detail.Email, subject, body, attachments, cc, bcc, ct);

            var newRetryCount = detail.RetryCount + attemptsUsed;
            var lastTried = DateTime.UtcNow;

            if (attemptsUsed == 0)
            {
                // không có attempt (vì toàn SMTP pause) → trả về Pending
                var rows = await _db.CampaignExecutionDetails
                    .Where(d => d.Id == detail.Id && d.Status == EmailStatus.Sending)
                    .ExecuteUpdateAsync(s => s.SetProperty(d => d.Status, EmailStatus.Pending)
                                              .SetProperty(d => d.LastTriedAt, (DateTime?)lastTried)
                                              .SetProperty(d => d.RetryCount, newRetryCount), ct);

                if (rows > 0)
                {
                    detail.Status = EmailStatus.Pending;
                    detail.LastTriedAt = lastTried;
                    detail.RetryCount = newRetryCount;
                }
                else
                {
                    // fallback unconditional (trong trường hợp trạng thái đã bị worker khác đổi trước đó)
                    var rows2 = await _db.CampaignExecutionDetails
                        .Where(d => d.Id == detail.Id)
                        .ExecuteUpdateAsync(s => s.SetProperty(d => d.Status, EmailStatus.Pending)
                                                  .SetProperty(d => d.LastTriedAt, (DateTime?)lastTried)
                                                  .SetProperty(d => d.RetryCount, newRetryCount), ct);
                    if (rows2 > 0)
                    {
                        detail.Status = EmailStatus.Pending;
                        detail.LastTriedAt = lastTried;
                        detail.RetryCount = newRetryCount;
                    }
                }
            }
            else if (success)
            {
                // thành công → Success
                var rows = await _db.CampaignExecutionDetails
                    .Where(d => d.Id == detail.Id && d.Status == EmailStatus.Sending)
                    .ExecuteUpdateAsync(s => s.SetProperty(d => d.Status, EmailStatus.Success)
                                              .SetProperty(d => d.LastTriedAt, (DateTime?)lastTried)
                                              .SetProperty(d => d.RetryCount, newRetryCount), ct);

                if (rows > 0)
                {
                    detail.Status = EmailStatus.Success;
                    detail.LastTriedAt = lastTried;
                    detail.RetryCount = newRetryCount;
                }
                else
                {
                    var rows2 = await _db.CampaignExecutionDetails
                        .Where(d => d.Id == detail.Id)
                        .ExecuteUpdateAsync(s => s.SetProperty(d => d.Status, EmailStatus.Success)
                                                  .SetProperty(d => d.LastTriedAt, (DateTime?)lastTried)
                                                  .SetProperty(d => d.RetryCount, newRetryCount), ct);
                    if (rows2 > 0)
                    {
                        detail.Status = EmailStatus.Success;
                        detail.LastTriedAt = lastTried;
                        detail.RetryCount = newRetryCount;
                    }
                }
            }
            else
            {
                // thất bại → ghi CampaignSendRetry (dedupe) + set Pending/Failed tùy vào transient và RetryLimit
                var resultingStatus = await AddOrRefreshRetryAsync(detail.Id, smtpUsed, message, newRetryCount, smtpConfigs, ct);

                var rows = await _db.CampaignExecutionDetails
                    .Where(d => d.Id == detail.Id && d.Status == EmailStatus.Sending)
                    .ExecuteUpdateAsync(s => s.SetProperty(d => d.Status, resultingStatus)
                                              .SetProperty(d => d.LastTriedAt, (DateTime?)lastTried)
                                              .SetProperty(d => d.RetryCount, newRetryCount), ct);

                if (rows > 0)
                {
                    detail.Status = resultingStatus;
                    detail.LastTriedAt = lastTried;
                    detail.RetryCount = newRetryCount;
                }
                else
                {
                    var rows2 = await _db.CampaignExecutionDetails
                        .Where(d => d.Id == detail.Id)
                        .ExecuteUpdateAsync(s => s.SetProperty(d => d.Status, resultingStatus)
                                                  .SetProperty(d => d.LastTriedAt, (DateTime?)lastTried)
                                                  .SetProperty(d => d.RetryCount, newRetryCount), ct);
                    if (rows2 > 0)
                    {
                        detail.Status = resultingStatus;
                        detail.LastTriedAt = lastTried;
                        detail.RetryCount = newRetryCount;
                    }
                }
            }
        }

        // ======================= SMTP helpers =======================

        private static bool IsTransient(string? msg)
        {
            if (string.IsNullOrWhiteSpace(msg)) return false;
            var m = msg.ToLowerInvariant();
            return m.Contains("421") || m.Contains("450") || m.Contains("451") || m.Contains("452")
                || m.Contains("rate") || m.Contains("quota") || m.Contains("temporary") || m.Contains("temporar")
                || m.Contains("timed out") || m.Contains("timeout") || m.Contains("could not connect") || m.Contains("connection");
        }

        // Insert CampaignSendRetry (dedupe), trả về trạng thái nên set cho detail (Pending/Failed)
        private async Task<EmailStatus> AddOrRefreshRetryAsync(
            int detailId,
            SmtpConfig? smtpUsed,
            string message,
            int attemptNumber,
            List<SmtpConfig> smtpConfigs,
            CancellationToken ct)
        {
            var retry = new CampaignSendRetry
            {
                ExecutionDetailId = detailId,
                SmtpConfigId = smtpUsed?.Id ?? 0,
                AttemptNumber = attemptNumber,
                TriedAt = DateTime.UtcNow,
                Status = EmailStatus.Failed.ToString(),
                Reason = message,
                CreatedAt = DateTime.UtcNow
            };

            _db.CampaignSendRetries.Add(retry);

            try
            {
                await _db.SaveChangesAsync(ct);
            }
            catch (Microsoft.EntityFrameworkCore.DbUpdateException dbEx) when (dbEx.InnerException is Microsoft.Data.SqlClient.SqlException sqlEx && (sqlEx.Number == 2601 || sqlEx.Number == 2627))
            {
                SharedSerilog.Warning(dbEx, "Duplicate retry insertion detected for detail {DetailId} attempt {Attempt}. Refreshing state.", detailId, attemptNumber);

                _db.Entry(retry).State = Microsoft.EntityFrameworkCore.EntityState.Detached;

                var existing = await _db.CampaignSendRetries
                    .Where(r => r.ExecutionDetailId == detailId && r.AttemptNumber == attemptNumber)
                    .FirstOrDefaultAsync(ct);

                if (existing != null)
                {
                    existing.TriedAt = DateTime.UtcNow;
                    existing.Reason = message;
                    try { await _db.SaveChangesAsync(ct); } catch { }
                }
            }

            var maxLimit = smtpConfigs.Max(s => (int?)s.RetryLimit) ?? int.MaxValue;
            var canRetry = IsTransient(message) && attemptNumber < maxLimit;
            return canRetry ? EmailStatus.Pending : EmailStatus.Failed;
        }

        private async Task<(bool ok, string message, SmtpConfig? smtp, int attemptsUsed)>
        TrySendWithRetriesAsync(
            List<SmtpConfig> smtpConfigs,
            string to,
            string subject,
            string body,
            List<EmailAttachment>? attachments,
            List<string>? cc,
            List<string>? bcc,
            CancellationToken ct)
        {
            if (smtpConfigs is null || smtpConfigs.Count == 0)
                return (false, "No SMTP configured", null, 0);

            // Ưu tiên theo Order, rồi CreatedAt
            var ordered = smtpConfigs
                .OrderBy(s => s.Order)
                .ThenBy(s => s.CreatedAt)
                .ToList();

            if (AllSmtpsPaused(ordered, out var resumeAt))
            {
                SharedSerilog.Warning("All SMTPs are paused; earliest resume at {ResumeAt:u}", resumeAt?.ToString("u") ?? "none");
                return (false, "All SMTPs are paused; no attempt made", null, 0);
            }

            string lastMessage = string.Empty;
            SmtpConfig? lastTried = null;
            int totalAttempts = 0;

            for (int i = 0; i < ordered.Count; i++)
            {
                var current = ordered[i];

                if (_smtpHealth.TryGetValue(current.Id, out var h) &&
                    h.PauseUntil.HasValue && h.PauseUntil.Value > DateTime.UtcNow)
                {
                    SharedSerilog.Debug("SMTP {SmtpId} paused until {Until:u}; skip.", current.Id, h.PauseUntil);
                    continue;
                }

                for (int attempt = 1; attempt <= PerSmtpMaxAttempts; attempt++)
                {
                    ct.ThrowIfCancellationRequested();

                    lastTried = current;

                    // rate spacing + jitter
                    if (current.RateLimitPerSecond > 0)
                    {
                        var last = _smtpLastSentUtc.GetOrAdd(current.Id, DateTime.MinValue);
                        var minSpacing = (int)(1000.0 / Math.Max(1, current.RateLimitPerSecond));
                        var jitter = (int)(minSpacing * (Random.Shared.NextDouble() * 0.6 - 0.3));
                        var wait = Math.Max(0, minSpacing + jitter - (int)(DateTime.UtcNow - last).TotalMilliseconds);
                        if (wait > 0) await Task.Delay(wait, ct);
                    }

                    // semaphore per SMTP
                    var sem = _smtpSemaphores.GetOrAdd(current.Id,
                        _ => new SemaphoreSlim(Math.Max(1, Math.Min(4, Math.Max(1, current.RateLimitPerSecond)))));
                    await sem.WaitAsync(ct);

                    BaseResponse<bool>? result = null;
                    try
                    {
                        // Gửi bằng SMTP hiện tại
                        result = await _sender.SendEmailAsync(current, to, subject, body, attachments, cc, bcc);
                        _smtpLastSentUtc[current.Id] = DateTime.UtcNow;

                        // chỉ tăng sau khi thật sự gửi xong
                        totalAttempts++;
                    }
                    finally
                    {
                        sem.Release();
                    }

                    var ok = result?.Data == true;
                    var message = result?.Message ?? string.Empty;
                    lastMessage = message;

                    if (ok)
                    {
                        _smtpHealth.AddOrUpdate(current.Id, (0, null), (_, _) => (0, null));
                        return (true, message, current, totalAttempts);
                    }

                    if (IsDailyQuotaExceeded(message))
                    {
                        var until = DateTime.UtcNow.AddMinutes(QuotaPauseMinutes);
                        _smtpHealth[current.Id] = (_smtpHealth.TryGetValue(current.Id, out var old)
                            ? (old.Failures + 1, until)
                            : (1, until));
                        SharedSerilog.Warning("Quota exceeded on SMTP {SmtpId}. Pausing for {Minutes} minutes until {Until:u}.",
                            current.Id, QuotaPauseMinutes, until);
                        // chuyển sang SMTP kế tiếp
                        break;
                    }

                    // Reset failure count nếu cách lần fail trước quá lâu
                    if (_smtpLastFailureUtc.TryGetValue(current.Id, out var lastFail) &&
                        (DateTime.UtcNow - lastFail).TotalMinutes > FailureWindowMinutes)
                    {
                        _smtpHealth[current.Id] = (0, null);
                    }

                    var cur = _smtpHealth.AddOrUpdate(current.Id, (1, null),
                        (_, old) => (old.Failures + 1, old.PauseUntil));

                    _smtpLastFailureUtc[current.Id] = DateTime.UtcNow;

                    SharedSerilog.Debug("SMTP health updated for {SmtpId}: Failures={Failures}, PauseUntil={PauseUntil}",
                        current.Id, cur.Failures, cur.PauseUntil!);

                    if (attempt == PerSmtpMaxAttempts &&
                        cur.Failures >= FailurePauseThreshold &&
                        (!cur.PauseUntil.HasValue || cur.PauseUntil.Value <= DateTime.UtcNow))
                    {
                        var until = DateTime.UtcNow.AddMinutes(PauseMinutes);
                        _smtpHealth[current.Id] = (cur.Failures, until);
                        SharedSerilog.Warning("Pausing SMTP {SmtpId} for {Minutes} minutes after {Failures} failures.",
                            current.Id, PauseMinutes, cur.Failures);
                        // chuyển sang SMTP kế tiếp
                        break;
                    }

                    var backoffMs = (int)(Math.Pow(2, attempt) * 250) + Random.Shared.Next(0, 200);
                    await Task.Delay(backoffMs, ct);
                }
            }

            return (false, lastMessage, lastTried, totalAttempts);
        }

        private static bool AllSmtpsPaused(IEnumerable<SmtpConfig> smtps, out DateTime? earliestResumeUtc)
        {
            DateTime now = DateTime.UtcNow;
            DateTime? earliest = null;
            bool anyActive = false;

            var statuses = new List<string>();

            foreach (var s in smtps)
            {
                if (_smtpHealth.TryGetValue(s.Id, out var h) && h.PauseUntil.HasValue && h.PauseUntil.Value > now)
                {
                    statuses.Add($"SMTP {s.Id} paused until {h.PauseUntil.Value:u}");
                    if (!earliest.HasValue || h.PauseUntil.Value < earliest.Value)
                        earliest = h.PauseUntil.Value;
                    continue;
                }
                statuses.Add($"SMTP {s.Id} active");
                anyActive = true;
            }

            if (anyActive)
            {
                // log nhẹ khi còn SMTP active
                SharedSerilog.Debug("SMTP statuses: {Statuses}", string.Join(", ", statuses));
                earliestResumeUtc = null;
                return false;
            }

            SharedSerilog.Warning("All SMTPs paused. Details: {Statuses}. Earliest resume: {Earliest}", string.Join(", ", statuses), earliest?.ToString("u") ?? "none");
            earliestResumeUtc = earliest;
            return true;
        }

        // ======================= Template helpers =======================

        private async Task<IDictionary<string, object>> LoadGlobalVariablesAsync(CancellationToken ct)
            => (await _db.Variables
                .Where(v => v.VariableScope == "GLOBAL")
                .AsNoTracking()
                .GroupBy(v => v.VariableKey)
                .Select(g => new { Key = g.Key!, Val = g.OrderByDescending(x => x.Id).Select(x => x.VariableValue).FirstOrDefault() })
                .ToListAsync(ct))
                .ToDictionary(x => x.Key, x => (object)(x.Val ?? string.Empty), StringComparer.OrdinalIgnoreCase);

        private async Task<List<Variable>> LoadUserVariableEntitiesAsync(CancellationToken ct) =>
            await _db.Variables.Where(v => v.VariableScope == "USER").AsNoTracking().ToListAsync(ct);

        private Dictionary<string, object> BuildVariables(
            IDictionary<string, object> globals, List<Variable> userVars, ImportedClient? client)
        {
            var vars = new Dictionary<string, object>(StringComparer.OrdinalIgnoreCase);
            var company = new Dictionary<string, object>(StringComparer.OrdinalIgnoreCase);

            // GLOBAL
            foreach (var g in globals)
            {
                var rawKey = g.Key ?? string.Empty;
                var rawVal = g.Value ?? string.Empty;

                vars[rawKey] = rawVal;

                var aliasWhole = ToPascal(rawKey);
                if (!string.IsNullOrWhiteSpace(aliasWhole) && !vars.ContainsKey(aliasWhole))
                    vars[aliasWhole] = rawVal;

                if (rawKey.StartsWith("company_", StringComparison.OrdinalIgnoreCase))
                {
                    var name = rawKey[8..];
                    if (!string.IsNullOrWhiteSpace(name))
                    {
                        company[name] = rawVal;
                        var aliasName = ToPascal(name);
                        if (!string.IsNullOrWhiteSpace(aliasName) && !company.ContainsKey(aliasName))
                            company[aliasName] = rawVal;
                    }
                }
            }
            if (company.Count > 0) vars["company"] = company;

            // USER
            var userMap = new Dictionary<string, object>(StringComparer.OrdinalIgnoreCase);
            foreach (var v in userVars)
            {
                var key = v.VariableKey ?? string.Empty;
                object value = v.VariableValue ?? string.Empty;

                if (client != null)
                {
                    var baseKey = key.StartsWith("user_", StringComparison.OrdinalIgnoreCase) ? key[5..] : key;
                    foreach (var cand in Candidates(baseKey))
                    {
                        if (TryGetProperty(client, cand, out var pv) && pv != null)
                        {
                            value = pv;
                            break;
                        }
                    }
                }

                userMap[key] = value ?? string.Empty;
                vars[key] = value ?? string.Empty;

                var baseK = key.StartsWith("user_", StringComparison.OrdinalIgnoreCase) ? key[5..] : key;
                var alias = ToPascal(baseK);
                if (!string.IsNullOrWhiteSpace(alias) && !vars.ContainsKey(alias))
                    vars[alias] = value ?? string.Empty;
                if (!vars.ContainsKey(baseK))
                    vars[baseK] = value ?? string.Empty;
            }

            if (userMap.Count > 0 || client != null)
            {
                var ug = new Dictionary<string, object>(StringComparer.OrdinalIgnoreCase);

                foreach (var kv in userMap)
                {
                    var name = kv.Key.StartsWith("user_", StringComparison.OrdinalIgnoreCase) ? kv.Key[5..] : kv.Key;
                    if (string.IsNullOrWhiteSpace(name)) continue;
                    ug[name] = kv.Value ?? string.Empty;
                    var alias = ToPascal(name);
                    if (!ug.ContainsKey(alias)) ug[alias] = kv.Value ?? string.Empty;
                }

                if (client != null)
                {
                    foreach (var p in client.GetType().GetProperties())
                    {
                        if (TryGetProperty(client, p.Name, out var pv) && pv != null)
                        {
                            if (!ug.ContainsKey(p.Name)) ug[p.Name] = pv;
                            var lower = char.ToLowerInvariant(p.Name[0]) + p.Name[1..];
                            if (!ug.ContainsKey(lower)) ug[lower] = pv;
                        }
                    }
                }

                vars["user"] = ug;
            }

            if (client != null) vars["client"] = client;

            vars["variables"] = new Dictionary<string, object>(vars, StringComparer.OrdinalIgnoreCase);

            return vars;

            static IEnumerable<string> Candidates(string baseKey)
            {
                var tail = baseKey.Replace("_", " ");
                var pascal = ToPascal(tail);
                yield return pascal;            // Email
                yield return "User" + pascal;   // UserEmail
                yield return baseKey;           // email
            }

            static string ToPascal(string key)
            {
                if (string.IsNullOrWhiteSpace(key)) return string.Empty;
                var parts = key.Replace("_", " ").Split(' ', StringSplitOptions.RemoveEmptyEntries);
                return string.Concat(parts.Select(p => char.ToUpperInvariant(p[0]) + p[1..]));
            }
        }

        private static bool TryGetProperty(object target, string propName, out object? value)
        {
            var t = target.GetType();
            var cacheKey = (t, propName.ToLowerInvariant());
            var getter = _accessorCache.GetOrAdd(cacheKey, _ =>
            {
                var param = Expression.Parameter(typeof(object), "obj");
                var cast = Expression.Convert(param, t);
                var prop = t.GetProperty(propName,
                    System.Reflection.BindingFlags.Public | System.Reflection.BindingFlags.Instance | System.Reflection.BindingFlags.IgnoreCase);
                if (prop == null) return _ => null;
                var access = Expression.Property(cast, prop);
                var box = Expression.Convert(access, typeof(object));
                return Expression.Lambda<Func<object, object?>>(box, param).Compile();
            });

            value = getter(target);
            return value != null;
        }

        private async Task<(string Subject, string Body)> RenderEmailAsync(
            int contentId,
            string subjectTemplate,
            string defaultBodyHtml,
            object variables,
            CancellationToken ct)
        {
            try
            {
                var dyn = ToExpandoDeep(variables);
                var res = await _render.RenderAsync(contentId, subjectTemplate, dyn, ct);
                var subject = res.Subject ?? subjectTemplate;
                var body = res.BodyHtml ?? defaultBodyHtml;
                return (subject, body);
            }
            catch (Exception ex)
            {
                SharedSerilog.Warning(ex, "Render failed, fallback to default body");
                return (subjectTemplate, defaultBodyHtml);
            }
        }

        private static object ToExpandoDeep(object? value)
        {
            if (value == null) return string.Empty;

            if (value is IDictionary<string, object> dict)
            {
                var exp = new ExpandoObject();
                if (exp is IDictionary<string, object> expDict)
                {
                    foreach (var kv in dict)
                        expDict[kv.Key ?? string.Empty] = ToExpandoDeep(kv.Value);
                    return exp;
                }
                return dict;
            }

            if (value is System.Collections.IDictionary anyDict)
            {
                var exp = new ExpandoObject();
                if (exp is IDictionary<string, object> expDict)
                {
                    foreach (var key in anyDict.Keys)
                    {
                        var k = key?.ToString() ?? string.Empty;
                        expDict[k] = ToExpandoDeep(key != null ? anyDict[key] : null);
                    }
                    return exp;
                }
                return anyDict;
            }

            if (value is System.Collections.IEnumerable en && value is not string)
            {
                var list = new List<object>();
                foreach (var item in en) list.Add(ToExpandoDeep(item));
                return list;
            }

            return value;
        }

        private static string DefaultBody(Campaign c) =>
            $@"<html><body>
            <h2>{c.CampaignName}</h2>
            <p>Đây là email từ campaign: {c.CampaignName}</p>
            <p>Trân trọng!</p>
            </body></html>";

        private List<EmailAttachment>? PrepareAttachments(Campaign campaign)
        {
            if (campaign.CampaignAttachments == null || campaign.CampaignAttachments.Count == 0)
                return null;

            var list = new List<EmailAttachment>();
            foreach (var a in campaign.CampaignAttachments)
            {
                var fa = a.FileAttachment;
                if (fa == null) continue;
                var path = fa.FilePath;
                if (string.IsNullOrWhiteSpace(path) || !System.IO.File.Exists(path)) continue;

                var cacheKey = $"{campaign.Id}:{path}";
                if (!_attachCache.TryGetValue(cacheKey, out byte[]? content))
                {
                    try
                    {
                        content = System.IO.File.ReadAllBytes(path);
                        _attachCache.Set(cacheKey, content, new MemoryCacheEntryOptions
                        {
                            SlidingExpiration = TimeSpan.FromMinutes(30),
                            Size = content.Length
                        });
                    }
                    catch
                    {
                        continue; // skip lỗi đọc file
                    }
                }

                list.Add(new EmailAttachment
                {
                    FileName = fa.FileName,
                    Content = content!,
                    ContentType = fa.MineType ?? "application/octet-stream"
                });
            }
            return list.Count > 0 ? list : null;
        }

        private static bool IsDailyQuotaExceeded(string? msg)
        {
            if (string.IsNullOrWhiteSpace(msg)) return false;
            var m = msg.ToLowerInvariant();
            return m.Contains("daily user sending limit exceeded")
                || m.Contains("daily sending limit exceeded")
                || m.Contains("you have exceeded your daily sending limit")
                || m.Contains("rate limit for sending")
                || m.Contains("quota exceeded");
        }

        // ======================= Finalization =======================

        private async Task CheckAndCompleteExecutionAsync(int executionId, CancellationToken ct)
        {
            try
            {
                var anyLeft = await _db.CampaignExecutionDetails
                    .AnyAsync(d => d.CampaignExecutionId == executionId &&
                                   (d.Status == EmailStatus.Pending || d.Status == EmailStatus.Sending), ct);
                if (!anyLeft)
                {
                    SharedSerilog.Information("All details finished for execution {ExecId}, marking Completed", executionId);
                    await _execService.UpdateExecutionStatusAsync(executionId, ExecutionStatus.Completed, DateTime.UtcNow);
                }
            }
            catch (Exception ex)
            {
                SharedSerilog.Error(ex, "Failed to finalize execution {ExecId}", executionId);
            }
        }

        [Obsolete("Prefer scheduling ProcessExecutionRangeAsync jobs via Hangfire.")]
        public async Task ProcessCampaignExecutionAsync(int executionId, CancellationToken ct)
        {
            var execution = await _db.CampaignExecutions
                .Include(e => e.Campaign).ThenInclude(c => c.MailContent)
                .Include(e => e.Campaign).ThenInclude(c => c.CampaignAttachments)
                .AsNoTracking()
                .FirstOrDefaultAsync(e => e.Id == executionId && !e.IsDeleted, ct);

            if (execution == null)
            {
                SharedSerilog.Warning("Execution {Id} not found", executionId);
                return;
            }

            if (execution.Status == ExecutionStatus.Queued)
                await _execService.UpdateExecutionStatusAsync(executionId, ExecutionStatus.Running);

            var smtpConfigs = await _db.SmtpConfigs
                    .Where(s => s.IsActive && !s.IsDeleted)
                    .OrderBy(s => s.Order).ThenBy(s => s.CreatedAt)
                    .AsNoTracking()
                    .ToListAsync(ct);

            if (smtpConfigs.Count == 0)
            {
                SharedSerilog.Error(new Exception("No active SMTP configs"), "No active SMTP configs for execution {Id}", executionId);
                await _execService.UpdateExecutionStatusAsync(executionId, ExecutionStatus.Failed, DateTime.UtcNow);
                return;
            }

            await ProcessPendingAsync(executionId, execution.Campaign, smtpConfigs, ct);
            await CheckAndCompleteExecutionAsync(executionId, ct);
        }
    }
}
