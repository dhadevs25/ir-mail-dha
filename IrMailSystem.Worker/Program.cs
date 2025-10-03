using Hangfire;
using Hangfire.SqlServer;
using IrMailSystem.Shared;
using IrMailSystem.Shared.Extensions;
using IrMailSystem.Shared.Repositories;
using IrMailSystem.Shared.Repositories.Systems;
using IrMailSystem.Shared.Repositories.Templates;
using IrMailSystem.Shared.Services.Campaigns;
using IrMailSystem.Shared.Services.EmailSender;
using IrMailSystem.Shared.Services.Jobs;
using IrMailSystem.Shared.Services.Systems;
using IrMailSystem.Shared.WorkerServices;
using IrMailSystem.Worker.Services;
using IrMailSystem.Worker;
using Microsoft.EntityFrameworkCore;
using Serilog;

const string DefaultConnKey = "DefaultConnection";
const string HangfireSchema = "hangfire";

var builder = Host.CreateApplicationBuilder(args);

// -------------------- Serilog --------------------
Log.Logger = new LoggerConfiguration()
    .ReadFrom.Configuration(builder.Configuration)
    .WriteTo.Console(outputTemplate: "[{Timestamp:HH:mm:ss} {Level:u3}] {Message:lj} (Source: {CallerFile}:{CallerLine}){NewLine}{Properties}{NewLine}")
    .WriteTo.File("logs/worker-.txt", rollingInterval: RollingInterval.Day,
        outputTemplate: "[{Timestamp:yyyy-MM-dd HH:mm:ss.fff} {Level:u3}] {Message:lj} (Source: {CallerFile}:{CallerLine}){NewLine}{Properties}{NewLine}")
    .CreateLogger();

builder.Logging.ClearProviders();
builder.Logging.AddSerilog(Log.Logger, dispose: true);

// -------------------- AutoMapper --------------------
builder.Services.AddAutoMapperProfiles();

// -------------------- Database --------------------
var connectionString = builder.Configuration.GetConnectionString(DefaultConnKey)
    ?? throw new InvalidOperationException($"Missing connection string '{DefaultConnKey}'.");

builder.Services.AddDbContext<IrMailSystemDbContext>(options =>
{
    options.UseSqlServer(connectionString);

    // Bật chi tiết khi dev, tắt khi prod
    var isDev = builder.Environment.IsDevelopment();
    options.EnableSensitiveDataLogging(isDev);

    // Giảm nhiễu log SQL
    options.ConfigureWarnings(w => w.Ignore(Microsoft.EntityFrameworkCore.Diagnostics.RelationalEventId.CommandExecuted));
});

// -------------------- DI: Repositories & Services --------------------
builder.Services.AddScoped<IEmailSenderService, EmailSenderService>();
builder.Services.AddScoped<IExecutionService, ExecutionService>();

// Realtime notifier for execution status (Worker -> API)
builder.Services.AddHttpClient<IExecutionNotifier, HttpExecutionNotifier>(client =>
{
    // Base address can be set via configuration (e.g., Internal:ApiBaseUrl)
    var baseUrl = builder.Configuration["Internal:ApiBaseUrl"];
    if (!string.IsNullOrEmpty(baseUrl)) client.BaseAddress = new Uri(baseUrl);
});

// Campaigns & executions
builder.Services.AddScoped<ICampaignRepository, CampaignRepository>();
builder.Services.AddScoped<ICampaignExecutionRepository, CampaignExecutionRepository>();
builder.Services.AddScoped<ICampaignExecutionDetailRepository, CampaignExecutionDetailRepository>();
builder.Services.AddScoped<IImportedClientRepository, ImportedClientRepository>();
builder.Services.AddScoped<IRecipientConfigRepository, RecipientConfigRepository>();
builder.Services.AddScoped<IClientConfigRepository, ClientConfigRepository>();
builder.Services.AddScoped<ISmtpConfigRepository, SmtpConfigRepository>();

// Content & templates
builder.Services.AddScoped<IMailContentRepository, MailContentRepository>();
builder.Services.AddScoped<ITemplateRepository, TemplateRepository>();
builder.Services.AddScoped<ILayoutRepository, LayoutRepository>();

// Audience / Render / Jobs
builder.Services.AddScoped<IAudienceService, AudienceService>();
builder.Services.AddScoped<IRenderService, RenderService>();
builder.Services.AddScoped<IEmailJobService, EmailJobService>();

// Variables
builder.Services.AddScoped<IVariableRepository, VariableRepository>();
builder.Services.AddScoped<IVariableService, VariableService>();

// Email processors
builder.Services.AddScoped<IEmailProcessorService, EmailProcessorService>();
builder.Services.AddScoped<IEmailBatchProcessor>(sp => sp.GetRequiredService<IEmailProcessorService>());

// -------------------- Hangfire --------------------
builder.Services.AddHangfire(cfg =>
{
    cfg.UseSimpleAssemblyNameTypeSerializer()
      .UseRecommendedSerializerSettings()
    .UseSqlServerStorage(connectionString, new SqlServerStorageOptions
    {
        CommandBatchMaxTimeout = TimeSpan.FromMinutes(5),
        SlidingInvisibilityTimeout = TimeSpan.FromMinutes(5),
        QueuePollInterval = TimeSpan.Zero,
        UseRecommendedIsolationLevel = true,
        DisableGlobalLocks = true,
        SchemaName = HangfireSchema
    });
});

var queues = new[]
{
    "campaign-processing",
    "email-sending",
    "email-retry",
    "campaign-completion",
    "maintenance",
    "default"
};

builder.Services.AddHangfireServer(options =>
{
    options.SchedulePollingInterval = TimeSpan.FromSeconds(5);
    options.Queues = queues;
    options.WorkerCount = Environment.ProcessorCount * 4;
    options.ServerName = $"IrMailSystem-Worker-{Environment.MachineName}";
});

// -------------------- Hosted Service --------------------
builder.Services.AddHostedService<Worker>();

// -------------------- Build & Run --------------------
var host = builder.Build();

try
{
    Log.Information("Starting IrMailSystem Worker");
    Log.Information("Server: IrMailSystem-Worker-{MachineName}", Environment.MachineName);
    Log.Information("Queues: {Queues}", string.Join(", ", queues));
    Log.Information("Workers: {Count}", Environment.ProcessorCount * 4);

    host.Run();
}
catch (Exception ex)
{
    Log.Fatal(ex, "Worker terminated unexpectedly");
}
finally
{
    Log.CloseAndFlush();
}
