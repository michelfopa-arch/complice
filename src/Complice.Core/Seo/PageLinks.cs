namespace Complice.Core.Seo;

/// <summary>One &lt;link rel="alternate" hreflang="…"&gt;.</summary>
public sealed record Alternate(string HrefLang, string Href);

/// <summary>
/// The canonical address and the language alternates of a public page. Every address is on the page's own province
/// domain: a Québec page never names an Ontario address, and the other way around.
/// </summary>
public sealed record PageLinks(string Canonical, IReadOnlyList<Alternate> Alternates)
{
    /// <param name="origin">The province site's address (SeoRules.Origin), e.g. "https://complicequebec.ca".</param>
    /// <param name="path">The request path, e.g. "/fr/guides/paie-de-vacances"; the query string is never part of it.</param>
    /// <param name="alternatePath">The same page in the other language when its path differs (guides and news have a
    /// slug per language); otherwise the language prefix is swapped.</param>
    public static PageLinks For(string origin, string jurisdiction, string language, string path, string? alternatePath = null)
    {
        origin = origin.TrimEnd('/');
        var own = Clean(path);
        var other = language == "fr" ? "en" : "fr";
        var otherPath = Clean(alternatePath ?? SeoRules.SwapLanguage(own, other));
        var paths = new Dictionary<string, string> { [language] = own, [other] = otherPath };
        var alternates = SeoRules.Languages
            .Select(l => new Alternate($"{l}-CA", origin + paths[l]))
            .Append(new Alternate("x-default", origin + paths[SeoRules.XDefaultLanguage(jurisdiction)]))
            .ToList();
        return new PageLinks(origin + own, alternates);
    }

    /// <summary>Lowercase (routes are lowercase), no query string, no trailing slash except none at all.</summary>
    private static string Clean(string path)
    {
        var p = path.Split('?', '#')[0].ToLowerInvariant();
        return p.Length > 1 ? p.TrimEnd('/') : p;
    }
}
