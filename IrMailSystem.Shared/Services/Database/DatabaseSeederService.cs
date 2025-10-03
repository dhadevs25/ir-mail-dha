using IrMailSystem.Shared.Constants.Roles;
using IrMailSystem.Shared.Entities.Systems;
using IrMailSystem.Shared.Entities.Users;
using IrMailSystem.Shared.Constants;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Logging;
using IrMailSystem.Shared.Helpers;
using IrMailSystem.Shared.Exceptions;
using IrMailSystem.Shared.Extensions;

namespace IrMailSystem.Shared.Services.Database;


public interface IDatabaseSeederService
{
    /// <summary>
    /// Init Data System
    /// </summary>
    /// <param name="serviceProvider"></param>
    /// <returns></returns>
    /// <exception cref="Exception"></exception>
    Task InitDataSystem(IServiceProvider serviceProvider);

    /// <summary>
    /// Initialize default roles in the database
    /// </summary>
    /// <returns>Task representing the asynchronous operation</returns>
    Task SeedRolesAsync();

    /// <summary>
    /// Initialize default admin user in the database
    /// </summary>
    /// <returns>Task representing the asynchronous operation</returns>
    Task SeedAdminAsync();

    /// <summary>
    /// Initialize default system variables in the database
    /// </summary>
    /// <returns>Task representing the asynchronous operation</returns>
    Task SeedVariablesAsync();

    /// <summary>
    /// Initialize all default data (roles, admin, variables) based on configuration
    /// </summary>
    /// <param name="serviceProvider">Service provider for dependency injection</param>
    /// <returns>Task representing the asynchronous operation</returns>
    Task SeedAllDataAsync(IServiceProvider serviceProvider);
}

/// <summary>
/// Service responsible for seeding default data into the database
/// </summary>
public class DatabaseSeederService : IDatabaseSeederService
{
    private readonly IrMailSystemDbContext _context;
    private readonly IConfiguration _configuration;
    private readonly ILogger<DatabaseSeederService> _logger;

    public DatabaseSeederService(
        IrMailSystemDbContext context,
        IConfiguration configuration,
        ILogger<DatabaseSeederService> logger)
    {
        _context = context ?? throw new ArgumentNullException(nameof(context));
        _configuration = configuration ?? throw new ArgumentNullException(nameof(configuration));
        _logger = logger ?? throw new ArgumentNullException(nameof(logger));
    }

    /// <summary>
    /// Init Data System
    /// </summary>
    /// <param name="serviceProvider"></param>
    /// <returns></returns>
    /// <exception cref="Exception"></exception>
    public async Task InitDataSystem(IServiceProvider serviceProvider)
    {
        try
        {
            SharedSerilog.Information("Starting to initialize system data");
            await SeedAllDataAsync(serviceProvider);
            SharedSerilog.Information("Successfully initialized system data");
        }
        catch (Exception ex)
        {
            SharedSerilog.Error(ex, "Error initializing system data: {Message}", ex.Message);
            throw new DatabaseException("Error initializing system data", ex);
        }
    }

    public async Task SeedRolesAsync()
    {
        try
        {
            SharedSerilog.Information("Starting to seed default roles");

            var requiredRoles = new[]
            {
                new { Name = "None", Code = Roles.None }
            };

            foreach (var role in requiredRoles)
            {
                if (!await _context.Roles.AnyAsync(r => r.RoleCode == role.Code))
                {
                    _context.Roles.Add(new Role
                    {
                        RoleName = role.Name,
                        RoleCode = role.Code,
                        CreatedAt = DateTime.UtcNow
                    });

                    SharedSerilog.Information("Added default role: {RoleName} ({RoleCode})", role.Name, role.Code);
                }
            }

            await _context.SaveChangesAsync();
            SharedSerilog.Information("Successfully seeded default roles");
        }
        catch (Exception ex)
        {
            SharedSerilog.Error(ex, "Error seeding default roles");
            throw new DatabaseException("Error ensuring default roles", ex);
        }
    }

