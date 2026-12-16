using System.Text;
using Complice.Core.Jurisdictions;

namespace Complice.Core.Seo;

/// <summary>Seo:NoIndex: true while the site is private (scripts/azure-provision.ps1); false from the public launch.</summary>
public sealed class SeoOptions
{
    public const string SectionName = "Seo";
    public bool NoIndex { get; set; }

    /// <summary>
    /// Seo:IndexAllowList:{province}: while the site is private (NoIndex), the page groups (SeoRules.IndexGroups) of that
    /// province's site that search engines may list anyway, comma-separated: "home,pilot,guides". Empty by default, so
    /// a private site stays wholly private. On Azure: app setting Seo__IndexAllowList__QC (docs/seo/search-console.md).
    /// Ignored once the site is public (NoIndex false): every public page is then listed.
    /// </summary>
    public Dictionary<string, string> IndexAllowList { get; set; } = new(StringComparer.OrdinalIgnoreCase);

    /// <summary>The groups listed for a province, lowercase, without blanks.</summary>
    public IReadOnlyList<string> AllowedGroups(string jurisdiction) =>
        IndexAllowList.TryGetValue(jurisdiction, out var list) && !string.IsNullOrWhiteSpace(list)
            ? list.Split([',', ';', ' '], StringSplitOptions.RemoveEmptyEntries).Select(g => g.ToLowerInvariant()).Distinct().ToList()
            : [];
}

/// <summary>
/// What search engines may see (docs/seo/technical-audit-2026-12.md). Search is Complice's only way to find customers,
/// so the public pages of each province's site are listed on that site only, and nothing private is ever listed.
/// </summary>
public static class SeoRules
{
    public static readonly string[] Languages = ["en", "fr"];

    /// <summary>
    /// Areas under /{language}/ that are never listed: the signed-in app, sign-in and account pages, the employee
    /// signing links, email links with a token, forms that only make sense after a click, the error page.
    /// </summary>
    public static readonly string[] PrivateAreas =
    [
        "app", "admin", "account", "sign", "email-preferences", "news/subscribe", "news/confirm", "news/unsubscribe",
        "suggest-a-question", "error", "closed-download",
    ];

    /// <summary>
    /// Private areas robots.txt also closes to crawlers: pages behind sign-in and links that carry a token (a crawler
    /// must never open a confirmation link). The others (sign-in, newsletter form, suggest a question) stay open to
    /// crawling on purpose, so search engines read their noindex instead of listing the bare address.
    /// </summary>
    public static readonly string[] BlockedAreas = ["app", "admin", "sign", "email-preferences", "news/confirm", "news/unsubscribe", "closed-download"];

    /// <summary>True for an address that must never be listed, whatever the page says.</summary>
    public static bool IsPrivatePath(string? path)
    {
        if (string.IsNullOrEmpty(path)) return false;
        var p = path.ToLowerInvariant();
        if (p.StartsWith("/calendar/", StringComparison.Ordinal) || p == "/error") return true;
        foreach (var language in Languages)
            foreach (var area in PrivateAreas)
            {
                var prefix = $"/{language}/{area}";
                if (p == prefix || p.StartsWith(prefix + "/", StringComparison.Ordinal)) return true;
            }
        return false;
    }

    /// <summary>
    /// A site may be listed only when the setting allows it and the request came on one of the province domains in
    /// Jurisdictions:Hosts. Any other address (the azurewebsites.net name, an IP) is never listed, launch or not.
    /// </summary>
    public static bool IsPublicHost(SeoOptions seo, JurisdictionOptions jurisdictions, string host) =>
        !seo.NoIndex && jurisdictions.Hosts.ContainsKey(host);

