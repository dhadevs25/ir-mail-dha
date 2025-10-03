using AutoMapper;
using IrMailSystem.Shared.Entities.RecipientConfigs;
using IrMailSystem.Shared.Models.RecipientConfigs;

namespace IrMailSystem.Shared.Mappers
{
    /// <summary>
    /// AutoMapper Profile cho RecipientConfig và các related entities
    /// </summary>
    public class RecipientConfigMapperProfile : Profile
    {
        public RecipientConfigMapperProfile()
        {
            ConfigureRecipientConfigMappings();
            ConfigureImportedClientMappings();
            ConfigureClientConfigMappings();
            ConfigureClientGroupConfigMappings();
        }

        private void ConfigureRecipientConfigMappings()
        {
            // Entity to Response Model
            CreateMap<RecipientConfig, RecipientConfigResponseModel>()
                .ForMember(dest => dest.ClientConfigCount, opt => opt.MapFrom(src => src.ClientConfigs.Count))
                .ForMember(dest => dest.ClientGroupConfigCount, opt => opt.MapFrom(src => src.ClientGroupConfigs.Count))
                .ForMember(dest => dest.ImportedClientCount, opt => opt.MapFrom(src => src.ImportedClients.Count))
                .ForMember(dest => dest.TotalClientCount, opt => opt.MapFrom(src =>
                    src.ClientConfigs.Count + src.ClientGroupConfigs.Count + src.ImportedClients.Count));

            // Entity to Detail Response Model
            CreateMap<RecipientConfig, RecipientConfigDetailResponseModel>()
                .IncludeBase<RecipientConfig, RecipientConfigResponseModel>()
                .ForMember(dest => dest.ClientConfigs, opt => opt.MapFrom(src => src.ClientConfigs))
                .ForMember(dest => dest.ClientGroupConfigs, opt => opt.MapFrom(src => src.ClientGroupConfigs))
                .ForMember(dest => dest.ImportedClients, opt => opt.MapFrom(src => src.ImportedClients));

            // Request Model to Entity
            CreateMap<CreateRecipientConfigRequest, RecipientConfig>()
                .ForMember(dest => dest.Id, opt => opt.Ignore())
                .ForMember(dest => dest.ConfigCode, opt => opt.Ignore()) // Will be generated
                .ForMember(dest => dest.CreatedAt, opt => opt.Ignore())
                .ForMember(dest => dest.UpdatedAt, opt => opt.Ignore())
                .ForMember(dest => dest.CreatedBy, opt => opt.Ignore())
                .ForMember(dest => dest.UpdatedBy, opt => opt.Ignore())
                .ForMember(dest => dest.IsDeleted, opt => opt.Ignore())
                .ForMember(dest => dest.DeletedAt, opt => opt.Ignore())
                .ForMember(dest => dest.DeletedBy, opt => opt.Ignore())
                .ForMember(dest => dest.ClientConfigs, opt => opt.Ignore())
                .ForMember(dest => dest.ClientGroupConfigs, opt => opt.Ignore())
                .ForMember(dest => dest.ImportedClients, opt => opt.Ignore());

            CreateMap<UpdateRecipientConfigRequest, RecipientConfig>()
                .ForMember(dest => dest.ConfigCode, opt => opt.Ignore()) // Don't update code
                .ForMember(dest => dest.CreatedAt, opt => opt.Ignore())
                .ForMember(dest => dest.CreatedBy, opt => opt.Ignore())
                .ForMember(dest => dest.UpdatedAt, opt => opt.Ignore())
                .ForMember(dest => dest.UpdatedBy, opt => opt.Ignore())
                .ForMember(dest => dest.IsDeleted, opt => opt.Ignore())
                .ForMember(dest => dest.DeletedAt, opt => opt.Ignore())
                .ForMember(dest => dest.DeletedBy, opt => opt.Ignore())
                .ForMember(dest => dest.ClientConfigs, opt => opt.Ignore())
                .ForMember(dest => dest.ClientGroupConfigs, opt => opt.Ignore())
                .ForMember(dest => dest.ImportedClients, opt => opt.Ignore());

            // Model to Entity mappings
            CreateMap<RecipientConfigModel, RecipientConfig>()
                .ForMember(dest => dest.ConfigCode, opt => opt.Ignore()) // Will be generated or preserved
                .ForMember(dest => dest.CreatedAt, opt => opt.Ignore())
                .ForMember(dest => dest.UpdatedAt, opt => opt.Ignore())
                .ForMember(dest => dest.CreatedBy, opt => opt.MapFrom(src => src.ActorId))
                .ForMember(dest => dest.UpdatedBy, opt => opt.MapFrom(src => src.ActorId))
                .ForMember(dest => dest.IsDeleted, opt => opt.Ignore())
                .ForMember(dest => dest.DeletedAt, opt => opt.Ignore())
                .ForMember(dest => dest.DeletedBy, opt => opt.Ignore())
                .ForMember(dest => dest.ClientConfigs, opt => opt.Ignore())
                .ForMember(dest => dest.ClientGroupConfigs, opt => opt.Ignore())
                .ForMember(dest => dest.ImportedClients, opt => opt.Ignore());

            // Entity to Model
            CreateMap<RecipientConfig, RecipientConfigModel>();
        }

