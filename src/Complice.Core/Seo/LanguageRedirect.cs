namespace Complice.Core.Seo;

/// <summary>
/// Where a page address typed without its language goes: "/pilot" becomes "/fr/pilot" for a French visitor. Null when
/// the address already starts with a language, names a file, or is not a page address.
/// </summary>
public static class LanguageRedirect
{
    public static string? For(string? path, string language)
    {
        if (string.IsNullOrEmpty(path) || path == "/" || path.Length > 200 || language is not ("en" or "fr")) return null;
        var segments = path.Split('/', StringSplitOptions.RemoveEmptyEntries);
        if (segments.Length == 0 || segments[0].ToLowerInvariant() is "en" or "fr") return null;
        if (segments[^1].Contains('.') || segments.Any(s => s.StartsWith('_'))) return null;
        if (segments[0] is "health" or "stripe" or "error" or "deploy-status") return null;
        return "/" + language + "/" + string.Join('/', segments);
    }
}