    /// <summary>
    /// Page groups for Seo:IndexAllowList: each is a list of paths after the language prefix ("" is the home page);
    /// a path ending in "/*" also covers every page under it. Same paths in English and French, except the user guide.
    /// </summary>
    public static readonly IReadOnlyDictionary<string, string[]> IndexGroups = new Dictionary<string, string[]>(StringComparer.OrdinalIgnoreCase)
    {
        ["home"] = [""],
        ["pilot"] = ["/pilot"],
        ["guides"] = ["/guides", "/guides/*"],
        // The free calculators and the quiz (/tools/which-rules-apply).
        ["tools"] = ["/tools", "/tools/*"],
        ["pricing"] = ["/pricing"],
        ["accountants"] = ["/for-accountants"],
        ["business-support"] = ["/for-business-support"],
        ["user-guide"] = ["/user-guide", "/user-guide/*", "/guide-utilisation", "/guide-utilisation/*"],
        ["obligations"] = ["/obligations", "/obligations/*"],
        ["help"] = ["/help", "/help/*"],
        ["news"] = ["/news", "/news/*"],
        ["legal"] = ["/terms", "/privacy", "/disclaimer", "/information-security", "/data-retention"],
    };

    /// <summary>Names in Seo:IndexAllowList that are not a group (a typo opens nothing): said as a warning at start.</summary>
    public static IReadOnlyList<string> UnknownGroups(SeoOptions seo) =>
        seo.IndexAllowList.Keys.SelectMany(seo.AllowedGroups).Where(g => !IndexGroups.ContainsKey(g)).Distinct().ToList();

    /// <summary>True when the path ("/fr/guides/x", "/en", "/") is a page of one of the groups. Private paths never are.</summary>
    public static bool IsInGroups(IReadOnlyCollection<string> groups, string? path)
    {
        if (groups.Count == 0 || string.IsNullOrEmpty(path) || IsPrivatePath(path)) return false;
        var p = path.Split('?', '#')[0].ToLowerInvariant();
        if (p.Length > 1) p = p.TrimEnd('/');
        string rest;
        if (p == "/") rest = "";
        else
        {
            var language = Languages.FirstOrDefault(l => p == "/" + l || p.StartsWith($"/{l}/", StringComparison.Ordinal));
            if (language is null) return false;
            rest = p[(language.Length + 1)..];
        }
        foreach (var group in groups)
        {
            if (!IndexGroups.TryGetValue(group, out var patterns)) continue;
            foreach (var pattern in patterns)
            {
                var matches = pattern.EndsWith("/*", StringComparison.Ordinal)
                    ? rest.Length > pattern.Length - 1 && rest.StartsWith(pattern[..^1], StringComparison.Ordinal)
                    : rest == pattern;
                if (matches) return true;
            }
        }
        return false;
    }

    /// <summary>
    /// A private site (Seo:NoIndex) on a province domain whose Seo:IndexAllowList names groups: those pages may be
    /// listed before the launch; every other page stays noindex. The other province's domain is not affected.
    /// </summary>
    public static bool IsPartlyOpenHost(SeoOptions seo, JurisdictionOptions jurisdictions, string host) =>
        seo.NoIndex && jurisdictions.Hosts.TryGetValue(host, out var jurisdiction) && seo.AllowedGroups(jurisdiction).Count > 0;

    /// <summary>
    /// May search engines list this page? Never a private path, never on an address that is not a province domain;
    /// on a public site every other page; on a private site only the pages of the province's Seo:IndexAllowList.
    /// </summary>
    public static bool IsIndexable(SeoOptions seo, JurisdictionOptions jurisdictions, string host, string? path)
    {
        if (IsPrivatePath(path) || !jurisdictions.Hosts.TryGetValue(host, out var jurisdiction)) return false;
        return !seo.NoIndex || IsInGroups(seo.AllowedGroups(jurisdiction), path);
    }

    /// <summary>The files written for crawlers. They are not pages: never an X-Robots-Tag on them (on the sitemap it makes
    /// Search Console say "couldn't fetch"), and they answer HEAD as well as GET (some crawlers ask HEAD first).</summary>
    public static readonly string[] CrawlerFiles = ["/robots.txt", "/sitemap.xml"];

    public static readonly string[] CrawlerFileMethods = ["GET", "HEAD"];

    public static bool IsCrawlerFile(string? path) =>
        path is not null && CrawlerFiles.Contains(path, StringComparer.OrdinalIgnoreCase);