        private void ConfigureImportedClientMappings()
        {
            // Entity to Response Model
            CreateMap<ImportedClient, ImportedClientResponseModel>()
                .ForMember(dest => dest.BirthdayDate, opt => opt.MapFrom(src =>
                    src.Birthday.HasValue ? DateTimeOffset.FromUnixTimeSeconds(src.Birthday.Value).DateTime : (DateTime?)null))
                .ForMember(dest => dest.DisplayName, opt => opt.MapFrom(src => GetDisplayName(src)))
                .ForMember(dest => dest.RecipientConfigId, opt => opt.MapFrom(src => src.RecipientConfigId));

            // Entity to old Response Model for backward compatibility
            CreateMap<ImportedClient, ImportedClientResponseModel>()
                .ForMember(dest => dest.BirthdayDate, opt => opt.MapFrom(src =>
                    src.Birthday.HasValue ? DateTimeOffset.FromUnixTimeSeconds(src.Birthday.Value).DateTime : (DateTime?)null))
                .ForMember(dest => dest.DisplayName, opt => opt.MapFrom(src => GetDisplayName(src)))
                .ForMember(dest => dest.RecipientConfig, opt => opt.MapFrom(src => src.RecipientConfig));

            // Request Model to Entity - CreateImportedClientRequest inherit từ ImportClientData
            CreateMap<CreateImportedClientRequest, ImportedClient>()
                .ForMember(dest => dest.Id, opt => opt.Ignore())
                .ForMember(dest => dest.CreatedAt, opt => opt.Ignore())
                .ForMember(dest => dest.UpdatedAt, opt => opt.Ignore())
                .ForMember(dest => dest.CreatedBy, opt => opt.Ignore())
                .ForMember(dest => dest.UpdatedBy, opt => opt.Ignore())
                .ForMember(dest => dest.IsDeleted, opt => opt.Ignore())
                .ForMember(dest => dest.DeletedAt, opt => opt.Ignore())
                .ForMember(dest => dest.DeletedBy, opt => opt.Ignore())
                .ForMember(dest => dest.RecipientConfig, opt => opt.Ignore());

            // UpdateImportedClientRequest inherit từ ImportClientData
            CreateMap<UpdateImportedClientRequest, ImportedClient>()
                .ForMember(dest => dest.RecipientConfigId, opt => opt.Ignore()) // Don't update config id
                .ForMember(dest => dest.CreatedAt, opt => opt.Ignore())
                .ForMember(dest => dest.CreatedBy, opt => opt.Ignore())
                .ForMember(dest => dest.UpdatedAt, opt => opt.Ignore())
                .ForMember(dest => dest.UpdatedBy, opt => opt.Ignore())
                .ForMember(dest => dest.IsDeleted, opt => opt.Ignore())
                .ForMember(dest => dest.DeletedAt, opt => opt.Ignore())
                .ForMember(dest => dest.DeletedBy, opt => opt.Ignore())
                .ForMember(dest => dest.RecipientConfig, opt => opt.Ignore());

            // Import Data to Entity - ImportClientData inherit từ ImportedClientModel
            CreateMap<ImportClientData, ImportedClient>()
                .ForMember(dest => dest.Id, opt => opt.Ignore())
                .ForMember(dest => dest.RecipientConfigId, opt => opt.Ignore()) // Will be set separately
                .ForMember(dest => dest.CreatedAt, opt => opt.Ignore())
                .ForMember(dest => dest.UpdatedAt, opt => opt.Ignore())
                .ForMember(dest => dest.CreatedBy, opt => opt.Ignore())
                .ForMember(dest => dest.UpdatedBy, opt => opt.Ignore())
                .ForMember(dest => dest.IsDeleted, opt => opt.Ignore())
                .ForMember(dest => dest.DeletedAt, opt => opt.Ignore())
                .ForMember(dest => dest.DeletedBy, opt => opt.Ignore())
                .ForMember(dest => dest.RecipientConfig, opt => opt.Ignore());

            // Model to Entity mappings
            CreateMap<ImportedClientModel, ImportedClient>()
                .ForMember(dest => dest.CreatedAt, opt => opt.Ignore())
                .ForMember(dest => dest.UpdatedAt, opt => opt.Ignore())
                .ForMember(dest => dest.CreatedBy, opt => opt.MapFrom(src => src.ActorId))
                .ForMember(dest => dest.UpdatedBy, opt => opt.MapFrom(src => src.ActorId))
                .ForMember(dest => dest.IsDeleted, opt => opt.Ignore())
                .ForMember(dest => dest.DeletedAt, opt => opt.Ignore())
                .ForMember(dest => dest.DeletedBy, opt => opt.Ignore())
                .ForMember(dest => dest.RecipientConfig, opt => opt.Ignore());

            // Entity to Model
            CreateMap<ImportedClient, ImportedClientModel>();

            // ExportClientData inherit từ ImportedClientModel, có override Birthday
            CreateMap<ImportedClient, ExportClientData>()
                .ForMember(dest => dest.Birthday, opt => opt.MapFrom(src =>
                    src.Birthday.HasValue ? DateTimeOffset.FromUnixTimeSeconds(src.Birthday.Value).DateTime : (DateTime?)null))
                .ForMember(dest => dest.CreatedAt, opt => opt.MapFrom(src => src.CreatedAt));
        }

