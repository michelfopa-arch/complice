using System.Globalization;
using System.Text.Encodings.Web;
using System.Text.Json;
using System.Text.Json.Nodes;

namespace Complice.Core.Seo;

/// <summary>
/// Structured data (schema.org, JSON-LD) for the public pages: Organization and WebSite on home, BreadcrumbList on
/// guides and rules, Article on guides and news, FAQPage on the help page (the only page written as questions and answers).
/// </summary>
public static partial class JsonLd
{
    // The default encoder escapes <, >, & and quotes, so "</script>" in a title can never close the script block.
    private static readonly JsonSerializerOptions Options = new() { Encoder = JavaScriptEncoder.Default };

    public const string Context = "https://schema.org";

    /// <summary>The JSON text to put inside &lt;script type="application/ld+json"&gt;.</summary>
    public static string Serialize(JsonObject data) => data.ToJsonString(Options);

    public static JsonObject Organization(string jurisdiction, string origin, string language) => new()
    {
        ["@context"] = Context,
        ["@type"] = "Organization",
        ["@id"] = $"{origin}/#organization",
        ["name"] = SeoRules.SiteName(jurisdiction),
        ["url"] = $"{origin}/{language}",
        ["areaServed"] = new JsonObject { ["@type"] = "AdministrativeArea", ["name"] = SeoRules.ProvinceName(jurisdiction) },
    };

    public static JsonObject WebSite(string jurisdiction, string origin, string language) => new()
    {
        ["@context"] = Context,
        ["@type"] = "WebSite",
        ["name"] = SeoRules.SiteName(jurisdiction),
        ["url"] = $"{origin}/{language}",
        ["inLanguage"] = $"{language}-CA",
        ["publisher"] = new JsonObject { ["@id"] = $"{origin}/#organization" },
    };

    /// <summary>The trail of links above a page: (name, absolute address), from home to the page itself.</summary>
    public static JsonObject BreadcrumbList(IEnumerable<(string Name, string Url)> trail)
    {
        var items = new JsonArray();
        var position = 1;
        foreach (var (name, url) in trail)
            items.Add(new JsonObject { ["@type"] = "ListItem", ["position"] = position++, ["name"] = name, ["item"] = url });
        return new JsonObject { ["@context"] = Context, ["@type"] = "BreadcrumbList", ["itemListElement"] = items };
    }

    /// <summary>
    /// A guide or a news item. Only the dates the content gives: dateModified always, datePublished when known.
    /// Author and publisher are the province's Complice site, which the Organization on home describes.
    /// </summary>
    public static JsonObject Article(
        string type, string jurisdiction, string origin, string url, string language, string headline, string description,
        DateOnly modified, DateOnly? published = null)
    {
        var organization = new JsonObject
        {
            ["@type"] = "Organization", ["@id"] = $"{origin}/#organization", ["name"] = SeoRules.SiteName(jurisdiction), ["url"] = $"{origin}/{language}",
        };
        var article = new JsonObject
        {
            ["@context"] = Context,
            ["@type"] = type,
            ["headline"] = headline.Length <= 110 ? headline : headline[..109].TrimEnd() + "…",
            ["description"] = description,
            ["inLanguage"] = $"{language}-CA",
            ["mainEntityOfPage"] = url,
            ["url"] = url,
        };
        if (published is { } p) article["datePublished"] = Date(p);
        article["dateModified"] = Date(modified);
        article["author"] = organization;
        article["publisher"] = organization.DeepClone();
        return article;
    }

    /// <summary>Questions and answers, as plain text.</summary>
    public static JsonObject FaqPage(IEnumerable<(string Question, string Answer)> entries, string language)
    {
        var questions = new JsonArray();
        foreach (var (question, answer) in entries)
            questions.Add(new JsonObject
            {
                ["@type"] = "Question",
                ["name"] = question,
                ["acceptedAnswer"] = new JsonObject { ["@type"] = "Answer", ["text"] = answer },
            });
        return new JsonObject { ["@context"] = Context, ["@type"] = "FAQPage", ["inLanguage"] = $"{language}-CA", ["mainEntity"] = questions };
    }

    /// <summary>
    /// The questions of a page written as &lt;details&gt;&lt;summary&gt;question&lt;/summary&gt;answer&lt;/details&gt;
    /// (the help page), as plain text: the structured data says exactly what the page shows.
    /// </summary>
    public static IReadOnlyList<(string Question, string Answer)> QuestionsFromDetails(string html) =>
        DetailsBlock().Matches(html)
            .Select(m => (PlainText(m.Groups["q"].Value), PlainText(m.Groups["a"].Value)))
            .Where(e => e.Item1.Length > 0 && e.Item2.Length > 0)
            .ToList();

    private static string PlainText(string html) =>
        string.Join(' ', System.Net.WebUtility.HtmlDecode(Tag().Replace(html, " "))
            .Split((char[]?)null, StringSplitOptions.RemoveEmptyEntries))
            .Replace(" .", ".").Replace(" ,", ",").Replace(" )", ")").Replace("( ", "(");

    [System.Text.RegularExpressions.GeneratedRegex(@"<details[^>]*>\s*<summary[^>]*>(?<q>.*?)</summary>(?<a>.*?)</details>",
        System.Text.RegularExpressions.RegexOptions.Singleline | System.Text.RegularExpressions.RegexOptions.IgnoreCase)]
    private static partial System.Text.RegularExpressions.Regex DetailsBlock();

    [System.Text.RegularExpressions.GeneratedRegex("<[^>]+>")]
    private static partial System.Text.RegularExpressions.Regex Tag();

    private static string Date(DateOnly date) => date.ToString("yyyy-MM-dd", CultureInfo.InvariantCulture);
}
