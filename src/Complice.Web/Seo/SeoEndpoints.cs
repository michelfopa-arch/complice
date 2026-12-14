using System.Text;
using System.Xml.Linq;
using Complice.Core.Guides;
using Complice.Core.News;
using Complice.Core.Rules;
using Complice.Web.Localization;

namespace Complice.Web.Seo;

/// <summary>robots.txt and sitemap.xml for the province the request's domain names (customers come from search).</summary>
public static class SeoEndpoints
{
    private static readonly XNamespace Sitemap = "http://www.sitemaps.org/schemas/sitemap/0.9";
    private static readonly XNamespace Xhtml = "http://www.w3.org/1999/xhtml";

    public static void MapSeo(this WebApplication app)
    {
        app.MapGet("/robots.txt", (HttpContext context) =>
        {
            var text = new StringBuilder("User-agent: *\n");
            foreach (var language in Cultures.Supported)
                foreach (var area in new[] { "app", "account", "sign", "news/subscribe", "news/confirm", "news/unsubscribe", "suggest-a-question", "email-preferences", "admin" })
                    text.Append($"Disallow: /{language}/{area}\n");
            text.Append("Disallow: /calendar/\n");
            text.Append($"Sitemap: {Origin(context)}/sitemap.xml\n");
            return Results.Text(text.ToString(), "text/plain");
        });

        app.MapGet("/sitemap.xml", async (HttpContext context, ObligationData obligations, GuideLibrary guides, NewsLibrary news) =>
        {
            var jurisdiction = RequestJurisdiction.Get(context);
            var list = await obligations.PublicListAsync(jurisdiction, cancellationToken: context.RequestAborted);

            var paths = new List<string> { "", "/obligations", "/tools/which-rules-apply", "/terms", "/privacy", "/disclaimer", "/help", "/help/where-to-get-a-person", "/for-business-support", "/for-accountants", "/pricing" };
            if (jurisdiction == "ON")
                paths.AddRange(["/tools", "/tools/job-posting-checker", "/tools/termination-pay-calculator", "/tools/vacation-pay-calculator", "/tools/public-holiday-pay-calculator", "/guides"]);
            else if (jurisdiction == "QC")
                paths.AddRange(["/tools", "/tools/quebec-termination-notice-calculator", "/tools/quebec-vacation-pay-calculator", "/tools/quebec-statutory-holiday-pay-calculator", "/guides"]);
            paths.AddRange(list.Select(o => "/obligations/" + o.Slug));

            // Each page as its path per language: the same for most pages, a slug per language for guides (AD-15).
            var pages = paths.Select(p => (Func<string, string>)(_ => p)).ToList();
            pages.AddRange(guides.For(jurisdiction).Select(g => (Func<string, string>)(language => "/guides/" + g.SlugFor(language))));
            var items = news.For(jurisdiction);
            if (items.Count > 0)
            {
                pages.Add(_ => "/news");
                pages.AddRange(items.Select(i => (Func<string, string>)(language => "/news/" + i.SlugFor(language))));
            }

            var origin = Origin(context);
            var urls = pages.SelectMany(path => Cultures.Supported.Select(language =>
                new XElement(Sitemap + "url",
                    new XElement(Sitemap + "loc", $"{origin}/{language}{path(language)}"),
                    Cultures.Supported.Select(other => new XElement(Xhtml + "link",
                        new XAttribute("rel", "alternate"),
                        new XAttribute("hreflang", $"{other}-CA"),
                        new XAttribute("href", $"{origin}/{other}{path(other)}"))))));

            var document = new XDocument(new XDeclaration("1.0", "utf-8", null), new XElement(Sitemap + "urlset",
                new XAttribute(XNamespace.Xmlns + "xhtml", Xhtml), urls));
            return Results.Text(document.Declaration + document.ToString(SaveOptions.DisableFormatting), "application/xml", Encoding.UTF8);
        });
    }

    private static string Origin(HttpContext context) => $"{context.Request.Scheme}://{context.Request.Host}";
}
