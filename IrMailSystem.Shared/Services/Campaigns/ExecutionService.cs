namespace IrMailSystem.Shared.Services.Campaigns;

using Hangfire;
using Microsoft.EntityFrameworkCore;
using System.Linq.Expressions;
using IrMailSystem.Shared.WorkerServices;
using IrMailSystem.Shared.Constants.Enum;
using IrMailSystem.Shared.Entities.Campaigns;
using IrMailSystem.Shared.Exceptions;
using IrMailSystem.Shared.Models.Campaigns;
using IrMailSystem.Shared.Models;
using AutoMapper;
using IrMailSystem.Shared.Repositories;
using IrMailSystem.Shared.Extensions;

public interface IExecutionService
{
    Task<int> EnqueueAsync(int campaignId, string executedBy, ExecutionMode mode, CancellationToken ct, bool force = false);
    // Hangfire-friendly overload (no CancellationToken) so jobs can be serialized without token
    Task<int> EnqueueAsync(int campaignId, string executedBy, ExecutionMode mode, bool force = false);
    Task FanOutAsync(int executionId, CancellationToken ct);
    Task<BaseResponse<TPaging<CampaignExecutionResponse>>> GetPagingAsync(CampaignExecutionFilter filter, CancellationToken ct);
    [Obsolete("Use Hangfire worker (IEmailBatchProcessor) thay vì chạy tại chỗ.")]
    Task ProcessAsync(int executionId, CancellationToken ct);
    Task RetryFailedAsync(int executionId, IEnumerable<int>? detailIds, CancellationToken ct);
    Task<CampaignExecutionStatsResponse> GetStatsAsync(int executionId, CancellationToken ct);
    Task PauseAsync(int executionId, CancellationToken ct);
    Task ResumeAsync(int executionId, CancellationToken ct);
    Task UpdateExecutionStatusAsync(int executionId, ExecutionStatus status, DateTime? at = null);
    Task<BaseResponse<TPaging<CampaignExecutionDetailResponse>>> GetDetailsPagingAsync(int executionId, CampaignExecutionDetailFilter filter, CancellationToken ct);
}

public class ExecutionService : IExecutionService
{
    private readonly IMapper _mapper;
    private readonly ICampaignRepository _campaignRepo;
    private readonly ICampaignExecutionRepository _executionRepo;
    private readonly ICampaignExecutionDetailRepository _detailRepo;
    private readonly IAudienceService _audienceService;
    private readonly IrMailSystemDbContext _dbContext;
    private readonly IBackgroundJobClient _backgroundJobClient;

    // TODO: đưa vào IOptions trong thực tế
    private const int DefaultBatchSize = 200;

    public ExecutionService(
        ICampaignRepository campaignRepo,
        ICampaignExecutionRepository executionRepo,
        ICampaignExecutionDetailRepository detailRepo,
        IAudienceService audienceService,
        IrMailSystemDbContext dbContext,
        IBackgroundJobClient backgroundJobClient,
        IMapper mapper)
    {
        _campaignRepo = campaignRepo;
        _executionRepo = executionRepo;
        _detailRepo = detailRepo;
        _audienceService = audienceService;
        _dbContext = dbContext;
        _backgroundJobClient = backgroundJobClient;
        _mapper = mapper;
    }

    public async Task<int> EnqueueAsync(int campaignId, string executedBy, ExecutionMode mode, CancellationToken ct, bool force = false)
    {
        var campaign = await _campaignRepo.GetByIdWithDetailsAsync(campaignId);
        if (campaign == null) throw new NotFoundException("Campaign not found");

        // If campaign is scheduled and has a ScheduledTimeUtc in the future, block non-forced immediate sends.
        // Allow Hangfire-scheduled enqueue (mode == Scheduled) to proceed even if time is slightly in the past.
        if (campaign.IsScheduled && campaign.ScheduledTime.HasValue)
        {
            var scheduledUtc = campaign.ScheduledTime.Value;
            if (scheduledUtc > DateTime.UtcNow && !force && mode != ExecutionMode.Scheduled)
            {
                // Campaign is scheduled in future; disallow immediate enqueue unless forced.
                throw new DomainValidationException("Scheduled time must be in the future");
            }
        }

        // (Tuỳ chọn) Ngăn enqueue trùng khi đã có exec Queued/Running
        // ...

        var exec = new CampaignExecution
        {
            CampaignId = campaignId,
            ExecutionMode = mode,
            ExecutedBy = executedBy,
            StartTime = null,
            EndTime = null,
            Status = ExecutionStatus.Queued
        };

        await _executionRepo.AddAsync(exec);
        await _executionRepo.SaveChangesAsync();

        // Fan-out ngay (có transaction bên trong)
        await FanOutAsync(exec.Id, ct);

        // Lấy toàn bộ ID của details để chia theo ID-range (keyset), tránh trùng/thiếu do Skip/Take
        var allIds = await _dbContext.CampaignExecutionDetails
            .Where(d => d.CampaignExecutionId == exec.Id)
            .OrderBy(d => d.Id)
            .Select(d => d.Id)
            .ToListAsync(ct);

        SharedSerilog.Information("Enqueuing jobs by ID-range for execution {ExecutionId} (total {Total}, batchSize={BatchSize})",
            exec.Id, allIds.Count, DefaultBatchSize);

        await EnqueueRangesAsync(exec.Id, allIds, DefaultBatchSize, ct);

        return exec.Id;
    }

