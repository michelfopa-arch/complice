using System.Globalization;
using Microsoft.AspNetCore.Localization;
using Microsoft.AspNetCore.Mvc.ApplicationModels;

namespace Complice.Web.Localization;

/// <summary>French and English (AD-15): the first URL segment is the language, "/en/..." or "/fr/...".</summary>
public static class Cultures
{
    public const string RouteKey = "culture";
    public const string CookieName = "complice-lang";
    public static readonly string[] Supported = ["en", "fr"];

    /// <summary>"en" → en-CA and "fr" → fr-CA, for Canadian date and money formats.</summary>
    public static CultureInfo ToCultureInfo(string language) => new(language == "fr" ? "fr-CA" : "en-CA");

    public static bool IsSupported(string? language) => language is "en" or "fr";

    /// <summary>
    /// The colon that joins a label and a link in a text email: French puts a non-breaking space before it (OQLF),
    /// "Lire et signer : https://…"; English does not.
    /// </summary>
    public static string Colon(string? language) => language == "fr" ? "\u00a0: " : ": ";

    /// <summary>The current request's language, "en" or "fr".</summary>
    public static string Current(HttpContext context) =>
        context.GetRouteValue(RouteKey) as string is { } value && IsSupported(value) ? value : "en";

    /// <summary>The same page in the other language: swaps the first path segment.</summary>
    public static string AlternatePath(HttpContext context)
    {
        var current = Current(context);
        var other = current == "fr" ? "en" : "fr";
        var path = context.Request.Path.Value ?? "/";
        var rest = path.Length > 3 && path.StartsWith($"/{current}/", StringComparison.OrdinalIgnoreCase) ? path[3..] : "";
        return $"/{other}{rest}{context.Request.QueryString}";
    }

    /// <summary>Language for a visitor arriving at "/": saved choice, then (outside Québec) browser language, then the province default.</summary>
    public static string ForVisitor(HttpContext context, string jurisdictionCode)
    {
        if (context.Request.Cookies.TryGetValue(CookieName, out var saved) && IsSupported(saved)) return saved!;

        // Québec is French first (roadmap #28): the browser language does not switch the first visit to English.
        if (jurisdictionCode == "QC") return "fr";

        var browser = context.Request.GetTypedHeaders().AcceptLanguage
            .OrderByDescending(l => l.Quality ?? 1)
            .Select(l => l.Value.Value?[..Math.Min(2, l.Value.Value.Length)].ToLowerInvariant())
            .FirstOrDefault(IsSupported);
        if (browser is not null) return browser;

        return jurisdictionCode == "QC" ? "fr" : "en";
    }
}

/// <summary>Reads the language from the route value set by <see cref="CulturePrefixConvention"/>.</summary>
public sealed class RouteCultureProvider : RequestCultureProvider
{
    public override Task<ProviderCultureResult?> DetermineProviderCultureResult(HttpContext httpContext)
    {
        var language = httpContext.GetRouteValue(Cultures.RouteKey) as string;
        if (!Cultures.IsSupported(language)) return NullProviderCultureResult;

        var culture = Cultures.ToCultureInfo(language!).Name;
        return Task.FromResult<ProviderCultureResult?>(new ProviderCultureResult(culture, culture));
    }
}

/// <summary>Puts "{culture}/" in front of every Razor Page route: /en/account/signin, /fr/account/signin.</summary>
public sealed class CulturePrefixConvention : IPageRouteModelConvention
{
    public void Apply(PageRouteModel model)
    {
        foreach (var selector in model.Selectors)
        {
            // A page with its own address (@page "/tools/job-posting-checker") gets the prefix too.
            var template = (selector.AttributeRouteModel?.Template ?? "").TrimStart('~', '/');
            selector.AttributeRouteModel!.Template = string.IsNullOrEmpty(template)
                ? "{culture:regex(^(en|fr)$)}"
                : $"{{culture:regex(^(en|fr)$)}}/{template}";
        }
    }
}
