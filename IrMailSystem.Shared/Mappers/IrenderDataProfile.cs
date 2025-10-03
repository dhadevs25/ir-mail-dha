using AutoMapper;
using IrMailSystem.Shared.Entities.IrenderData;
using IrMailSystem.Shared.Models.IrenderData;

namespace IrMailSystem.Shared.Mappers
{
    public class IrenderDataProfile : Profile
    {
        public IrenderDataProfile()
        {
            // IrenderUser mappings
            CreateMap<IrenderUser, IrenderUserModel>();
            CreateMap<IrenderUserModel, IrenderUser>();

            // UserTagClassify mappings
            CreateMap<UserTagClassify, UserTagClassifyModel>()
                .ForMember(dest => dest.TagName, opt => opt.MapFrom(src => src.ClassifyName ?? ""))
                .ForMember(dest => dest.IsActive, opt => opt.MapFrom(src => !src.Deleted.GetValueOrDefault(false)));

            CreateMap<UserTagClassifyModel, UserTagClassify>()
                .ForMember(dest => dest.ClassifyName, opt => opt.MapFrom(src => src.TagName))
                .ForMember(dest => dest.Deleted, opt => opt.MapFrom(src => !src.IsActive));

            // UserClassifyRel mappings
            CreateMap<UserClassifyRel, UserClassifyRelModel>()
                .ForMember(dest => dest.ClassifyName, opt => opt.Ignore());

            CreateMap<UserClassifyRelModel, UserClassifyRel>();
        }
    }
}