    // Hangfire-friendly overload implementation delegates to the main EnqueueAsync with CancellationToken.None
    public Task<int> EnqueueAsync(int campaignId, string executedBy, ExecutionMode mode, bool force = false)
        => EnqueueAsync(campaignId, executedBy, mode, CancellationToken.None, force);

    public async Task FanOutAsync(int executionId, CancellationToken ct)
    {
        using var tx = await _dbContext.Database.BeginTransactionAsync(ct);

        var exec = await _executionRepo.GetByIdAsync(executionId);
        if (exec == null) throw new NotFoundException("Execution not found");

        var campaign = await _campaignRepo.GetByIdWithDetailsAsync(exec.CampaignId);
        if (campaign == null) throw new NotFoundException("Campaign not found");

        // Build audience từ ToConfigId
        var (emails, _) = await _audienceService.BuildAsync(campaign.ToConfigId, validOnly: true, groupId: null, take: 1_000_000, ct);

        // Normalize + dedupe
        var distinct = emails
            .Select(e => (e ?? string.Empty).Trim())
            .Where(e => !string.IsNullOrWhiteSpace(e))
            .Distinct(StringComparer.OrdinalIgnoreCase)
            .ToList();

        if (distinct.Count == 0)
        {
            exec.Status = ExecutionStatus.Failed;
            exec.EndTime = DateTime.UtcNow;
            await _executionRepo.UpdateAsync(exec);
            await _executionRepo.SaveChangesAsync();
            await tx.CommitAsync(ct);
            SharedSerilog.Warning("No recipients for execution {Id}", executionId);
            return;
        }

        // Resolve client theo email
        var clients = await _dbContext.ImportedClients
            .Where(c => !c.IsDeleted && distinct.Contains(c.Email))
            .Select(c => new { c.Id, c.Email })
            .ToListAsync(ct);

        var clientByEmail = clients
            .GroupBy(c => (c.Email ?? string.Empty).Trim(), StringComparer.OrdinalIgnoreCase)
            .ToDictionary(g => g.Key, g => g.First().Id, StringComparer.OrdinalIgnoreCase);

        var now = DateTime.UtcNow;
        var details = distinct.Select(email =>
        {
            clientByEmail.TryGetValue(email, out var clientId);
            return new CampaignExecutionDetail
            {
                CampaignExecutionId = executionId,
                Email = email,
                ClientId = clientId == 0 ? null : clientId,
                Status = EmailStatus.Pending,
                RetryCount = 0,
                CreatedAt = now
            };
        }).ToList();

        await _detailRepo.AddRangeAsync(details);
        await _detailRepo.SaveChangesAsync();

        // Cập nhật execution → Running
        exec.Status = ExecutionStatus.Running;
        if (exec.StartTime is null) exec.StartTime = DateTime.UtcNow;
        await _executionRepo.UpdateAsync(exec);
        await _executionRepo.SaveChangesAsync();

        await tx.CommitAsync(ct);
    }

    [Obsolete("Use Hangfire worker (IEmailBatchProcessor) thay vì chạy tại chỗ.")]
    public Task ProcessAsync(int executionId, CancellationToken ct)
        => throw new NotSupportedException("Use IEmailBatchProcessor with Hangfire.");

