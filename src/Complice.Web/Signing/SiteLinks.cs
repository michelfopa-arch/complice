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

    /// <summary>
    /// The province site without a web request (background emails such as the staff reminders, roadmap #87): only from
    /// the configured site addresses. Throws when the province has none, rather than send a link to the wrong site.
    /// </summary>
    public static string Origin(JurisdictionOptions jurisdictions, string jurisdictionCode) =>
        jurisdictions.BaseUrls.TryGetValue(jurisdictionCode, out var baseUrl) && !string.IsNullOrWhiteSpace(baseUrl)
            ? baseUrl.TrimEnd('/')
            : throw new InvalidOperationException($"Jurisdictions:BaseUrls:{jurisdictionCode} is missing: links sent by email need the site address.");

    public static string Signing(JurisdictionOptions jurisdictions, string jurisdictionCode, string culture, string token) =>
        $"{Origin(jurisdictions, jurisdictionCode)}/{culture}/sign/{token}";
}
