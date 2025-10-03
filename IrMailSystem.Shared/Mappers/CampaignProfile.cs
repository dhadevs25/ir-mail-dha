using AutoMapper;
using IrMailSystem.Shared.Entities.Campaigns;
using IrMailSystem.Shared.Models.Campaigns;
using IrMailSystem.Shared.Constants.Enum;
using System;

namespace IrMailSystem.Shared.Mappers
{
    public class CampaignProfile : Profile
    {
        public CampaignProfile()
        {
            // =========================
            // CAMPAIGN -> RESPONSES
            // =========================
            CreateMap<Campaign, CampaignResponse>()
                .ForMember(d => d.Id, m => m.MapFrom(s => s.Id))
                .ForMember(d => d.CampaignCode, m => m.MapFrom(s => s.CampaignCode))
                .ForMember(d => d.CampaignName, m => m.MapFrom(s => s.CampaignName))
                .ForMember(d => d.CampaignCategoryId, m => m.MapFrom(s => s.CampaignCategoryId))
                .ForMember(d => d.ContentId, m => m.MapFrom(s => s.ContentId))
                .ForMember(d => d.ToConfigId, m => m.MapFrom(s => s.ToConfigId))
                .ForMember(d => d.CcConfigId, m => m.MapFrom(s => s.CcConfigId))
                .ForMember(d => d.BccConfigId, m => m.MapFrom(s => s.BccConfigId))
                .ForMember(d => d.EmailSubject, m => m.MapFrom(s => s.EmailSubject ?? string.Empty))
                .ForMember(d => d.IsScheduled, m => m.MapFrom(s => s.IsScheduled))
                // ScheduledTimeUtc: giả định DB đang lưu UTC trong ScheduledTime
                .ForMember(d => d.ScheduledTimeUtc, m => m.MapFrom(s => s.ScheduledTime))
                // TimeZone: use TimeZoneIana directly
                .ForMember(d => d.TimeZoneIana, m => m.MapFrom(s => s.TimeZoneIana))
                // Summary nhanh
                .ForMember(d => d.AttachmentsCount, m => m.MapFrom(s => s.CampaignAttachments != null ? s.CampaignAttachments.Count : 0))
                .ForMember(d => d.LastExecutionAtUtc, m => m.MapFrom(s => s.CampaignExecutions != null ? GetLastExecutionTime(s) : null))
                .ForMember(d => d.LastExecutionStatus, m => m.MapFrom(s => s.CampaignExecutions != null ? GetLastExecutionStatus(s) : (ExecutionStatus?)null))
                // BaseRes
                .ForMember(d => d.CreatedAt, m => m.Ignore())
                .ForMember(d => d.CreatedBy, m => m.Ignore())
                .ForMember(d => d.CreatedByEmail, m => m.Ignore())
                .ForMember(d => d.UpdatedAt, m => m.Ignore())
                .ForMember(d => d.UpdatedBy, m => m.Ignore())
                .ForMember(d => d.UpdatedByEmail, m => m.Ignore())
                .ForMember(d => d.DeletedAt, m => m.Ignore())
                .ForMember(d => d.DeletedBy, m => m.Ignore())
                .ForMember(d => d.DeletedByEmail, m => m.Ignore());

            // =========================
            // CAMPAIGN CREATE/UPDATE -> ENTITY
            // =========================
            CreateMap<CampaignCreateRequest, Campaign>()
                .ForMember(d => d.Id, m => m.Ignore())
                .ForMember(d => d.CampaignCode, m => m.Ignore()) // computed
                .ForMember(d => d.CampaignName, m => m.MapFrom(s => s.CampaignName))
                .ForMember(d => d.CampaignCategoryId, m => m.MapFrom(s => s.CampaignCategoryId))
                .ForMember(d => d.ContentId, m => m.MapFrom(s => s.ContentId))
                .ForMember(d => d.ToConfigId, m => m.MapFrom(s => s.ToConfigId))
                .ForMember(d => d.CcConfigId, m => m.MapFrom(s => s.CcConfigId))
                .ForMember(d => d.BccConfigId, m => m.MapFrom(s => s.BccConfigId))
                .ForMember(d => d.EmailSubject, m => m.MapFrom(s => s.EmailSubject ?? string.Empty))
                .ForMember(d => d.IsScheduled, m => m.MapFrom(s => s.IsScheduled))
                .ForMember(d => d.ScheduledTime, m => m.MapFrom(s => s.ScheduledTimeUtc)) // lưu UTC
                .ForMember(d => d.TimeZoneIana, m => m.MapFrom(s => s.TimeZoneIana))
                // nav props
                .ForMember(d => d.CampaignCategory, m => m.Ignore())
                .ForMember(d => d.MailContent, m => m.Ignore())
                .ForMember(d => d.ToConfig, m => m.Ignore())
                .ForMember(d => d.CcConfig, m => m.Ignore())
                .ForMember(d => d.BccConfig, m => m.Ignore())
                .ForMember(d => d.CampaignAttachments, m => m.Ignore())
                .ForMember(d => d.CampaignExecutions, m => m.Ignore());

            CreateMap<CampaignUpdateRequest, Campaign>()
                .ForMember(d => d.Id, m => m.MapFrom(s => s.Id))
                .ForMember(d => d.CampaignCode, m => m.Ignore()) // computed
                .ForMember(d => d.CampaignName, m => m.MapFrom(s => s.CampaignName))
                .ForMember(d => d.CampaignCategoryId, m => m.MapFrom(s => s.CampaignCategoryId))
                .ForMember(d => d.ContentId, m => m.MapFrom(s => s.ContentId))
                .ForMember(d => d.ToConfigId, m => m.MapFrom(s => s.ToConfigId))
                .ForMember(d => d.CcConfigId, m => m.MapFrom(s => s.CcConfigId))
                .ForMember(d => d.BccConfigId, m => m.MapFrom(s => s.BccConfigId))
                .ForMember(d => d.EmailSubject, m => m.MapFrom(s => s.EmailSubject ?? string.Empty))
                .ForMember(d => d.IsScheduled, m => m.MapFrom(s => s.IsScheduled))
                .ForMember(d => d.ScheduledTime, m => m.MapFrom(s => s.ScheduledTimeUtc))
                .ForMember(d => d.ScheduledJobId, m => m.MapFrom(s => s.ScheduledJobId))
                .ForMember(d => d.TimeZoneIana, m => m.MapFrom(s => s.TimeZoneIana))
                .ForMember(d => d.CampaignCategory, m => m.Ignore())
                .ForMember(d => d.MailContent, m => m.Ignore())
                .ForMember(d => d.ToConfig, m => m.Ignore())
                .ForMember(d => d.CcConfig, m => m.Ignore())
                .ForMember(d => d.BccConfig, m => m.Ignore())
                .ForMember(d => d.CampaignAttachments, m => m.Ignore())
                .ForMember(d => d.CampaignExecutions, m => m.Ignore());

            // =========================
            // CATEGORY
            // =========================
            CreateMap<CampaignCategory, CampaignCategoryResponse>()
                .ForMember(d => d.Id, m => m.MapFrom(s => s.Id))
                .ForMember(d => d.CategoryCode, m => m.MapFrom(s => s.CategoryCode))
                .ForMember(d => d.CategoryName, m => m.MapFrom(s => s.CategoryName))
                .ForMember(d => d.CategoryDescription, m => m.MapFrom(s => s.CategoryDescription))
                // BaseRes
                .ForMember(d => d.CreatedAt, m => m.Ignore())
                .ForMember(d => d.CreatedBy, m => m.Ignore())
                .ForMember(d => d.CreatedByEmail, m => m.Ignore())
                .ForMember(d => d.UpdatedAt, m => m.Ignore())
                .ForMember(d => d.UpdatedBy, m => m.Ignore())
                .ForMember(d => d.UpdatedByEmail, m => m.Ignore())
                .ForMember(d => d.DeletedAt, m => m.Ignore())
                .ForMember(d => d.DeletedBy, m => m.Ignore())
                .ForMember(d => d.DeletedByEmail, m => m.Ignore());

            CreateMap<CampaignCategoryCreateRequest, CampaignCategory>()
                .ForMember(d => d.Id, m => m.Ignore())
                .ForMember(d => d.CategoryCode, m => m.Ignore()) // computed
                .ForMember(d => d.Campaigns, m => m.Ignore());

            CreateMap<CampaignCategoryUpdateRequest, CampaignCategory>()
                .ForMember(d => d.Id, m => m.MapFrom(s => s.Id))
                .ForMember(d => d.CategoryCode, m => m.Ignore())
                .ForMember(d => d.Campaigns, m => m.Ignore());

            // =========================
            // ATTACHMENT
            // =========================
            CreateMap<CampaignAttachment, CampaignAttachmentResponse>()
                .ForMember(d => d.Id, m => m.MapFrom(s => s.Id))
                .ForMember(d => d.CampaignId, m => m.MapFrom(s => s.CampaignId))
                .ForMember(d => d.FileId, m => m.MapFrom(s => s.FileId))
                .ForMember(d => d.FileName, m => m.Ignore()) // điền ở service từ FileAttachment nếu cần
                .ForMember(d => d.FileSize, m => m.Ignore())
                .ForMember(d => d.MimeType, m => m.Ignore())
                // BaseRes
                .ForMember(d => d.CreatedAt, m => m.Ignore())
                .ForMember(d => d.CreatedBy, m => m.Ignore())
                .ForMember(d => d.CreatedByEmail, m => m.Ignore())
                .ForMember(d => d.UpdatedAt, m => m.Ignore())
                .ForMember(d => d.UpdatedBy, m => m.Ignore())
                .ForMember(d => d.UpdatedByEmail, m => m.Ignore())
                .ForMember(d => d.DeletedAt, m => m.Ignore())
                .ForMember(d => d.DeletedBy, m => m.Ignore())
                .ForMember(d => d.DeletedByEmail, m => m.Ignore());

            CreateMap<CampaignAttachmentCreateRequest, CampaignAttachment>()
                .ForMember(d => d.Id, m => m.Ignore())
                .ForMember(d => d.Campaign, m => m.Ignore())
                .ForMember(d => d.FileAttachment, m => m.Ignore());

            // =========================
            // EXECUTION
            // =========================
            CreateMap<CampaignExecution, CampaignExecutionResponse>()
                .ForMember(d => d.Id, m => m.MapFrom(s => s.Id))
                .ForMember(d => d.CampaignId, m => m.MapFrom(s => s.CampaignId))
                .ForMember(d => d.ExecutionMode, m => m.MapFrom(s => s.ExecutionMode)) // string trong entity
                .ForMember(d => d.ExecutedBy, m => m.MapFrom(s => s.ExecutedBy))
                .ForMember(d => d.StartTimeUtc, m => m.MapFrom(s => s.StartTime))
                .ForMember(d => d.EndTimeUtc, m => m.MapFrom(s => s.EndTime))
                .ForMember(d => d.Status, m => m.MapFrom(s => s.Status))
                // Stats sẽ fill ở service (đếm từ details)
                .ForMember(d => d.Total, m => m.Ignore())
                .ForMember(d => d.Success, m => m.Ignore())
                .ForMember(d => d.Failed, m => m.Ignore())
                .ForMember(d => d.Pending, m => m.Ignore())
                .ForMember(d => d.InProgress, m => m.Ignore())
                // BaseRes
                .ForMember(d => d.CreatedAt, m => m.Ignore())
                .ForMember(d => d.CreatedBy, m => m.Ignore())
                .ForMember(d => d.CreatedByEmail, m => m.Ignore())
                .ForMember(d => d.UpdatedAt, m => m.Ignore())
                .ForMember(d => d.UpdatedBy, m => m.Ignore())
                .ForMember(d => d.UpdatedByEmail, m => m.Ignore())
                .ForMember(d => d.DeletedAt, m => m.Ignore())
                .ForMember(d => d.DeletedBy, m => m.Ignore())
                .ForMember(d => d.DeletedByEmail, m => m.Ignore());

            // Nếu bạn có DTO create/update cho Execution, map tương tự:
            // CreateMap<CampaignExecuteRequest, CampaignExecution>() ... (tuỳ design)

            // =========================
            // EXECUTION DETAIL
            // =========================
            CreateMap<CampaignExecutionDetail, CampaignExecutionDetailResponse>()
                .ForMember(d => d.Id, m => m.MapFrom(s => s.Id))
                .ForMember(d => d.CampaignExecutionId, m => m.MapFrom(s => s.CampaignExecutionId))
                .ForMember(d => d.Email, m => m.MapFrom(s => s.Email))
                .ForMember(d => d.Status, m => m.MapFrom(s => s.Status))
                .ForMember(d => d.RetryCount, m => m.MapFrom(s => s.RetryCount))
                .ForMember(d => d.LastTriedAtUtc, m => m.MapFrom(s => s.LastTriedAt))
                // Thống nhất ClientId: nếu entity là int?, có thể ToString()
                .ForMember(d => d.ClientId, m => m.MapFrom(s => s.ClientId.HasValue ? s.ClientId.Value.ToString() : null))
                // Các field mở rộng (nếu bạn đã thêm) – nếu chưa có thì vẫn Ignore an toàn
                .ForMember(d => d.ErrorReason, m => m.MapFrom(s => GetProp<string>(s, "ErrorReason")))
                .ForMember(d => d.ProviderMessageId, m => m.MapFrom(s => GetProp<string>(s, "ProviderMessageId")))
                // BaseRes
                .ForMember(d => d.CreatedAt, m => m.Ignore())
                .ForMember(d => d.CreatedBy, m => m.Ignore())
                .ForMember(d => d.CreatedByEmail, m => m.Ignore())
                .ForMember(d => d.UpdatedAt, m => m.Ignore())
                .ForMember(d => d.UpdatedBy, m => m.Ignore())
                .ForMember(d => d.UpdatedByEmail, m => m.Ignore())
                .ForMember(d => d.DeletedAt, m => m.Ignore())
                .ForMember(d => d.DeletedBy, m => m.Ignore())
                .ForMember(d => d.DeletedByEmail, m => m.Ignore());

            // =========================
            // SEND RETRY
            // =========================
            CreateMap<CampaignSendRetry, CampaignSendRetryResponse>()
                .ForMember(d => d.Id, m => m.MapFrom(s => s.Id))
                .ForMember(d => d.ExecutionDetailId, m => m.MapFrom(s => s.ExecutionDetailId))
                .ForMember(d => d.SmtpConfigId, m => m.MapFrom(s => s.SmtpConfigId))
                .ForMember(d => d.AttemptNumber, m => m.MapFrom(s => s.AttemptNumber))
                .ForMember(d => d.TriedAtUtc, m => m.MapFrom(s => s.TriedAt))
                .ForMember(d => d.Status, m => m.MapFrom(s => s.Status))
                .ForMember(d => d.Reason, m => m.MapFrom(s => s.Reason))
                // BaseRes
                .ForMember(d => d.CreatedAt, m => m.Ignore())
                .ForMember(d => d.CreatedBy, m => m.Ignore())
                .ForMember(d => d.CreatedByEmail, m => m.Ignore())
                .ForMember(d => d.UpdatedAt, m => m.Ignore())
                .ForMember(d => d.UpdatedBy, m => m.Ignore())
                .ForMember(d => d.UpdatedByEmail, m => m.Ignore())
                .ForMember(d => d.DeletedAt, m => m.Ignore())
                .ForMember(d => d.DeletedBy, m => m.Ignore())
                .ForMember(d => d.DeletedByEmail, m => m.Ignore());

            CreateMap<CampaignSendRetryCreateRequest, CampaignSendRetry>()
                .ForMember(d => d.Id, m => m.Ignore())
                .ForMember(d => d.ExecutionDetail, m => m.Ignore())
                .ForMember(d => d.SmtpConfig, m => m.Ignore())
                .ForMember(d => d.TriedAt, m => m.MapFrom(s => s.TriedAtUtc));
        }

