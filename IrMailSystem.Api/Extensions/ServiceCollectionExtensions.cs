using IrMailSystem.Shared.Extensions;
using IrMailSystem.Shared.Repositories;
using IrMailSystem.Shared.Repositories.Systems;
using IrMailSystem.Shared.Repositories.Templates;
using IrMailSystem.Shared.Services.Auths;
using IrMailSystem.Shared.Services.Tokens;
using IrMailSystem.Shared.Services.Database;
using IrMailSystem.Shared.Services.Users;
using IrMailSystem.Shared.Services.Systems;
using IrMailSystem.Shared.Services.FileAttachments;
using IrMailSystem.Shared.Services.Templates;
using IrMailSystem.Shared.Services.MailContents;
using IrMailSystem.Shared.Services.RecipientConfigs;
using IrMailSystem.Shared.Services.Campaigns;
using IrMailSystem.Shared.Services.EmailSender;

namespace IrMailSystem.Api.Extensions;

public static class ServiceCollectionExtensions
{
    public static IServiceCollection AddIrMailSystemServices(this IServiceCollection services)
    {
        // Add AutoMapper
        services.AddAutoMapperProfiles();

        // Add Repositories
        AddRepositories(services);

        // Add Services
        AddServices(services);

        return services;
    }

    private static void AddRepositories(IServiceCollection services)
    {
        // Generic Repository (base)
        services.AddScoped(typeof(IGenericRepository<>), typeof(GenericRepository<>));

        // User repositories
        services.AddScoped<IUserRepository, UserRepository>();
        services.AddScoped<IRoleRepository, RoleRepository>();

        // Campaign repositories
        services.AddScoped<ICampaignRepository, CampaignRepository>();
        services.AddScoped<ICampaignCategoryRepository, CampaignCategoryRepository>();
        services.AddScoped<ICampaignExecutionRepository, CampaignExecutionRepository>();
        services.AddScoped<ICampaignExecutionDetailRepository, CampaignExecutionDetailRepository>();
        services.AddScoped<ICampaignSendRetryRepository, CampaignSendRetryRepository>();
        services.AddScoped<ICampaignAttachmentRepository, CampaignAttachmentRepository>();

        // Mail Content repositories
        services.AddScoped<IMailContentRepository, MailContentRepository>();
        services.AddScoped<IMailContentImageRepository, MailContentImageRepository>();

        // Recipient Config repositories
        services.AddScoped<IRecipientConfigRepository, RecipientConfigRepository>();
        services.AddScoped<IClientConfigRepository, ClientConfigRepository>();
        services.AddScoped<IImportedClientRepository, ImportedClientRepository>();
        services.AddScoped<IClientGroupConfigRepository, ClientGroupConfigRepository>();

        // System repositories
        services.AddScoped<IFileAttachmentRepository, FileAttachmentRepository>();
        services.AddScoped<ISmtpConfigRepository, SmtpConfigRepository>();
        services.AddScoped<IVariableRepository, VariableRepository>();

        // Template repositories
        services.AddScoped<ITemplateRepository, TemplateRepository>();
        services.AddScoped<ITemplateGroupRepository, TemplateGroupRepository>();
        services.AddScoped<ILayoutRepository, LayoutRepository>();

        // IrenderData repositories (using IrenderDataContext)
        services.AddScoped<IIrenderUserRepository, IrenderUserRepository>();
        services.AddScoped<IUserClassifyRelRepository, UserClassifyRelRepository>();
        services.AddScoped<IUserTagClassifyRepository, UserTagClassifyRepository>();
    }

    private static void AddServices(IServiceCollection services)
    {
        // Token services
        services.AddScoped<IJwtService, JwtService>();

        // Database services
        services.AddScoped<IDatabaseSeederService, DatabaseSeederService>();

        // Auth services
        services.AddScoped<IAuthService, AuthService>();

        // User services
        services.AddScoped<IUserService, UserService>();

        // System services
        services.AddScoped<ISmtpConfigService, SmtpConfigService>();
        services.AddScoped<IVariableService, VariableService>();
        services.AddScoped<IFileAttachmentService, FileAttachmentService>();

        services.AddScoped<ILayoutService, LayoutService>();
        services.AddScoped<ITemplateGroupService, TemplateGroupService>();
        services.AddScoped<ITemplateService, TemplateService>();
        services.AddScoped<IMailContentService, MailContentService>();

        // Recipient Config repositories
        services.AddScoped<IRecipientConfigService, RecipientConfigService>();
        services.AddScoped<IClientConfigService, ClientConfigService>();
        services.AddScoped<IImportedClientService, ImportedClientService>();
        services.AddScoped<IClientGroupConfigService, ClientGroupConfigService>();
        services.AddScoped<IFileProcessingService, FileProcessingService>();
        services.AddScoped<IColumnMappingService, ColumnMappingService>();

        // Campaign services
        services.AddScoped<ICampaignService, CampaignService>();
        services.AddScoped<ICampaignCategoryService, CampaignCategoryService>();
        services.AddScoped<IExecutionService, ExecutionService>();
        services.AddScoped<IAudienceService, AudienceService>();
        services.AddScoped<IRenderService, RenderService>();

        // Mail sender service
        services.AddScoped<IEmailSenderService, EmailSenderService>();
    }
}
