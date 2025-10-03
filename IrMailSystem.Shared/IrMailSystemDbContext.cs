using IrMailSystem.Shared.Entities.Campaigns;
using IrMailSystem.Shared.Entities.MailContents;
using IrMailSystem.Shared.Entities.RecipientConfigs;
using IrMailSystem.Shared.Entities.Systems;
using IrMailSystem.Shared.Entities.Templates;
using IrMailSystem.Shared.Entities.Users;
using IrMailSystem.Shared.Entities;
using Microsoft.EntityFrameworkCore;
using IrMailSystem.Shared.Constants.Enum;

namespace IrMailSystem.Shared;

public class IrMailSystemDbContext : DbContext
{
    public IrMailSystemDbContext()
    {
    }
    public IrMailSystemDbContext(DbContextOptions<IrMailSystemDbContext> options) : base(options) { }

    // Campaigns
    public DbSet<Campaign> Campaigns { get; set; }
    public DbSet<CampaignAttachment> CampaignAttachments { get; set; }
    public DbSet<CampaignCategory> CampaignCategories { get; set; }
    public DbSet<CampaignExecution> CampaignExecutions { get; set; }
    public DbSet<CampaignExecutionDetail> CampaignExecutionDetails { get; set; }
    public DbSet<CampaignSendRetry> CampaignSendRetries { get; set; }

    // RecipientConfigs
    public DbSet<RecipientConfig> RecipientConfigs { get; set; }
    public DbSet<ImportedClient> ImportedClients { get; set; }
    public DbSet<ClientConfig> ClientConfigs { get; set; }
    public DbSet<ClientGroupConfig> ClientGroupConfigs { get; set; }
    public DbSet<ColumnMappingConfigurationEntity> ColumnMappingConfigurations { get; set; }
    public DbSet<ColumnMappingItemEntity> ColumnMappingItems { get; set; }

    // Systems
    public DbSet<FileAttachment> FileAttachments { get; set; }
    public DbSet<SmtpConfig> SmtpConfigs { get; set; }
    public DbSet<Variable> Variables { get; set; }

    // Templates
    public DbSet<Layout> Layouts { get; set; }
    public DbSet<Template> Templates { get; set; }
    public DbSet<TemplateGroup> TemplateGroups { get; set; }

    // Contents
    public DbSet<MailContent> MailContents { get; set; }
    public DbSet<MailContentImage> MailContentImages { get; set; }

    // Users
    public DbSet<User> Users { get; set; }
    public DbSet<Role> Roles { get; set; }

    protected override void OnModelCreating(ModelBuilder modelBuilder)
    {
        base.OnModelCreating(modelBuilder);

        // Configure BaseEntity common properties
        ConfigureBaseEntity<Campaign>(modelBuilder);
        ConfigureBaseEntity<CampaignCategory>(modelBuilder);
        ConfigureBaseEntity<CampaignExecution>(modelBuilder);
        ConfigureBaseEntity<CampaignExecutionDetail>(modelBuilder);
        ConfigureBaseEntity<User>(modelBuilder);
        ConfigureBaseEntity<Role>(modelBuilder);
        ConfigureBaseEntity<Template>(modelBuilder);
        ConfigureBaseEntity<TemplateGroup>(modelBuilder);
        ConfigureBaseEntity<Layout>(modelBuilder);
        ConfigureBaseEntity<CampaignAttachment>(modelBuilder);
        ConfigureBaseEntity<CampaignExecutionDetail>(modelBuilder);
        ConfigureBaseEntity<CampaignSendRetry>(modelBuilder);
        ConfigureBaseEntity<MailContent>(modelBuilder);
        ConfigureBaseEntity<MailContentImage>(modelBuilder);
        ConfigureBaseEntity<SmtpConfig>(modelBuilder);
        ConfigureBaseEntity<Variable>(modelBuilder);
        ConfigureBaseEntity<RecipientConfig>(modelBuilder);
        ConfigureBaseEntity<ClientConfig>(modelBuilder);
        ConfigureBaseEntity<ClientGroupConfig>(modelBuilder);
        ConfigureBaseEntity<ImportedClient>(modelBuilder);

        // Configure computed columns
        ConfigureComputedColumns(modelBuilder);

        // Configure entity relationships
        ConfigureRelationships(modelBuilder);

        // Configure indexes
        ConfigureIndexes(modelBuilder);

        // Configure enum converters and additional fluent configuration
        ConfigureCampaignFluent(modelBuilder);
    }

