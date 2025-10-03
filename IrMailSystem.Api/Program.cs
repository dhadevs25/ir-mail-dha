using Microsoft.EntityFrameworkCore;
using Microsoft.AspNetCore.Authentication.JwtBearer;
using Microsoft.IdentityModel.Tokens;
using System.Text;
using Serilog;
using IrMailSystem.Api.Extensions;
using IrMailSystem.Api.Middlewares;
using Hangfire;
using Hangfire.SqlServer;
using IrMailSystem.Shared.Services.Jobs;
using IrMailSystem.Shared.Services.Database;
using IrMailSystem.Shared;
using System.Reflection;

var builder = WebApplication.CreateBuilder(args);

// Configure Serilog (moved here so 'builder' is available)
builder.ConfigureSerilogFromSettings();

// Use Serilog for logging
builder.Host.UseSerilog();
builder.Logging.ClearProviders();

// Cấu hình JWT Authentication
var jwtSettings = builder.Configuration.GetSection("Jwt");
builder.Services.AddAuthentication(options =>
{
    options.DefaultAuthenticateScheme = JwtBearerDefaults.AuthenticationScheme;
    options.DefaultChallengeScheme = JwtBearerDefaults.AuthenticationScheme;
})
.AddJwtBearer(options =>
{
    options.TokenValidationParameters = new TokenValidationParameters
    {
        ValidateIssuer = true,
        ValidateAudience = true,
        ValidateLifetime = true,
        ValidateIssuerSigningKey = true,
        ValidIssuer = jwtSettings["Issuer"],
        ValidAudience = jwtSettings["Audience"],
        IssuerSigningKey = new SymmetricSecurityKey(Encoding.UTF8.GetBytes(jwtSettings["Key"] ?? string.Empty))
    };

    // Tắt tự động trả về 401 để middleware tự xử lý
    options.Events = new JwtBearerEvents
    {
        OnChallenge = context =>
        {
            context.HandleResponse();
            return Task.CompletedTask;
        },
        OnForbidden = context =>
        {
            context.Response.StatusCode = 403;
            return Task.CompletedTask;
        }
    };
});

// Add services to the container.
builder.Services.AddDbContext<IrMailSystemDbContext>(options =>
{
    options.UseSqlServer(builder.Configuration.GetConnectionString("DefaultConnection"));
});


// Add IrenderDataContext for IRENDER_DATA database
builder.Services.AddDbContext<IrMailSystem.Shared.IrenderDataContext>(options =>
    options.UseSqlServer(builder.Configuration.GetConnectionString("IrenderDataConnection"))
);

builder.Services.AddEndpointsApiExplorer();
builder.Services.AddSwaggerGen(c =>
{
    c.SwaggerDoc("v1", new Microsoft.OpenApi.Models.OpenApiInfo { Title = "IrMailSystem API", Version = "v1" });
    c.AddSecurityDefinition("Bearer", new Microsoft.OpenApi.Models.OpenApiSecurityScheme
    {
        Description = "JWT Authorization header using the Bearer scheme. Example: 'Bearer {token}'",
        Name = "Authorization",
        In = Microsoft.OpenApi.Models.ParameterLocation.Header,
        Type = Microsoft.OpenApi.Models.SecuritySchemeType.Http,
        Scheme = "bearer",
        BearerFormat = "JWT"
    });
    c.AddSecurityRequirement(new Microsoft.OpenApi.Models.OpenApiSecurityRequirement
    {
            {
                new Microsoft.OpenApi.Models.OpenApiSecurityScheme
                {
                    Reference = new Microsoft.OpenApi.Models.OpenApiReference
                    {
                        Type = Microsoft.OpenApi.Models.ReferenceType.SecurityScheme,
                        Id = "Bearer"
                    }
                },
                new string[] {}
            }
    });

    var xmlFile = $"{System.Reflection.Assembly.GetExecutingAssembly().GetName().Name}.xml";
    var xmlPath = Path.Combine(AppContext.BaseDirectory, xmlFile);
    c.IncludeXmlComments(xmlPath);
});
builder.Services.AddIrMailSystemServices();
builder.Services.AddAuthorization();
// SignalR (realtime hubs)
builder.Services.AddSignalR();
builder.Services.AddControllers(options =>
{
    options.Filters.Add<IrMailSystem.Api.Filters.ValidateModelAttribute>();
})
.AddJsonOptions(opts =>
{
    // Allow enums to be deserialized from their string names (e.g. "Immediate")
    opts.JsonSerializerOptions.Converters.Add(new System.Text.Json.Serialization.JsonStringEnumConverter());
    // Accept property names in a case-insensitive manner from incoming JSON
    opts.JsonSerializerOptions.PropertyNameCaseInsensitive = true;
});
builder.Services.Configure<Microsoft.AspNetCore.Mvc.ApiBehaviorOptions>(options =>
{
    options.SuppressModelStateInvalidFilter = true;
});

