using System.Security.Cryptography;
using System.Text;
using System.Text.RegularExpressions;

namespace Complice.Core.Monitoring;

/// <summary>
/// The short code the error page shows for a crash (roadmap #43), for example "E-7F3A2C": the same exception thrown by
/// the same method always gives the same code, so a person can quote it and the admin page finds the logged error.
/// </summary>
public static partial class ErrorReference
{
    [GeneratedRegex("^E-[0-9A-F]{6}$")]
    private static partial Regex Pattern();

    /// <summary>The code for an exception type and the method that threw; null without an exception.</summary>
    public static string? Code(string? exceptionType, string? site) =>
        exceptionType is null
            ? null
            : "E-" + Convert.ToHexString(SHA256.HashData(Encoding.UTF8.GetBytes($"{exceptionType}|{site}")))[..6];

    /// <summary>The code of a crash, from its innermost exception, as the error log records it.</summary>
    public static string? Of(Exception? exception)
    {
        var root = exception?.GetBaseException();
        return root is null ? null : Code(root.GetType().FullName, Site(root));
    }

    /// <summary>The method that threw, "Namespace.Type.Method".</summary>
    public static string? Site(Exception root) =>
        root.TargetSite is { } method ? $"{method.DeclaringType?.FullName}.{method.Name}" : null;

    /// <summary>The code as typed by a person (any case, spaces around), or null when it is not one.</summary>
    public static string? Normalize(string? input) =>
        input?.Trim().ToUpperInvariant() is { } code && Pattern().IsMatch(code) ? code : null;
}