    public async Task SeedAdminAsync()
    {
        try
        {
            SharedSerilog.Information("Starting to seed default admin user");

            var adminSection = _configuration.GetSection("DefaultAdmin");
            var email = adminSection["Email"];
            var password = adminSection["Password"];

            if (string.IsNullOrWhiteSpace(email) || string.IsNullOrWhiteSpace(password))
            {
                SharedSerilog.Warning("Default admin configuration is missing or incomplete. Skipping admin seeding.");
                return;
            }

            var adminUser = await _context.Users.FirstOrDefaultAsync(u => u.Email == email && !u.IsDeleted);
            if (adminUser == null)
            {
                var adminRole = await _context.Roles.FirstOrDefaultAsync(r => r.RoleCode == Roles.Admin && !r.IsDeleted);
                if (adminRole == null)
                {
                    SharedSerilog.Warning("Admin role not found. Please ensure roles are seeded first.");
                    return;
                }

                var user = new User
                {
                    Email = email.ToLower(),
                    UserName = email.ToLower(),
                    Password = Helper.HashPassword(password),
                    RoleId = adminRole.Id,
                    Active = true,
                    FullName = "Administrator",
                    CreatedAt = DateTime.UtcNow
                };

                _context.Users.Add(user);
                await _context.SaveChangesAsync();

                SharedSerilog.Information("Successfully created default admin user: {Email}", email);
            }
            else
            {
                SharedSerilog.Information("Default admin user already exists: {Email}", email);
            }
        }
        catch (Exception ex)
        {
            SharedSerilog.Error(ex, "Error seeding default admin user");
            throw new DatabaseException("Error ensuring default admin", ex);
        }
    }

    public async Task SeedVariablesAsync()
    {
        try
        {
            SharedSerilog.Information("Starting to seed default variables");

            var defaultVariables = GetDefaultVariables();
            var existingVariables = await _context.Variables.Where(v => !v.IsDeleted).ToListAsync();
            var addedCount = 0;

            foreach (var variable in defaultVariables)
            {
                if (!existingVariables.Any(v => v.VariableKey.Equals(variable.VariableKey, StringComparison.OrdinalIgnoreCase)))
                {
                    _context.Variables.Add(new Variable
                    {
                        VariableKey = variable.VariableKey.ToLower(),
                        VariableValue = variable.VariableValue,
                        VariableName = variable.VariableName,
                        VariableScope = variable.VariableScope,
                        CreatedAt = DateTime.UtcNow
                    });
                    addedCount++;
                }
            }

            if (addedCount > 0)
            {
                await _context.SaveChangesAsync();
                SharedSerilog.Information("Successfully seeded {Count} default variables", addedCount);
            }
            else
            {
                SharedSerilog.Information("All default variables already exist. No seeding needed.");
            }
        }
        catch (Exception ex)
        {
            SharedSerilog.Error(ex, "Error seeding default variables");
            throw new DatabaseException("Error ensuring default variables", ex);
        }
    }

    public async Task SeedAllDataAsync(IServiceProvider serviceProvider)
    {
        try
        {
            SharedSerilog.Information("Starting to seed all default data");

            using var scope = serviceProvider.CreateScope();
            var context = scope.ServiceProvider.GetRequiredService<IrMailSystemDbContext>();
            var config = scope.ServiceProvider.GetRequiredService<IConfiguration>();

            var seederService = new DatabaseSeederService(context, config, _logger);

            // Check configuration flags
            var initRoleStr = config.GetSection("App")["InitRole"];
            var initRole = !string.IsNullOrEmpty(initRoleStr) && bool.TryParse(initRoleStr, out var r) && r;

            var initAdminStr = config.GetSection("App")["InitAdmin"];
            var initAdmin = !string.IsNullOrEmpty(initAdminStr) && bool.TryParse(initAdminStr, out var a) && a;

            var initVarStr = config.GetSection("App")["InitVar"];
            var initVar = !string.IsNullOrEmpty(initVarStr) && bool.TryParse(initVarStr, out var v) && v;

            // Seed data based on configuration
            if (initRole) await seederService.SeedRolesAsync();
            if (initAdmin) await seederService.SeedAdminAsync();
            if (initVar) await seederService.SeedVariablesAsync();

            SharedSerilog.Information("Successfully completed seeding all default data");
        }
        catch (Exception ex)
        {
            SharedSerilog.Error(ex, "Error seeding default data");
            throw new DatabaseException("Error seeding default data", ex);
        }
    }

