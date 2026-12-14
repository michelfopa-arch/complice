using System.Text;
using Complice.Core.Jurisdictions;

namespace Complice.Core.Seo;

/// <summary>Seo:NoIndex: true while the site is private (scripts/azure-provision.ps1); false from the public launch.</summary>
public sealed class SeoOptions
{
    public const string SectionName = "Seo";
    public bool NoIndex { get; set; }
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
