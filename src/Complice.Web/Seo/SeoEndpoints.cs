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
/// no sitemap: the same setting opens both at the public launch (docs/seo/search-console.md).
/// </summary>
public static class SeoEndpoints
{
    public static void MapSeo(this WebApplication app)
    {
        app.MapGet("/robots.txt", (HttpContext context, SeoOptions seo, JurisdictionOptions jurisdictions) =>
        {
            var isPublic = SeoRules.IsPublicHost(seo, jurisdictions, context.Request.Host.Host);
            return Results.Text(SeoRules.RobotsTxt(isPublic, Origin(context)), "text/plain", Encoding.UTF8);
        });

        app.MapGet("/sitemap.xml", async (HttpContext context, SeoOptions seo, JurisdictionOptions jurisdictions,
            ObligationData obligations, GuideLibrary guides, NewsLibrary news) =>
        {
            if (!SeoRules.IsPublicHost(seo, jurisdictions, context.Request.Host.Host)) return Results.NotFound();

            var jurisdiction = RequestJurisdiction.Get(context);
            var today = Localization.OntarioClock.Today;
            var rules = (await obligations.PublicListAsync(jurisdiction, cancellationToken: context.RequestAborted))
                .Select(o =>
                {
                    var from = DateOnly.FromDateTime(o.EffectiveFrom);
                    return new SitemapRule(o.Slug, from.Year > 2000 && from <= today ? from : null);
                });
            var pages = Sitemap.Pages(jurisdiction, rules, guides, news, Legal.LegalInfo.Updated);
            var document = Sitemap.Build(Origin(context), jurisdiction, pages);
            return Results.Text(document.Declaration + document.ToString(System.Xml.Linq.SaveOptions.DisableFormatting), "application/xml", Encoding.UTF8);
        });
    }

    /// <summary>The province site's own address: the canonical domain, never another province's.</summary>
    public static string Origin(HttpContext context) => SeoRules.Origin(
        context.RequestServices.GetRequiredService<JurisdictionOptions>(), RequestJurisdiction.Get(context),
        $"{context.Request.Scheme}://{context.Request.Host}");
}