        private void ConfigureClientConfigMappings()
        {
            // Entity to Response Model
            CreateMap<ClientConfig, ClientConfigResponseModel>()
                .ForMember(dest => dest.RecipientConfigId, opt => opt.MapFrom(src => src.RecipientConfigId))
                .ForMember(dest => dest.ClientId, opt => opt.MapFrom(src => src.ClientId))
                .ForMember(dest => dest.RecipientConfig, opt => opt.MapFrom(src => src.RecipientConfig));

            // Request Model to Entity
            CreateMap<CreateClientConfigRequest, ClientConfig>()
                .ForMember(dest => dest.Id, opt => opt.Ignore())
                .ForMember(dest => dest.CreatedAt, opt => opt.Ignore())
                .ForMember(dest => dest.UpdatedAt, opt => opt.Ignore())
                .ForMember(dest => dest.CreatedBy, opt => opt.Ignore())
                .ForMember(dest => dest.UpdatedBy, opt => opt.Ignore())
                .ForMember(dest => dest.IsDeleted, opt => opt.Ignore())
                .ForMember(dest => dest.DeletedAt, opt => opt.Ignore())
                .ForMember(dest => dest.DeletedBy, opt => opt.Ignore())
                .ForMember(dest => dest.RecipientConfig, opt => opt.Ignore());

            // Model to Entity mappings
            CreateMap<ClientConfigModel, ClientConfig>()
                .ForMember(dest => dest.CreatedAt, opt => opt.Ignore())
                .ForMember(dest => dest.UpdatedAt, opt => opt.Ignore())
                .ForMember(dest => dest.CreatedBy, opt => opt.MapFrom(src => src.ActorId))
                .ForMember(dest => dest.UpdatedBy, opt => opt.MapFrom(src => src.ActorId))
                .ForMember(dest => dest.IsDeleted, opt => opt.Ignore())
                .ForMember(dest => dest.DeletedAt, opt => opt.Ignore())
                .ForMember(dest => dest.DeletedBy, opt => opt.Ignore())
                .ForMember(dest => dest.RecipientConfig, opt => opt.Ignore());

            // Entity to Model
            CreateMap<ClientConfig, ClientConfigModel>();
        }