    private void ConfigureCampaignFluent(ModelBuilder modelBuilder)
    {
        // Value converters for enums -> string
        var execStatusConverter = new Microsoft.EntityFrameworkCore.Storage.ValueConversion.EnumToStringConverter<ExecutionStatus>();
        var execModeConverter = new Microsoft.EntityFrameworkCore.Storage.ValueConversion.EnumToStringConverter<ExecutionMode>();
        var emailStatusConverter = new Microsoft.EntityFrameworkCore.Storage.ValueConversion.EnumToStringConverter<EmailStatus>();

        modelBuilder.Entity<Campaign>(b =>
        {
            b.HasIndex(x => x.CampaignCode).IsUnique();
            b.HasIndex(x => x.ToConfigId);
            b.Property(x => x.EmailSubject).HasMaxLength(500);
        });

        modelBuilder.Entity<CampaignCategory>(b =>
        {
            b.HasIndex(x => x.CategoryCode).IsUnique();
            b.HasIndex(x => x.CategoryName).IsUnique(false);
        });

        modelBuilder.Entity<CampaignExecution>(b =>
        {
            b.HasIndex(x => new { x.CampaignId, x.Status });
            b.Property(x => x.Status).HasConversion(execStatusConverter).HasMaxLength(50);
            b.Property(x => x.ExecutionMode).HasConversion(execModeConverter).HasMaxLength(50);
        });

        modelBuilder.Entity<CampaignExecutionDetail>(b =>
        {
            b.Property(x => x.Email).HasMaxLength(320);
            b.HasIndex(x => new { x.CampaignExecutionId, x.Email }).IsUnique();
            b.Property(x => x.Status).HasConversion(emailStatusConverter).HasMaxLength(50);
            b.HasIndex(x => x.Status);
        });

        modelBuilder.Entity<CampaignSendRetry>(b =>
        {
            b.HasIndex(x => new { x.ExecutionDetailId, x.AttemptNumber }).IsUnique();
        });
    }

    private void ConfigureBaseEntity<T>(ModelBuilder modelBuilder) where T : BaseEntity
    {
        modelBuilder.Entity<T>().HasKey(e => e.Id);
        modelBuilder.Entity<T>().Property(e => e.Id).ValueGeneratedOnAdd();
        modelBuilder.Entity<T>().Property(e => e.CreatedAt).HasDefaultValueSql("GETUTCDATE()");
        modelBuilder.Entity<T>().HasQueryFilter(e => !e.IsDeleted);
    }

    private void ConfigureComputedColumns(ModelBuilder modelBuilder)
    {
        modelBuilder.Entity<RecipientConfig>()
            .Property(r => r.ConfigCode)
            .HasComputedColumnSql("'REC' + RIGHT('000' + CONVERT(varchar(10), [id]), 3)", stored: true);

        modelBuilder.Entity<TemplateGroup>()
            .Property(r => r.TemplateGroupCode)
            .HasComputedColumnSql("'TGR' + RIGHT('000' + CONVERT(varchar(10), [id]), 3)", stored: true);

        modelBuilder.Entity<Template>()
            .Property(r => r.TemplateCode)
            .HasComputedColumnSql("'TMP' + RIGHT('000' + CONVERT(varchar(10), [id]), 3)", stored: true);

        modelBuilder.Entity<Layout>()
            .Property(r => r.LayoutCode)
            .HasComputedColumnSql("'LAY' + RIGHT('000' + CONVERT(varchar(10), [id]), 3)", stored: true);

        modelBuilder.Entity<Campaign>()
            .Property(r => r.CampaignCode)
            .HasComputedColumnSql("'CMP' + RIGHT('000' + CONVERT(varchar(10), [id]), 3)", stored: true);

        modelBuilder.Entity<CampaignCategory>()
            .Property(r => r.CategoryCode)
            .HasComputedColumnSql("'CGR' + RIGHT('000' + CONVERT(varchar(10), [id]), 3)", stored: true);

        modelBuilder.Entity<SmtpConfig>()
            .Property(r => r.ConfigCode)
            .HasComputedColumnSql("'SMTP' + RIGHT('000' + CONVERT(varchar(10), [id]), 3)", stored: true);
    }