    private static List<Variable> GetDefaultVariables()
    {
        return new List<Variable>
        {   
            // Global variables
            new Variable { VariableKey = "company_address", VariableValue = "123 Đường A, Quận B, TP.HCM", VariableName = "Address", VariableScope = CommonConstants.Variable.Scope.Global },
            new Variable { VariableKey = "company_phone", VariableValue = "0123 456 789", VariableName = "Phone", VariableScope = CommonConstants.Variable.Scope.Global },
            new Variable { VariableKey = "company_email", VariableValue = "info@abc.com", VariableName = "Email", VariableScope = CommonConstants.Variable.Scope.Global },
            new Variable { VariableKey = "company_website", VariableValue = "https://irender.vn", VariableName = "Website", VariableScope = CommonConstants.Variable.Scope.Global },
            new Variable { VariableKey = "company_logo", VariableValue = "https://irender.vn/wp-content/uploads/2020/12/logo.png", VariableName = "Logo URL", VariableScope = CommonConstants.Variable.Scope.Global },
            new Variable { VariableKey = "company_slogan", VariableValue = "Chất lượng tạo nên thương hiệu", VariableName = "Slogan", VariableScope = CommonConstants.Variable.Scope.Global },
            new Variable { VariableKey = "company_description", VariableValue = "Công ty ABC chuyên cung cấp giải pháp", VariableName = "Description", VariableScope = CommonConstants.Variable.Scope.Global },
            
            // User variables
            new Variable { VariableKey = "user_code", VariableValue = "123456", VariableName = "User Code", VariableScope = CommonConstants.Variable.Scope.User },
            new Variable { VariableKey = "user_name", VariableValue = "nguyenvana", VariableName = "User Name", VariableScope = CommonConstants.Variable.Scope.User },
            new Variable { VariableKey = "user_email", VariableValue = "lenguyetha12@gmail.com", VariableName = "Email", VariableScope = CommonConstants.Variable.Scope.User },
            new Variable { VariableKey = "user_fullname", VariableValue = "Nguyễn Văn A", VariableName = "Full Name", VariableScope = CommonConstants.Variable.Scope.User },
            new Variable { VariableKey = "user_firstname", VariableValue = "Nguyễn", VariableName = "First Name", VariableScope = CommonConstants.Variable.Scope.User },
            new Variable { VariableKey = "user_lastname", VariableValue = "Văn A", VariableName = "Last Name", VariableScope = CommonConstants.Variable.Scope.User },
            new Variable { VariableKey = "user_phone", VariableValue = "0987 654 321", VariableName = "Phone", VariableScope = CommonConstants.Variable.Scope.User },
            new Variable { VariableKey = "user_role", VariableValue = "Customer", VariableName = "User Role", VariableScope = CommonConstants.Variable.Scope.User },
            new Variable { VariableKey = "user_status", VariableValue = "1", VariableName = "Status", VariableScope = CommonConstants.Variable.Scope.User },
            new Variable { VariableKey = "user_nationality", VariableValue = "Vietnam", VariableName = "Nationality", VariableScope = CommonConstants.Variable.Scope.User },
            new Variable { VariableKey = "user_type", VariableValue = "Premium", VariableName = "User Type", VariableScope = CommonConstants.Variable.Scope.User },
            new Variable { VariableKey = "user_address", VariableValue = "456 Đường B, Quận C, TP.HCM", VariableName = "Address", VariableScope = CommonConstants.Variable.Scope.User },
            new Variable { VariableKey = "user_birthday", VariableValue = "1990-01-15", VariableName = "Birthday", VariableScope = CommonConstants.Variable.Scope.User },
            new Variable { VariableKey = "user_photo", VariableValue = "https://example.com/photo.jpg", VariableName = "Photo", VariableScope = CommonConstants.Variable.Scope.User },
            new Variable { VariableKey = "user_profilephoto", VariableValue = "https://example.com/profile.jpg", VariableName = "Profile Photo", VariableScope = CommonConstants.Variable.Scope.User },
            new Variable { VariableKey = "user_introduction", VariableValue = "Giới thiệu về người dùng", VariableName = "Introduction", VariableScope = CommonConstants.Variable.Scope.User },
            new Variable { VariableKey = "user_region", VariableValue = "Ho Chi Minh City", VariableName = "Region", VariableScope = CommonConstants.Variable.Scope.User }
        };
    }
}