    public async Task RetryFailedAsync(int executionId, IEnumerable<int>? detailIds, CancellationToken ct)
    {
        // Đặt các detail Failed (hoặc danh sách chỉ định) về Pending bằng ExecuteUpdateAsync
        if (detailIds is null)
        {
            await _dbContext.CampaignExecutionDetails
                .Where(d => d.CampaignExecutionId == executionId && d.Status == EmailStatus.Failed)
                .ExecuteUpdateAsync(s => s.SetProperty(d => d.Status, EmailStatus.Pending)
                                          .SetProperty(d => d.LastTriedAt, (DateTime?)null), ct);
        }
        else
        {
            var ids = detailIds.ToList();
            if (ids.Count > 0)
            {
                await _dbContext.CampaignExecutionDetails
                    .Where(d => d.CampaignExecutionId == executionId && ids.Contains(d.Id))
                    .ExecuteUpdateAsync(s => s.SetProperty(d => d.Status, EmailStatus.Pending)
                                              .SetProperty(d => d.LastTriedAt, (DateTime?)null), ct);
            }
        }

        // Enqueue lại theo ID-range dựa trên Pending hiện tại
        await EnqueuePendingByRangesAsync(executionId, DefaultBatchSize, ct);
    }

    public async Task<CampaignExecutionStatsResponse> GetStatsAsync(int executionId, CancellationToken ct)
    {
        var rows = await _dbContext.CampaignExecutionDetails
            .Where(d => d.CampaignExecutionId == executionId)
            .GroupBy(d => d.Status)
            .Select(g => new { Status = g.Key, Count = g.Count() })
            .ToListAsync(ct);

        int Get(EmailStatus s) => rows.FirstOrDefault(r => r.Status == s)?.Count ?? 0;
        var total = rows.Sum(r => r.Count);

        return new CampaignExecutionStatsResponse
        {
            Total = total,
            Success = Get(EmailStatus.Success),
            Failed = Get(EmailStatus.Failed),
            Pending = Get(EmailStatus.Pending),
            InProgress = Get(EmailStatus.Sending)
        };
    }

    public async Task<BaseResponse<TPaging<CampaignExecutionResponse>>> GetPagingAsync(CampaignExecutionFilter filter, CancellationToken ct)
    {
        var resp = new BaseResponse<TPaging<CampaignExecutionResponse>>();

        // Build predicate for repository
        Expression<Func<CampaignExecution, bool>>? predicate = null;

        if (filter.CampaignId.HasValue)
            predicate = e => e.CampaignId == filter.CampaignId.Value;

        if (filter.Status.HasValue)
        {
            var p = (Expression<Func<CampaignExecution, bool>>)(e => e.Status == filter.Status.Value);
            predicate = predicate == null ? p : AndAlso(predicate, p);
        }

        if (filter.FromUtc.HasValue)
        {
            var p = (Expression<Func<CampaignExecution, bool>>)(e => e.CreatedAt >= filter.FromUtc.Value);
            predicate = predicate == null ? p : AndAlso(predicate, p);
        }

        if (filter.ToUtc.HasValue)
        {
            var p = (Expression<Func<CampaignExecution, bool>>)(e => e.CreatedAt <= filter.ToUtc.Value);
            predicate = predicate == null ? p : AndAlso(predicate, p);
        }

        // Global search on ExecutedBy (can't translate easily into expression combiner with null check)
        if (!string.IsNullOrWhiteSpace(filter.GlobalSearch))
        {
            var s = filter.GlobalSearch.Trim();
            var p = (Expression<Func<CampaignExecution, bool>>)(e => e.ExecutedBy != null && e.ExecutedBy.Contains(s));
            predicate = predicate == null ? p : AndAlso(predicate, p);
        }

        // Normalize paging params used by repo (repo uses 1-based page index)
        // Treat PageIndex as 1-based for consistency with other services (controller may send 1 for first page)
        var pageIndex = filter.PageIndex;
        if (pageIndex <= 0) pageIndex = 1;
        var pageSize = filter.PageSize > 0 ? filter.PageSize : 20;

        // Repository expects page (1-based)
        var repoPage = pageIndex;

        // Use repository to get paged items and total count
        var items = await _executionRepo.GetPagedAsync(repoPage, pageSize, predicate);
        var total = predicate == null ? await _executionRepo.CountAsync() : await _executionRepo.CountAsync(predicate);

        var mapped = items.Select(e => _mapper.Map<CampaignExecutionResponse>(e)).ToList();

        // Fill stats per execution using DbContext (grouping on details)
        var execIds = items.Select(e => e.Id).ToList();
        var stats = new List<dynamic>();
        if (execIds.Count > 0)
        {
            var rows = await _dbContext.CampaignExecutionDetails
                .Where(d => execIds.Contains(d.CampaignExecutionId))
                .GroupBy(d => new { d.CampaignExecutionId, d.Status })
                .Select(g => new { g.Key.CampaignExecutionId, g.Key.Status, Count = g.Count() })
                .ToListAsync(ct);

            foreach (var m in mapped)
            {
                var groups = rows.Where(s => s.CampaignExecutionId == m.Id).ToList();
                m.Total = groups.Sum(g => g.Count);
                m.Success = groups.FirstOrDefault(g => g.Status == EmailStatus.Success)?.Count ?? 0;
                m.Failed = groups.FirstOrDefault(g => g.Status == EmailStatus.Failed)?.Count ?? 0;
                m.Pending = groups.FirstOrDefault(g => g.Status == EmailStatus.Pending)?.Count ?? 0;
                m.InProgress = groups.FirstOrDefault(g => g.Status == EmailStatus.Sending)?.Count ?? 0;
            }
        }

        resp.Success = true;
        resp.Data = new TPaging<CampaignExecutionResponse>
        {
            TotalRecords = total,
            Pages = (int)Math.Ceiling((double)total / pageSize),
            TotalRecordsPerPage = mapped.Count,
            PageIndex = pageIndex,
            PageSize = pageSize,
            Items = mapped
        };

        return resp;
    }

