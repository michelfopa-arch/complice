using System.Globalization;
using System.Xml.Linq;
using Complice.Core.Guides;
using Complice.Core.News;

namespace Complice.Core.Seo;

/// <summary>One public page in both languages: its path after "/en" and after "/fr" ("" for home), and when it last changed.</summary>
public sealed record SitemapPage(string PathEn, string PathFr, DateOnly? LastModified = null)
{
    public SitemapPage(string path, DateOnly? lastModified = null) : this(path, path, lastModified) { }

    public string PathFor(string language) => language == "fr" ? PathFr : PathEn;
}

/// <summary>A public rule page: its slug and, when known, the date its current version took effect.</summary>
public sealed record SitemapRule(string Slug, DateOnly? LastModified = null);

/// <summary>
/// sitemap.xml for one province's site: only that province's public pages, each in English and French, with the
/// hreflang links between them on the same domain (docs/seo/technical-audit-2026-12.md).
/// </summary>
public static class Sitemap
{
    public static readonly XNamespace Ns = "http://www.sitemaps.org/schemas/sitemap/0.9";
    public static readonly XNamespace Xhtml = "http://www.w3.org/1999/xhtml";

    /// <summary>The address of each free tool page (PublicTools), as its @page directive gives it.</summary>
    public static readonly IReadOnlyDictionary<string, string> ToolPaths = new Dictionary<string, string>
    {
        [PublicTools.Quiz] = "/tools/which-rules-apply",
        ["/Tools/JobPostingChecker"] = "/tools/job-posting-checker",
        ["/Tools/TerminationPay"] = "/tools/termination-pay-calculator",
        ["/Tools/VacationPay"] = "/tools/vacation-pay-calculator",
        ["/Tools/HolidayPay"] = "/tools/public-holiday-pay-calculator",
        ["/Tools/QuebecTerminationNotice"] = "/tools/quebec-termination-notice-calculator",
        ["/Tools/QuebecVacationPay"] = "/tools/quebec-vacation-pay-calculator",
        ["/Tools/QuebecHolidayPay"] = "/tools/quebec-statutory-holiday-pay-calculator",
    };

    /// <summary>Public pages every province's site has, besides tools, guides, rules and news.</summary>
    public static readonly string[] CommonPaths =
    [
        "", "/obligations", "/tools", "/guides", "/pricing", "/help", "/help/where-to-get-a-person", "/for-accountants",
        "/for-business-support",
    ];

    public static readonly string[] LegalPaths = ["/terms", "/privacy", "/disclaimer", "/information-security", "/data-retention"];

    /// <summary>The public pages of a province's site.</summary>
    public static IReadOnlyList<SitemapPage> Pages(
        string jurisdiction, IEnumerable<SitemapRule> rules, GuideLibrary guides, NewsLibrary news, DateOnly? legalUpdated = null)
    {
        var provinceGuides = guides.For(jurisdiction);
        var items = news.For(jurisdiction);
        var pages = new List<SitemapPage>();
        foreach (var path in CommonPaths)
            pages.Add(new SitemapPage(path, path == "/guides" && provinceGuides.Count > 0 ? provinceGuides.Max(g => g.Updated) : null));
        pages.AddRange(LegalPaths.Select(p => new SitemapPage(p, legalUpdated)));
        pages.AddRange(PublicTools.For(jurisdiction).Select(t => new SitemapPage(ToolPaths[t.Page])));
        pages.AddRange(rules.Select(r => new SitemapPage("/obligations/" + r.Slug, r.LastModified)));
        pages.AddRange(provinceGuides.Select(g => new SitemapPage("/guides/" + g.Slug, "/guides/" + g.SlugFr, g.Updated)));
        // The user guide: the same tasks on both sites, each with the province's own wording and screenshots.
        pages.Add(new SitemapPage(UserGuide.ContentsPath("en"), UserGuide.ContentsPath("fr")));
        pages.AddRange(UserGuide.Pages.Select(p => new SitemapPage(UserGuide.PathFor(p, "en"), UserGuide.PathFor(p, "fr"))));
        if (items.Count > 0)
        {
            pages.Add(new SitemapPage("/news", items.Max(i => i.Published)));
            pages.AddRange(items.Select(i => new SitemapPage("/news/" + i.Slug, "/news/" + i.SlugFr, i.Published)));
        }
        return pages;
    }

    /// <summary>The pilot page: left out of the public sitemap (the programme lasts a few weeks), listed when allowed.</summary>
    public const string PilotPath = "/pilot";

    /// <summary>
    /// While the site is private, only the pages of the allowed groups (Seo:IndexAllowList), so the sitemap never names
    /// a page that says noindex. The pilot page joins when its group is allowed.
    /// </summary>
    public static IReadOnlyList<SitemapPage> OnlyGroups(IEnumerable<SitemapPage> pages, IReadOnlyCollection<string> groups) =>
        pages.Append(new SitemapPage(PilotPath))
            .Where(p => SeoRules.IsInGroups(groups, "/en" + p.PathEn) && SeoRules.IsInGroups(groups, "/fr" + p.PathFr))
            .DistinctBy(p => p.PathEn)
            .ToList();

    /// <summary>The XML: one &lt;url&gt; per page and language, each with its fr-CA, en-CA and x-default alternates.</summary>
    public static XDocument Build(string origin, string jurisdiction, IEnumerable<SitemapPage> pages)
    {
        origin = origin.TrimEnd('/');
        var xDefault = SeoRules.XDefaultLanguage(jurisdiction);
        string Url(SitemapPage page, string language) => $"{origin}/{language}{page.PathFor(language)}";

        var urls = pages.SelectMany(page => SeoRules.Languages.Select(language =>
        {
            var url = new XElement(Ns + "url", new XElement(Ns + "loc", Url(page, language)));
            if (page.LastModified is { } changed)
                url.Add(new XElement(Ns + "lastmod", changed.ToString("yyyy-MM-dd", CultureInfo.InvariantCulture)));
            foreach (var other in SeoRules.Languages)
                url.Add(Alternate($"{other}-CA", Url(page, other)));
            url.Add(Alternate("x-default", Url(page, xDefault)));
            return url;
        }));

        return new XDocument(new XDeclaration("1.0", "utf-8", null),
            new XElement(Ns + "urlset", new XAttribute(XNamespace.Xmlns + "xhtml", Xhtml), urls));
    }

    private static XElement Alternate(string hreflang, string href) => new(Xhtml + "link",
        new XAttribute("rel", "alternate"), new XAttribute("hreflang", hreflang), new XAttribute("href", href));
}
