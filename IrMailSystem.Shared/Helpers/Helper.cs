using System.Net;
using System.Security.Cryptography;
using System.Text;
using IrMailSystem.Shared.Constants;
using IrMailSystem.Shared.Models;

namespace IrMailSystem.Shared.Helpers;

public static class Helper
{
    private const int SaltSize = 16;
    private const int KeySize = 32;
    private const int Iterations = 100_000;

    public static string HashPassword(string password)
    {
        if (password == null) throw new ArgumentNullException(nameof(password));

        using var rng = RandomNumberGenerator.Create();
        var salt = new byte[SaltSize];
        rng.GetBytes(salt);

        using var deriveBytes = new Rfc2898DeriveBytes(password, salt, Iterations, HashAlgorithmName.SHA256);
        var key = deriveBytes.GetBytes(KeySize);

        var saltB64 = Convert.ToBase64String(salt);
        var keyB64 = Convert.ToBase64String(key);

        return $"{Iterations}:{saltB64}:{keyB64}";
    }

    public static bool VerifyPassword(string password, string hashed)
    {
        if (password == null) throw new ArgumentNullException(nameof(password));
        if (hashed == null) throw new ArgumentNullException(nameof(hashed));

        // New format: iterations:salt:hash (PBKDF2). If the stored hash doesn't match the format,
        // fall back to legacy SHA256(base64) verification to remain compatible with older DB entries.
        // Detect new format by presence of two ':' separators.
        var parts = hashed.Split(':');
        if (parts.Length == 3 && int.TryParse(parts[0], out var iterations))
        {
            var salt = Convert.FromBase64String(parts[1]);
            var expectedKey = Convert.FromBase64String(parts[2]);

            using var deriveBytes = new Rfc2898DeriveBytes(password, salt, iterations, HashAlgorithmName.SHA256);
            var key = deriveBytes.GetBytes(expectedKey.Length);

            return CryptographicOperations.FixedTimeEquals(key, expectedKey);
        }

        // Legacy format: simple SHA256 hash stored as Base64 string. Verify by computing SHA256(password)
        // and comparing in constant time.
        try
        {
            using var sha = SHA256.Create();
            var computed = sha.ComputeHash(Encoding.UTF8.GetBytes(password));
            var computedB64 = Convert.ToBase64String(computed);
            var expectedB64 = hashed.Trim();
            var computedBytes = Encoding.UTF8.GetBytes(computedB64);
            var expectedBytes = Encoding.UTF8.GetBytes(expectedB64);
            return CryptographicOperations.FixedTimeEquals(computedBytes, expectedBytes);
        }
        catch
        {
            return false;
        }
    }

    public static BaseResponse<T> CreateSuccessResponse<T>(T data, string messageCode = MessageCodes.Common.Success, string? message = null)
    {
        return new BaseResponse<T>
        {
            Success = true,
            Data = data,
            MessageCode = messageCode,
            Message = message

        };
    }

    public static BaseResponse<T> CreateErrorResponse<T>(string message, HttpStatusCode statusCode = HttpStatusCode.InternalServerError)
    {
        return new BaseResponse<T>
        {
            Success = false,
            Message = message,
            Code = (int)statusCode
        };
    }
}