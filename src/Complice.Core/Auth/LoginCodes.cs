using System.Net.Mail;
using System.Security.Cryptography;
using System.Text;

namespace Complice.Core.Auth;

/// <summary>Generates and hashes sign-in codes and link tokens (AD-11). Only hashes reach the database.</summary>
public static class LoginCodes
{
    /// <summary>A random 6-digit code, for example "042917".</summary>
    public static string GenerateCode() => RandomNumberGenerator.GetInt32(0, 1_000_000).ToString("D6");

    /// <summary>A random URL-safe token for the emailed link (256 bits).</summary>
    public static string GenerateLinkToken() => Base64Url(RandomNumberGenerator.GetBytes(32));

    /// <summary>Hash of "email|code": the same code for two people gives two different hashes.</summary>
    public static byte[] HashCode(string normalizedEmail, string code) =>
        SHA256.HashData(Encoding.UTF8.GetBytes($"{normalizedEmail}|{code.Trim()}"));

    public static byte[] HashLinkToken(string token) => SHA256.HashData(Encoding.UTF8.GetBytes(token));

    /// <summary>Trims and lowercases an email address; false when it is not a valid address.</summary>
    public static bool TryNormalizeEmail(string? input, out string email)
    {
        email = (input ?? "").Trim().ToLowerInvariant();
        if (email.Length is 0 or > 256 || !MailAddress.TryCreate(email, out var parsed) || parsed.Address != email)
        {
            email = "";
            return false;
        }
        return true;
    }

    private static string Base64Url(byte[] bytes) =>
        Convert.ToBase64String(bytes).TrimEnd('=').Replace('+', '-').Replace('/', '_');
}
