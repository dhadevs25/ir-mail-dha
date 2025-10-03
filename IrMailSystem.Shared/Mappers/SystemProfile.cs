using AutoMapper;
using IrMailSystem.Shared.Entities.Systems;
using IrMailSystem.Shared.Models.Systems;

namespace IrMailSystem.Shared.Mappers
{
    public class SystemProfile : Profile
    {
        public SystemProfile()
        {
            // SmtpConfig mappings
            CreateMap<SmtpConfig, SmtpConfigModel>()
                .ForMember(dest => dest.ActorId, opt => opt.Ignore())
                .ForMember(dest => dest.ActorRole, opt => opt.Ignore())
                .ForMember(dest => dest.CreatedByName, opt => opt.Ignore())
                .ForMember(dest => dest.UpdatedByName, opt => opt.Ignore());

            CreateMap<SmtpConfigModel, SmtpConfig>()
                .ForMember(dest => dest.ConfigCode, opt => opt.Ignore()) // Computed property if exists
                .ForMember(dest => dest.Id, opt => opt.MapFrom(src => src.Id ?? 0));

            CreateMap<SmtpConfig, SmtpConfigResponse>()
                .ForMember(dest => dest.Id, opt => opt.MapFrom(src => src.Id));

            // Variable mappings
            CreateMap<Variable, VariableModel>()
                .ForMember(dest => dest.ActorId, opt => opt.Ignore())
                .ForMember(dest => dest.ActorRole, opt => opt.Ignore());

            CreateMap<VariableModel, Variable>()
                .ForMember(dest => dest.Id, opt => opt.MapFrom(src => src.Id ?? 0));

            // FileAttachment mappings
            CreateMap<FileAttachment, FileAttachmentModel>()
                .ForMember(dest => dest.ActorId, opt => opt.Ignore())
                .ForMember(dest => dest.ActorRole, opt => opt.Ignore())
                .ForMember(dest => dest.CreatedByName, opt => opt.Ignore())
                .ForMember(dest => dest.FileSizeFormatted, opt => opt.Ignore());

            CreateMap<FileAttachmentModel, FileAttachment>()
                .ForMember(dest => dest.Id, opt => opt.MapFrom(src => src.Id ?? 0));
        }
    }
}