        private void ConfigureClientGroupConfigMappings()
        {
            // Entity to Response Model
            CreateMap<ClientGroupConfig, ClientGroupConfigResponseModel>()
                .ForMember(dest => dest.RecipientConfigId, opt => opt.MapFrom(src => src.RecipientConfigId))
                .ForMember(dest => dest.GroupId, opt => opt.MapFrom(src => src.GroupId))
                .ForMember(dest => dest.RecipientConfig, opt => opt.MapFrom(src => src.RecipientConfig));

            // Request Model to Entity
            CreateMap<CreateClientGroupConfigRequest, ClientGroupConfig>()
                .ForMember(dest => dest.Id, opt => opt.Ignore())
                .ForMember(dest => dest.CreatedAt, opt => opt.Ignore())
                .ForMember(dest => dest.UpdatedAt, opt => opt.Ignore())
                .ForMember(dest => dest.CreatedBy, opt => opt.MapFrom(src => src.ActorId))
                .ForMember(dest => dest.UpdatedBy, opt => opt.Ignore())
                .ForMember(dest => dest.IsDeleted, opt => opt.Ignore())
                .ForMember(dest => dest.DeletedAt, opt => opt.Ignore())
                .ForMember(dest => dest.DeletedBy, opt => opt.Ignore())
                .ForMember(dest => dest.RecipientConfig, opt => opt.Ignore());

            // Model to Entity mappings
            CreateMap<ClientGroupConfigModel, ClientGroupConfig>()
                .ForMember(dest => dest.CreatedAt, opt => opt.Ignore())
                .ForMember(dest => dest.UpdatedAt, opt => opt.Ignore())
                .ForMember(dest => dest.CreatedBy, opt => opt.MapFrom(src => src.ActorId))
                .ForMember(dest => dest.UpdatedBy, opt => opt.MapFrom(src => src.ActorId))
                .ForMember(dest => dest.IsDeleted, opt => opt.Ignore())
                .ForMember(dest => dest.DeletedAt, opt => opt.Ignore())
                .ForMember(dest => dest.DeletedBy, opt => opt.Ignore())
                .ForMember(dest => dest.RecipientConfig, opt => opt.Ignore());

            // Entity to Model
            CreateMap<ClientGroupConfig, ClientGroupConfigModel>();
        }

        /// <summary>
        /// Helper method để tạo display name cho ImportedClient
        /// </summary>
        private static string GetDisplayName(ImportedClient client)
        {
            if (!string.IsNullOrEmpty(client.FullName))
                return client.FullName;

            var parts = new[] { client.FirstName, client.MiddleName, client.LastName }
                .Where(p => !string.IsNullOrEmpty(p));
            var fullName = string.Join(" ", parts);

            return !string.IsNullOrEmpty(fullName) ? fullName : client.UserName ?? client.Email;
        }
    }
}