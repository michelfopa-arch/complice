using System.Text;
using Complice.Core.Guides;
using Complice.Core.Jurisdictions;
using Complice.Core.News;
using Complice.Core.Rules;
using Complice.Core.Seo;

namespace Complice.Web.Seo;

/// <summary>
/// robots.txt and sitemap.xml for the province the request's domain names (customers come from search). While the site
/// is private (Seo:NoIndex) or on an address that is not a province domain, robots.txt closes everything and there is
/// no sitemap: the same setting opens both at the public launch (docs/seo/search-console.md). Before the launch,
/// Seo:IndexAllowList may open some page groups of one province's site: its sitemap then lists only those pages.
/// </summary>
public static class SeoEndpoints
{
    public static void MapSeo(this WebApplication app)
    {
        // GET and HEAD (SeoRules.CrawlerFileMethods): Kestrel sends a HEAD answer with the same headers and no body.
        app.MapMethods("/robots.txt", SeoRules.CrawlerFileMethods, (HttpContext context, SeoOptions seo, JurisdictionOptions jurisdictions) =>
        {
            // A site open only in part (Seo:IndexAllowList) gets the public robots.txt: the pages left out still say
            // noindex, and a crawler must be allowed to read them to see it (a page closed by robots.txt but linked
            // from an open one can be listed as a bare address).
            var host = context.Request.Host.Host;
            var isPublic = SeoRules.IsPublicHost(seo, jurisdictions, host) || SeoRules.IsPartlyOpenHost(seo, jurisdictions, host);
            return Results.Text(SeoRules.RobotsTxt(isPublic, Origin(context)), "text/plain", Encoding.UTF8);
        });

        app.MapMethods("/sitemap.xml", SeoRules.CrawlerFileMethods, async (HttpContext context, SeoOptions seo, JurisdictionOptions jurisdictions,
            ObligationData obligations, GuideLibrary guides, NewsLibrary news) =>
        {
            var host = context.Request.Host.Host;
            var partlyOpen = SeoRules.IsPartlyOpenHost(seo, jurisdictions, host);
            if (!SeoRules.IsPublicHost(seo, jurisdictions, host) && !partlyOpen) return Results.NotFound();

            var jurisdiction = RequestJurisdiction.Get(context);
            var today = Localization.OntarioClock.Today;
            var rules = (await obligations.PublicListAsync(jurisdiction, cancellationToken: context.RequestAborted))
                .Select(o =>
                {
                    var from = DateOnly.FromDateTime(o.EffectiveFrom);
                    return new SitemapRule(o.Slug, from.Year > 2000 && from <= today ? from : null);
                });
            var pages = Sitemap.Pages(jurisdiction, rules, guides, news, Legal.LegalInfo.Updated);
            if (partlyOpen) pages = Sitemap.OnlyGroups(pages, seo.AllowedGroups(jurisdictions.Hosts[host]));
            var document = Sitemap.Build(Origin(context), jurisdiction, pages);
            return Results.Text(document.Declaration + document.ToString(System.Xml.Linq.SaveOptions.DisableFormatting), "application/xml", Encoding.UTF8);
        });
    }

    /// <summary>The province site's own address: the canonical domain, never another province's.</summary>
    public static string Origin(HttpContext context) => SeoRules.Origin(
        context.RequestServices.GetRequiredService<JurisdictionOptions>(), RequestJurisdiction.Get(context),
        $"{context.Request.Scheme}://{context.Request.Host}");
}