    public async Task UpdateExecutionStatusAsync(int executionId, ExecutionStatus status, DateTime? at = null)
    {
        var exec = await _executionRepo.GetByIdAsync(executionId);
        if (exec == null) throw new NotFoundException("Execution not found");

        exec.Status = status;

        if (status == ExecutionStatus.Running && exec.StartTime is null)
            exec.StartTime = at ?? DateTime.UtcNow;

        // Set EndTime for terminal statuses (Completed/Failed/Canceled). Do not treat Stopped as terminal so resume remains possible.
        if (status is ExecutionStatus.Completed or ExecutionStatus.Failed or ExecutionStatus.Canceled)
            exec.EndTime = at ?? DateTime.UtcNow;

        await _executionRepo.UpdateAsync(exec);
        await _executionRepo.SaveChangesAsync();
    }

    public async Task<BaseResponse<TPaging<CampaignExecutionDetailResponse>>> GetDetailsPagingAsync(int executionId, CampaignExecutionDetailFilter filter, CancellationToken ct)
    {
        var resp = new BaseResponse<TPaging<CampaignExecutionDetailResponse>>();

        // Normalize paging
        var pageIndex = filter.PageIndex;
        if (pageIndex <= 0) pageIndex = 1;
        var pageSize = filter.PageSize > 0 ? filter.PageSize : 20;

        // Build query filtered by executionId and optional filters
        var q = _dbContext.CampaignExecutionDetails.AsQueryable()
            .Where(d => d.CampaignExecutionId == executionId);

        if (filter.Status.HasValue)
            q = q.Where(d => d.Status == filter.Status.Value);

        if (!string.IsNullOrWhiteSpace(filter.Email))
        {
            var s = filter.Email.Trim();
            q = q.Where(d => d.Email != null && d.Email.Contains(s));
        }

        if (filter.FromUtc.HasValue)
            q = q.Where(d => d.CreatedAt >= filter.FromUtc.Value);

        if (filter.ToUtc.HasValue)
            q = q.Where(d => d.CreatedAt <= filter.ToUtc.Value);

        var total = await q.CountAsync(ct);

        var items = await q
            .OrderByDescending(d => d.CreatedAt)
            .Skip((pageIndex - 1) * pageSize)
            .Take(pageSize)
            .ToListAsync(ct);

        var mapped = items.Select(e => _mapper.Map<CampaignExecutionDetailResponse>(e)).ToList();

        resp.Success = true;
        resp.Data = new TPaging<CampaignExecutionDetailResponse>
        {
            TotalRecords = total,
            Pages = (int)Math.Ceiling((double)total / pageSize),
            TotalRecordsPerPage = mapped.Count,
            PageIndex = pageIndex,
            PageSize = pageSize,
            Items = mapped
        };

        return resp;
    }

