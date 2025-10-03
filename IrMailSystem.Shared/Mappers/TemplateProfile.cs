using AutoMapper;
using IrMailSystem.Shared.Entities.Templates;
using IrMailSystem.Shared.Entities.Systems;
using IrMailSystem.Shared.Models.Templates;
using IrMailSystem.Shared.Models.FileAttachments;

namespace IrMailSystem.Shared.Mappers
{
    public class TemplateProfile : Profile
    {
        public TemplateProfile()
        {
            // Template mappings
            CreateMap<Template, TemplateModel>()
                .ForMember(dest => dest.ActorId, opt => opt.Ignore())
                .ForMember(dest => dest.ActorRole, opt => opt.Ignore())
                .ForMember(dest => dest.TemplateGroupName, opt => opt.MapFrom(src => src.TemplateGroup != null ? src.TemplateGroup.TemplateGroupName : null))
                .ForMember(dest => dest.HtmlContent, opt => opt.MapFrom(src => src.MailContent != null ? src.MailContent.HtmlContent : null))
                .ForMember(dest => dest.JsonContent, opt => opt.MapFrom(src => src.MailContent != null ? src.MailContent.JsonContent : null))
                .ForMember(dest => dest.CreatedByName, opt => opt.Ignore())
                .ForMember(dest => dest.UpdatedByName, opt => opt.Ignore());

            CreateMap<TemplateModel, Template>()
                .ForMember(dest => dest.TemplateCode, opt => opt.Ignore()) // Computed property
                .ForMember(dest => dest.MailContent, opt => opt.Ignore())
                .ForMember(dest => dest.TemplateGroup, opt => opt.Ignore())
                .ForMember(dest => dest.Id, opt => opt.MapFrom(src => src.Id ?? 0));

            // TemplateGroup mappings
            CreateMap<TemplateGroup, TemplateGroupModel>()
                .ForMember(dest => dest.ActorId, opt => opt.Ignore())
                .ForMember(dest => dest.ActorRole, opt => opt.Ignore());

            CreateMap<TemplateGroupModel, TemplateGroup>()
                .ForMember(dest => dest.Templates, opt => opt.Ignore())
                .ForMember(dest => dest.Id, opt => opt.MapFrom(src => src.Id ?? 0));

            // Layout mappings
            CreateMap<Layout, LayoutModel>()
                .ForMember(dest => dest.ActorId, opt => opt.Ignore())
                .ForMember(dest => dest.ActorRole, opt => opt.Ignore());

            CreateMap<LayoutModel, Layout>()
                .ForMember(dest => dest.Id, opt => opt.MapFrom(src => src.Id ?? 0));

            // FileAttachment mappings (từ Systems namespace)
            CreateMap<FileAttachment, FileAttachmentModel>()
                .ForMember(dest => dest.ActorId, opt => opt.Ignore())
                .ForMember(dest => dest.ActorRole, opt => opt.Ignore());

            CreateMap<FileAttachmentModel, FileAttachment>()
                .ForMember(dest => dest.Id, opt => opt.MapFrom(src => src.Id ?? 0));
        }
    }
}