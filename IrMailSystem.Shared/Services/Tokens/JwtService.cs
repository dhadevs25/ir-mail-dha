using IrMailSystem.Shared.Entities.Users;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.Logging;
using IrMailSystem.Shared.Extensions;
using Microsoft.IdentityModel.Tokens;
using System.IdentityModel.Tokens.Jwt;
using System.Security.Claims;
using System.Text;

namespace IrMailSystem.Shared.Services.Tokens;

public interface IJwtService
{

    string GenerateToken(User user);
    System.Security.Claims.ClaimsPrincipal? ValidateToken(string token);
    int? GetUserIdFromToken(string token);
}
public class JwtService : IJwtService
{
    private const int DefaultJwtExpirationMinutes = 120;

    private readonly IConfiguration _configuration;
    private readonly ILogger<JwtService> _logger;

    public JwtService(IConfiguration configuration, ILogger<JwtService> logger)
    {
        _configuration = configuration ?? throw new ArgumentNullException(nameof(configuration));
        _logger = logger ?? throw new ArgumentNullException(nameof(logger));
    }

    public string GenerateToken(User user)
    {
        if (user == null)
            throw new ArgumentNullException(nameof(user));

        try
        {
            var jwtSettings = _configuration.GetSection("Jwt");
            var key = GetJwtSecurityKey(jwtSettings);
            var credentials = new SigningCredentials(key, SecurityAlgorithms.HmacSha256);
            var expirationTime = GetJwtExpirationTime(jwtSettings);
            var claims = CreateUserClaims(user);

            var token = new JwtSecurityToken(
                issuer: jwtSettings["Issuer"],
                audience: jwtSettings["Audience"],
                claims: claims,
                expires: expirationTime,
                signingCredentials: credentials
            );

            var tokenString = new JwtSecurityTokenHandler().WriteToken(token);
            SharedSerilog.Information("JWT token generated successfully for user {UserId}", user.Id);

            return tokenString;
        }
        catch (Exception ex)
        {
            SharedSerilog.Error(ex, "Error generating JWT token for user {UserId}", user.Id);
            throw;
        }
    }

    public ClaimsPrincipal? ValidateToken(string token)
    {
        if (string.IsNullOrEmpty(token))
            return null;

        try
        {
            var jwtSettings = _configuration.GetSection("Jwt");
            var key = GetJwtSecurityKey(jwtSettings);

            var tokenHandler = new JwtSecurityTokenHandler();
            var validationParameters = new TokenValidationParameters
            {
                ValidateIssuerSigningKey = true,
                IssuerSigningKey = key,
                ValidateIssuer = true,
                ValidIssuer = jwtSettings["Issuer"],
                ValidateAudience = true,
                ValidAudience = jwtSettings["Audience"],
                ValidateLifetime = true,
                ClockSkew = TimeSpan.Zero
            };

            var principal = tokenHandler.ValidateToken(token, validationParameters, out SecurityToken validatedToken);
            return principal;
        }
        catch (Exception ex)
        {
            SharedSerilog.Warning(ex, "Invalid JWT token validation attempt");
            return null;
        }
    }

    public int? GetUserIdFromToken(string token)
    {
        var principal = ValidateToken(token);
        if (principal == null)
            return null;

        var userIdClaim = principal.FindFirst("UserId");
        if (userIdClaim != null && int.TryParse(userIdClaim.Value, out var userId))
        {
            return userId;
        }

        return null;
    }

    private static SymmetricSecurityKey GetJwtSecurityKey(IConfigurationSection jwtSettings)
    {
        var keyString = jwtSettings["Key"] ?? throw new InvalidOperationException("JWT key is not configured");
        return new SymmetricSecurityKey(Encoding.UTF8.GetBytes(keyString));
    }

    private static DateTime GetJwtExpirationTime(IConfigurationSection jwtSettings)
    {
        var expirationMinutes = int.TryParse(jwtSettings["ExpireMinutes"], out var minutes)
            ? minutes
            : DefaultJwtExpirationMinutes;

        return DateTime.UtcNow.AddMinutes(expirationMinutes);
    }

    private static IEnumerable<Claim> CreateUserClaims(User user)
    {
        return new[]
        {
            new Claim(JwtRegisteredClaimNames.Sub, user.UserName ?? string.Empty),
            new Claim(JwtRegisteredClaimNames.Email, user.Email),
            new Claim("UserId", user.Id.ToString()),
            new Claim(JwtRegisteredClaimNames.Jti, Guid.NewGuid().ToString())
        };
    }
}