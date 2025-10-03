using AutoMapper;
using IrMailSystem.Shared.Entities.Users;
using IrMailSystem.Shared.Models.Users;

namespace IrMailSystem.Shared.Mappers
{
    public class UserProfile : Profile
    {
        public UserProfile()
        {
            // User mappings
            CreateMap<User, UserModel>()
                .ForMember(dest => dest.ActorId, opt => opt.Ignore())
                .ForMember(dest => dest.ActorRole, opt => opt.Ignore())
                .ForMember(dest => dest.RoleName, opt => opt.MapFrom(src => src.Role != null ? src.Role.RoleName : null))
                .ForMember(dest => dest.RoleCode, opt => opt.MapFrom(src => src.Role != null ? src.Role.RoleCode : null))
                .ForMember(dest => dest.CreatedByName, opt => opt.Ignore())
                .ForMember(dest => dest.UpdatedByName, opt => opt.Ignore());

            CreateMap<UserModel, User>()
                .ForMember(dest => dest.Role, opt => opt.Ignore())
                .ForMember(dest => dest.Id, opt => opt.MapFrom(src => src.Id ?? 0))
                .ForMember(dest => dest.IsDeleted, opt => opt.Ignore())
                .ForMember(dest => dest.DeletedBy, opt => opt.Ignore())
                .ForMember(dest => dest.DeletedAt, opt => opt.Ignore());

            // User mappings
            CreateMap<User, UserResponse>()
                .ForMember(dest => dest.RoleName, opt => opt.MapFrom(src => src.Role != null ? src.Role.RoleName : null))
                .ForMember(dest => dest.RoleCode, opt => opt.MapFrom(src => src.Role != null ? src.Role.RoleCode : null));

            CreateMap<UserCreateModel, User>()
                .ForMember(dest => dest.Id, opt => opt.Ignore())
                .ForMember(dest => dest.Role, opt => opt.Ignore())
                .ForMember(dest => dest.Avatar, opt => opt.Ignore())
                .ForMember(dest => dest.LoginLastedAt, opt => opt.Ignore())
                .ForMember(dest => dest.BlockLoginAt, opt => opt.Ignore())
                .ForMember(dest => dest.CountLoginTracking, opt => opt.MapFrom(src => 0))
                .ForMember(dest => dest.ActiveLastedAt, opt => opt.Ignore())
                .ForMember(dest => dest.RequestChangePassword, opt => opt.MapFrom(src => false))
                .ForMember(dest => dest.IsDeleted, opt => opt.MapFrom(src => false))
                .ForMember(dest => dest.CreatedAt, opt => opt.MapFrom(src => DateTime.UtcNow))
                .ForMember(dest => dest.CreatedBy, opt => opt.MapFrom(src => src.ActorId))
                .ForMember(dest => dest.UpdatedAt, opt => opt.Ignore())
                .ForMember(dest => dest.UpdatedBy, opt => opt.Ignore())
                .ForMember(dest => dest.DeletedAt, opt => opt.Ignore())
                .ForMember(dest => dest.DeletedBy, opt => opt.Ignore());

            CreateMap<UserUpdateModel, User>()
                .ForMember(dest => dest.Role, opt => opt.Ignore())
                .ForMember(dest => dest.Avatar, opt => opt.Ignore())
                .ForMember(dest => dest.Password, opt => opt.Ignore()) // Don't update password through this model
                .ForMember(dest => dest.LoginLastedAt, opt => opt.Ignore())
                .ForMember(dest => dest.BlockLoginAt, opt => opt.Ignore())
                .ForMember(dest => dest.CountLoginTracking, opt => opt.Ignore())
                .ForMember(dest => dest.ActiveLastedAt, opt => opt.Ignore())
                .ForMember(dest => dest.RequestChangePassword, opt => opt.Ignore())
                .ForMember(dest => dest.IsDeleted, opt => opt.Ignore())
                .ForMember(dest => dest.CreatedAt, opt => opt.Ignore())
                .ForMember(dest => dest.CreatedBy, opt => opt.Ignore())
                .ForMember(dest => dest.UpdatedAt, opt => opt.MapFrom(src => DateTime.UtcNow))
                .ForMember(dest => dest.UpdatedBy, opt => opt.MapFrom(src => src.ActorId))
                .ForMember(dest => dest.DeletedAt, opt => opt.Ignore())
                .ForMember(dest => dest.DeletedBy, opt => opt.Ignore());

            // Role mappings
            CreateMap<Role, RoleModel>()
                .ForMember(dest => dest.ActorId, opt => opt.Ignore())
                .ForMember(dest => dest.ActorRole, opt => opt.Ignore())
                .ForMember(dest => dest.UserCount, opt => opt.MapFrom(src => src.Users.Count));

            CreateMap<RoleModel, Role>()
                .ForMember(dest => dest.Users, opt => opt.Ignore())
                .ForMember(dest => dest.Id, opt => opt.MapFrom(src => src.Id ?? 0))
                .ForMember(dest => dest.IsDeleted, opt => opt.MapFrom(src => false))
                .ForMember(dest => dest.CreatedAt, opt => opt.MapFrom(src => DateTime.UtcNow))
                .ForMember(dest => dest.CreatedBy, opt => opt.MapFrom(src => src.ActorId))
                .ForMember(dest => dest.UpdatedAt, opt => opt.Ignore())
                .ForMember(dest => dest.UpdatedBy, opt => opt.Ignore())
                .ForMember(dest => dest.DeletedAt, opt => opt.Ignore())
                .ForMember(dest => dest.DeletedBy, opt => opt.Ignore());
        }
    }
}