// Đọc domain cho phép từ cấu hình
var allowedOrigins = builder.Configuration.GetSection("Cors:AllowedOrigins").Get<string[]>()
                    ?? new[] { "http://localhost:8080", "https://localhost:8080" };

builder.Services.AddCors(options =>
{
    options.AddPolicy("DefaultCorsPolicy", policy =>
    {
        policy.WithOrigins(allowedOrigins)
              .AllowAnyHeader()
              .AllowAnyMethod()
              .AllowCredentials();
    });
});

// Cấu hình Hangfire
builder.Services.AddHangfire(configuration => configuration
    .SetDataCompatibilityLevel(CompatibilityLevel.Version_180)
    .UseSimpleAssemblyNameTypeSerializer()
    .UseRecommendedSerializerSettings()
    .UseSqlServerStorage(builder.Configuration.GetConnectionString("DefaultConnection"), new SqlServerStorageOptions
    {
        CommandBatchMaxTimeout = TimeSpan.FromMinutes(5),
        SlidingInvisibilityTimeout = TimeSpan.FromMinutes(5),
        QueuePollInterval = TimeSpan.Zero,
        UseRecommendedIsolationLevel = true,
        DisableGlobalLocks = true,
        SchemaName = "hangfire"
    }));


var app = builder.Build();

// Ensure old Hangfire jobs that were serialized with concrete types from the
// IrMailSystem.Worker assembly can still be deserialized when running in the API
// process. Some jobs in the DB reference concrete types from the Worker exe
// assembly name. Map requests for that assembly name to the Shared assembly
// where the compatible types (interfaces/proxies) actually live.
AppDomain.CurrentDomain.AssemblyResolve += (sender, args) =>
{
    try
    {
        var name = new AssemblyName(args.Name).Name;
        if (string.Equals(name, "IrMailSystem.Worker", StringComparison.OrdinalIgnoreCase))
        {
            // Return the assembly that contains the shared worker service types
            return typeof(IrMailSystemDbContext).Assembly;
        }
    }
    catch { }
    return null;
};

// Configure the HTTP request pipeline.
{
    app.UseSwagger();
    app.UseSwaggerUI();
}

app.UseStaticFiles();
app.UseHttpsRedirection();
app.UseCors("DefaultCorsPolicy");
app.UseMiddleware<GlobalExceptionMiddleware>();
app.UseAuthentication();
app.UseMiddleware<UserRoleMiddleware>();
app.UseMiddleware<IrMailSystem.Api.Authorization.CustomAuthorizationMiddleware>();
app.UseAuthorization();
app.UseMiddleware<UserContextMiddleware>();

// Cấu hình Hangfire Dashboard
app.UseHangfireDashboard("/hangfire", new DashboardOptions
{
    //Authorization = new[] { new HangfireAuthorizationFilter() },
    DisplayStorageConnectionString = false,
    DashboardTitle = "IrMailSystem Jobs"
});

app.MapControllers();

// Map SignalR hubs
app.MapHub<ExecutionHub>("/hubs/execution");


// Đảm bảo admin mặc định tồn tại
using (var scope = app.Services.CreateScope())
{
    var seenderService = scope.ServiceProvider.GetRequiredService<IDatabaseSeederService>();
    await seenderService.InitDataSystem(scope.ServiceProvider);
}

// Cấu hình Recurring Jobs
RecurringJob.AddOrUpdate<IEmailJobService>(
    "cleanup-old-executions",
    service => service.CleanupOldExecutionsAsync(),
    "0 2 * * *"); // Chạy lúc 2h sáng hàng ngày

RecurringJob.AddOrUpdate<IEmailJobService>(
    "retry-failed-emails",
    service => service.RetryFailedEmailsAsync(),
    "*/30 * * * *"); // Chạy mỗi 30 phút

app.Run();