    /// <summary>The X-Robots-Tag value for a response, or null for none: "noindex, nofollow" on every page that may not
    /// be listed (IsIndexable), never on robots.txt and sitemap.xml.</summary>
    public static string? RobotsHeader(SeoOptions seo, JurisdictionOptions jurisdictions, string host, string? path) =>
        IsCrawlerFile(path) || IsIndexable(seo, jurisdictions, host, path) ? null : "noindex, nofollow";

    /// <summary>The province site's own address (Jurisdictions:BaseUrls), else the address the request came on.</summary>
    public static string Origin(JurisdictionOptions jurisdictions, string jurisdiction, string requestOrigin) =>
        (jurisdictions.BaseUrls.TryGetValue(jurisdiction, out var baseUrl) && !string.IsNullOrWhiteSpace(baseUrl) ? baseUrl : requestOrigin)
        .TrimEnd('/');

    /// <summary>
    /// The language of hreflang="x-default", for a visitor whose language is neither: French on the Québec site
    /// (French is the language of Québec, Charter of the French language; the site opens in French), English on Ontario's.
    /// </summary>
    public static string XDefaultLanguage(string jurisdiction) => jurisdiction == "QC" ? "fr" : "en";

    /// <summary>"Complice Québec" or "Complice Ontario": the site's name (og:site_name, Organization, WebSite).</summary>
    public static string SiteName(string jurisdiction) => jurisdiction switch
    {
        "QC" => "Complice Québec",
        "ON" => "Complice Ontario",
        _ => "Complice",
    };

    /// <summary>The province name in the page's language, for structured data.</summary>
    public static string ProvinceName(string jurisdiction) => jurisdiction == "QC" ? "Québec" : "Ontario";

    /// <summary>"/en/guides/vacation-pay" → "/fr/guides/paie-de-vacances": the path with the other language prefix.</summary>
    public static string SwapLanguage(string path, string language)
    {
        var rest = path.Length >= 3 && Languages.Any(l => path.StartsWith($"/{l}", StringComparison.OrdinalIgnoreCase)
            && (path.Length == 3 || path[3] == '/')) ? path[3..] : "";
        return $"/{language}{rest}";
    }

    /// <summary>
    /// robots.txt. A private site (or another host) closes everything and names no sitemap; the public site closes the
    /// signed-in and token areas and names its own sitemap.
    /// </summary>
    public static string RobotsTxt(bool isPublic, string origin)
    {
        var text = new StringBuilder("User-agent: *\n");
        if (!isPublic) return text.Append("Disallow: /\n").ToString();
        foreach (var language in Languages)
            foreach (var area in BlockedAreas)
                text.Append($"Disallow: /{language}/{area}\n");
        text.Append("Disallow: /calendar/\n");
        text.Append($"\nSitemap: {origin}/sitemap.xml\n");
        return text.ToString();
    }

    public const int MaxDescription = 160;
    public const int MaxTitle = 60;

    /// <summary>The meta description: whole when it fits in 160 characters, else cut at a word with "…".</summary>
    public static string? MetaDescription(string? text)
    {
        if (string.IsNullOrWhiteSpace(text)) return null;
        text = string.Join(' ', text.Split((char[]?)null, StringSplitOptions.RemoveEmptyEntries));
        if (text.Length <= MaxDescription) return text;
        var cut = text[..(MaxDescription - 1)];
        var space = cut.LastIndexOf(' ');
        if (space > MaxDescription / 2) cut = cut[..space];
        return cut.TrimEnd(' ', ',', ';', ':', '.', '-') + "…";
    }

    /// <summary>
    /// The &lt;title&gt;: "Page · Complice" when that fits in about 60 characters (what results show), else the page title
    /// alone, so the words that matter are not cut off.
    /// </summary>
    public static string PageTitle(string? title)
    {
        if (string.IsNullOrWhiteSpace(title)) return "Complice";
        if (title.StartsWith("Complice", StringComparison.Ordinal)) return title;
        var full = $"{title} · Complice";
        return full.Length <= MaxTitle + 5 ? full : title;
    }
}
