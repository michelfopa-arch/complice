using System.Text.Json.Nodes;
using Complice.Core.Seo;
using Complice.Web.Localization;
using Microsoft.AspNetCore.Mvc.ViewFeatures;

namespace Complice.Web.Seo;

/// <summary>Collects a page's structured data (JSON-LD) for _SeoHead, with addresses on the page's own province domain.</summary>
public static class StructuredData
{
    public static void Add(ViewDataDictionary viewData, JsonObject item)
    {
        if (viewData["JsonLd"] is not List<JsonObject> list) viewData["JsonLd"] = list = [];
        list.Add(item);
    }

    /// <summary>"/en/guides" → "https://compliceontario.ca/en/guides".</summary>
    public static string Url(HttpContext context, string path) => SeoEndpoints.Origin(context) + path;

    /// <summary>Home → section → page, for a page under a section such as the guides or the rules.</summary>
    public static JsonObject Breadcrumbs(HttpContext context, string sectionName, string sectionPath, string pageName)
    {
        var language = Cultures.Current(context);
        return JsonLd.BreadcrumbList(
        [
            (SeoRules.SiteName(RequestJurisdiction.Get(context)), Url(context, $"/{language}")),
            (sectionName, Url(context, $"/{language}{sectionPath}")),
            (pageName, Url(context, (context.Request.Path.Value ?? "").ToLowerInvariant())),
        ]);
    }
}