    public async Task PauseAsync(int executionId, CancellationToken ct)
    {
        var exec = await _executionRepo.GetByIdAsync(executionId);
        if (exec == null) throw new NotFoundException("Execution not found");

        // Mark as stopped (pause)
        exec.Status = ExecutionStatus.Stopped;
        // Do not set EndTime here; keep execution resumable. EndTime is used when Completed/Failed/Canceled.
        await _executionRepo.UpdateAsync(exec);
        await _executionRepo.SaveChangesAsync();

        // Revert any in-flight Sending details back to Pending so they can be resumed later
        try
        {
            await _dbContext.CampaignExecutionDetails
                .Where(d => d.CampaignExecutionId == executionId && d.Status == EmailStatus.Sending)
                .ExecuteUpdateAsync(s => s.SetProperty(d => d.Status, EmailStatus.Pending), ct);
        }
        catch (Exception ex)
        {
            SharedSerilog.Error(ex, "Failed to revert Sending details to Pending for execution {ExecId}", executionId);
        }
    }

    public async Task ResumeAsync(int executionId, CancellationToken ct)
    {
        var exec = await _executionRepo.GetByIdAsync(executionId);
        if (exec == null) throw new NotFoundException("Execution not found");

        // If already completed/failed/canceled, no-op
        if (exec.Status == ExecutionStatus.Completed || exec.Status == ExecutionStatus.Failed || exec.Status == ExecutionStatus.Canceled)
            return;

        // Mark Running and set StartTime if missing
        exec.Status = ExecutionStatus.Running;
        if (exec.StartTime is null) exec.StartTime = DateTime.UtcNow;
        await _executionRepo.UpdateAsync(exec);
        await _executionRepo.SaveChangesAsync();

        // Enqueue batch jobs cho các Pending hiện tại theo ID-range
        await EnqueuePendingByRangesAsync(exec.Id, DefaultBatchSize, ct);
    }

    // ===================== Helpers =====================

    // Combine two expressions a AND b in a way EF Core can translate by replacing parameters from b
    private static Expression<Func<CampaignExecution, bool>> AndAlso(Expression<Func<CampaignExecution, bool>> a, Expression<Func<CampaignExecution, bool>> b)
    {
        var parameter = a.Parameters[0];
        var replacer = new ParameterReplaceVisitor(b.Parameters[0], parameter);
        var replacedBody = replacer.Visit(b.Body)!;
        var body = Expression.AndAlso(a.Body, replacedBody);
        return Expression.Lambda<Func<CampaignExecution, bool>>(body, parameter);
    }

    private class ParameterReplaceVisitor : ExpressionVisitor
    {
        private readonly ParameterExpression _from;
        private readonly ParameterExpression _to;

        public ParameterReplaceVisitor(ParameterExpression from, ParameterExpression to)
        {
            _from = from;
            _to = to;
        }

        protected override Expression VisitParameter(ParameterExpression node)
        {
            if (node == _from) return _to;
            return base.VisitParameter(node)!;
        }
    }

    private async Task EnqueuePendingByRangesAsync(int executionId, int batchSize, CancellationToken ct)
    {
        var pendingIds = await _dbContext.CampaignExecutionDetails
            .Where(d => d.CampaignExecutionId == executionId && d.Status == EmailStatus.Pending)
            .OrderBy(d => d.Id)
            .Select(d => d.Id)
            .ToListAsync(ct);

        if (pendingIds.Count == 0) return;

        SharedSerilog.Information("Re-enqueue jobs by ID-range for execution {ExecutionId} (pending {Total})",
            executionId, pendingIds.Count);

        await EnqueueRangesAsync(executionId, pendingIds, batchSize, ct);
    }

    private Task EnqueueRangesAsync(int executionId, List<int> ids, int batchSize, CancellationToken ct)
    {
        for (int i = 0; i < ids.Count; i += batchSize)
        {
            var fromId = ids[i];
            var toId = ids[Math.Min(i + batchSize - 1, ids.Count - 1)];
            var jobId = _backgroundJobClient.Enqueue<IEmailBatchProcessor>(
                svc => svc.ProcessExecutionRangeAsync(executionId, fromId, toId, CancellationToken.None));
            SharedSerilog.Debug("Enqueued job {JobId} for execution {ExecutionId} [{FromId}..{ToId}]",
                jobId, executionId, fromId, toId);
        }
        return Task.CompletedTask;
    }
}
