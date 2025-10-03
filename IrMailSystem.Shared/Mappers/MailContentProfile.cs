using AutoMapper;
using IrMailSystem.Shared.Entities.MailContents;
using IrMailSystem.Shared.Models.MailContents;

namespace IrMailSystem.Shared.Mappers
{
    public class MailContentProfile : Profile
    {
        public MailContentProfile()
        {
            // MailContent mappings
            CreateMap<MailContent, MailContentModel>()
                .ForMember(dest => dest.ActorId, opt => opt.Ignore())
                .ForMember(dest => dest.ActorRole, opt => opt.Ignore())
                .ForMember(dest => dest.TemplateName, opt => opt.MapFrom(src => src.Template != null ? src.Template.TemplateName : null))
                .ForMember(dest => dest.LayoutName, opt => opt.MapFrom(src => src.Layout != null ? src.Layout.LayoutName : null))
                // MailContent is now reusable across campaigns; CampaignName cannot be derived from MailContent alone
                .ForMember(dest => dest.CampaignName, opt => opt.Ignore())
                .ForMember(dest => dest.Images, opt => opt.MapFrom(src => src.MailContentImages.Where(img => !img.IsDeleted)));

            CreateMap<MailContentModel, MailContent>()
                .ForMember(dest => dest.MailContentImages, opt => opt.Ignore())
                .ForMember(dest => dest.Template, opt => opt.Ignore())
                .ForMember(dest => dest.Layout, opt => opt.Ignore())
                .ForMember(dest => dest.Id, opt => opt.MapFrom(src => src.Id ?? 0));

            CreateMap<MailContentCreateModel, MailContent>()
                .ForMember(dest => dest.Id, opt => opt.Ignore())
                .ForMember(dest => dest.MailContentImages, opt => opt.Ignore())
                .ForMember(dest => dest.Template, opt => opt.Ignore())
                .ForMember(dest => dest.Layout, opt => opt.Ignore())
                .ForMember(dest => dest.IsDeleted, opt => opt.MapFrom(src => false))
                .ForMember(dest => dest.CreatedAt, opt => opt.MapFrom(src => DateTime.UtcNow))
                .ForMember(dest => dest.CreatedBy, opt => opt.MapFrom(src => src.ActorId))
                .ForMember(dest => dest.UpdatedAt, opt => opt.Ignore())
                .ForMember(dest => dest.UpdatedBy, opt => opt.Ignore())
                .ForMember(dest => dest.DeletedAt, opt => opt.Ignore())
                .ForMember(dest => dest.DeletedBy, opt => opt.Ignore());

            CreateMap<MailContentUpdateModel, MailContent>()
                .ForMember(dest => dest.MailContentImages, opt => opt.Ignore())
                .ForMember(dest => dest.Template, opt => opt.Ignore())
                .ForMember(dest => dest.Layout, opt => opt.Ignore())
                .ForMember(dest => dest.IsDeleted, opt => opt.Ignore())
                .ForMember(dest => dest.CreatedAt, opt => opt.Ignore())
                .ForMember(dest => dest.CreatedBy, opt => opt.Ignore())
                .ForMember(dest => dest.UpdatedAt, opt => opt.MapFrom(src => DateTime.UtcNow))
                .ForMember(dest => dest.UpdatedBy, opt => opt.MapFrom(src => src.ActorId))
                .ForMember(dest => dest.DeletedAt, opt => opt.Ignore())
                .ForMember(dest => dest.DeletedBy, opt => opt.Ignore());

            // MailContentImage mappings
            CreateMap<MailContentImage, MailContentImageModel>()
                .ForMember(dest => dest.ActorId, opt => opt.Ignore())
                .ForMember(dest => dest.ActorRole, opt => opt.Ignore())
                .ForMember(dest => dest.FileName, opt => opt.MapFrom(src => src.FileAttachment != null ? src.FileAttachment.FileOriginalName : null))
                .ForMember(dest => dest.FileUrl, opt => opt.MapFrom(src => src.FileAttachment != null ? src.FileAttachment.FilePath : null))
                .ForMember(dest => dest.FileType, opt => opt.MapFrom(src => src.FileAttachment != null ? src.FileAttachment.MineType : null))
                .ForMember(dest => dest.FileSize, opt => opt.MapFrom(src => src.FileAttachment != null ? (long?)src.FileAttachment.FileSize : null));

            // Response mappings
            CreateMap<MailContent, MailContentResponse>()
                .ForMember(dest => dest.TemplateName, opt => opt.MapFrom(src => src.Template != null ? src.Template.TemplateName : null))
                .ForMember(dest => dest.LayoutName, opt => opt.MapFrom(src => src.Layout != null ? src.Layout.LayoutName : null))
                // CampaignName cannot be resolved from MailContent alone when reused
                .ForMember(dest => dest.CampaignName, opt => opt.Ignore())
                .ForMember(dest => dest.Images, opt => opt.MapFrom(src => src.MailContentImages.Where(img => !img.IsDeleted)));
        }
    }
}