    private void ConfigureRelationships(ModelBuilder modelBuilder)
    {
        // User - Role relationship
        modelBuilder.Entity<User>()
            .HasOne(u => u.Role)
            .WithMany(r => r.Users)
            .HasForeignKey(u => u.RoleId)
            .OnDelete(DeleteBehavior.SetNull);

        // Campaign - RecipientConfig relationships
        modelBuilder.Entity<Campaign>()
            .HasOne(c => c.ToConfig)
            .WithMany()
            .HasForeignKey(c => c.ToConfigId)
            .OnDelete(DeleteBehavior.Restrict);

        modelBuilder.Entity<Campaign>()
            .HasOne(c => c.CcConfig)
            .WithMany()
            .HasForeignKey(c => c.CcConfigId)
            .OnDelete(DeleteBehavior.SetNull);

        modelBuilder.Entity<Campaign>()
            .HasOne(c => c.BccConfig)
            .WithMany()
            .HasForeignKey(c => c.BccConfigId)
            .OnDelete(DeleteBehavior.SetNull);

        // Campaign -> MailContent relationship
        // MailContent is reusable across campaigns, so do not expect a navigation from MailContent back to Campaign.
        modelBuilder.Entity<Campaign>()
            .HasOne(c => c.MailContent)
            .WithMany() // no navigation property on MailContent
            .HasForeignKey(c => c.ContentId)
            .OnDelete(DeleteBehavior.SetNull);

        // Template - MailContent relationship
        modelBuilder.Entity<Template>()
            .HasOne(t => t.MailContent)
            .WithOne(m => m.Template)
            .HasForeignKey<Template>(t => t.ContentId)
            .OnDelete(DeleteBehavior.SetNull);

        // Template - TemplateGroup relationship
        modelBuilder.Entity<Template>()
            .HasOne(t => t.TemplateGroup)
            .WithMany(g => g.Templates)
            .HasForeignKey(t => t.TemplateGroupId)
            .OnDelete(DeleteBehavior.SetNull);

        // Campaign - CampaignCategory relationship
        modelBuilder.Entity<Campaign>()
            .HasOne(c => c.CampaignCategory)
            .WithMany(cc => cc.Campaigns)
            .HasForeignKey(c => c.CampaignCategoryId)
            .OnDelete(DeleteBehavior.SetNull);

        // RecipientConfig <-> ColumnMappingConfiguration many-to-many
        modelBuilder.Entity<RecipientConfig>()
            .HasMany(rc => rc.ColumnMappingConfigurations)
            .WithMany(cm => cm.RecipientConfigs)
            .UsingEntity<Dictionary<string, object>>(
                "recipient_config_column_mappings",
                r => r.HasOne<ColumnMappingConfigurationEntity>().WithMany().HasForeignKey("column_mapping_configuration_id").OnDelete(DeleteBehavior.Cascade),
                l => l.HasOne<RecipientConfig>().WithMany().HasForeignKey("recipient_config_id").OnDelete(DeleteBehavior.Cascade),
                je =>
                {
                    je.HasKey("recipient_config_id", "column_mapping_configuration_id");
                    je.HasIndex("column_mapping_configuration_id");
                    je.ToTable("recipient_config_column_mappings");
                }
            );

        // MailContent - MailContentImage relationship
        modelBuilder.Entity<MailContentImage>()
            .HasOne(mci => mci.MailContent)
            .WithMany(mc => mc.MailContentImages)
            .HasForeignKey(mci => mci.ContentId)
            .OnDelete(DeleteBehavior.Restrict)
            .IsRequired(false);
    }

    private void ConfigureIndexes(ModelBuilder modelBuilder)
    {
        // User indexes
        modelBuilder.Entity<User>()
            .HasIndex(u => u.Email)
            .IsUnique();

        modelBuilder.Entity<User>()
            .HasIndex(u => u.UserName);

        // Role indexes
        modelBuilder.Entity<Role>()
            .HasIndex(r => r.RoleCode)
            .IsUnique();

        // Campaign indexes
        modelBuilder.Entity<Campaign>()
            .HasIndex(c => c.CampaignCode)
            .IsUnique();

        // Template indexes
        modelBuilder.Entity<Template>()
            .HasIndex(t => t.TemplateCode)
            .IsUnique();

        // SMTP Config indexes
        modelBuilder.Entity<SmtpConfig>()
            .HasIndex(s => s.ConfigCode)
            .IsUnique();

        modelBuilder.Entity<SmtpConfig>()
            .HasIndex(s => new { s.IsActive, s.Order });

        // Variable indexes
        modelBuilder.Entity<Variable>()
            .HasIndex(v => new { v.VariableKey, v.VariableScope })
            .IsUnique();

        // RecipientConfig indexes
        modelBuilder.Entity<RecipientConfig>()
            .HasIndex(r => r.ConfigCode)
            .IsUnique();
    }
}
