using Complice.Core.Jurisdictions;

namespace Complice.Web.Signing;

/// <summary>
/// Links sent to people outside the app (signing links, the closing download) use the business's own province site,
/// never the address the owner happens to be on: Québec content is never served from the Ontario domain.
/// </summary>
public static class SiteLinks
{
    public static string Origin(HttpContext context, string jurisdictionCode) =>
        Complice.Core.Seo.SeoRules.Origin(context.RequestServices.GetRequiredService<JurisdictionOptions>(), jurisdictionCode,
            $"{context.Request.Scheme}://{context.Request.Host}");

    public static string Signing(HttpContext context, string jurisdictionCode, string culture, string token) =>
        $"{Origin(context, jurisdictionCode)}/{culture}/sign/{token}";
}