        // ===== Helpers (tránh crash nếu entity chưa có field mới) =====
        private static TProp? GetProp<TProp>(object obj, string propName)
        {
            var p = obj.GetType().GetProperty(propName);
            if (p == null) return default;
            var v = p.GetValue(obj);
            return v is TProp cast ? cast : default;
        }

        private static void SetPropIfExists(object obj, string propName, object? value)
        {
            var p = obj.GetType().GetProperty(propName);
            if (p != null && p.CanWrite) p.SetValue(obj, value);
        }

        private static DateTime? GetLastExecutionTime(Campaign c)
        {
            if (c.CampaignExecutions == null || c.CampaignExecutions.Count == 0) return null;
            DateTime? last = null;
            foreach (var e in c.CampaignExecutions)
            {
                var t = e.EndTime ?? e.StartTime;
                if (t.HasValue && (!last.HasValue || t > last)) last = t;
            }
            return last;
        }

        private static ExecutionStatus? GetLastExecutionStatus(Campaign c)
        {
            if (c.CampaignExecutions == null || c.CampaignExecutions.Count == 0) return null;
            // Lấy execution mới nhất theo EndTime/StartTime
            CampaignExecution? latest = null;
            DateTime? latestTs = null;
            foreach (var e in c.CampaignExecutions)
            {
                var t = e.EndTime ?? e.StartTime;
                if (t.HasValue && (!latestTs.HasValue || t > latestTs))
                {
                    latest = e; latestTs = t;
                }
            }
            if (latest == null) return null;
            return latest.Status;
        }
    }
}
