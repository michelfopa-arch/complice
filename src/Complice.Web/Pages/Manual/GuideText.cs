using System.Text;
using System.Text.Encodings.Web;
using System.Text.RegularExpressions;
using Complice.Core.Guides;
using Microsoft.AspNetCore.Html;
using Microsoft.Extensions.Localization;

namespace Complice.Web.Pages.Manual;

/// <summary>
/// The texts of one user guide page, from the shared resources ("Ug{Key}Title", "Ug{Key}Step1"…), with the Québec
/// site's "__QC" texts where its wording differs (ProvinceLocalizer). A step names a button or a label of the app as
/// "[[Key]]" (or "[[Key|argument]]" for a text with "{0}"): it is shown in bold from the app's own text, so the guide
/// always gives the label the screen shows, in the page's language.
/// </summary>
public sealed partial class GuideText(IStringLocalizer<SharedResource> t, UserGuidePage page)
{
    public UserGuidePage Page { get; } = page;

    public string Title => t[$"Ug{Page.Key}Title"];
    public string Description => t[$"Ug{Page.Key}Description"];
    public string Purpose => t[$"Ug{Page.Key}Purpose"];
    public string? Next => Optional($"Ug{Page.Key}Next");

    public IReadOnlyList<string> Steps => Numbered("Step");
    public IReadOnlyList<string> Notes => Numbered("Note");

    /// <summary>Each screenshot's name with its caption (also its alternative text).</summary>
    public IReadOnlyList<(string Name, string Caption)> Screenshots =>
        Page.Screenshots.Select((name, i) => (name, t[$"Ug{Page.Key}Shot{i + 1}"].Value)).ToList();

    private IReadOnlyList<string> Numbered(string part)
    {
        var list = new List<string>();
        for (var i = 1; Optional($"Ug{Page.Key}{part}{i}") is { } text; i++) list.Add(text);
        return list;
    }

    private string? Optional(string name)
    {
        var text = t[name];
        return text.ResourceNotFound ? null : text.Value;
    }

    /// <summary>The text, HTML-encoded, with each "[[Key]]" replaced by the app's label in bold.</summary>
    public IHtmlContent Html(string text) => Render(text, t);

    public static IHtmlContent Render(string text, IStringLocalizer t)
    {
        var html = new StringBuilder();
        var last = 0;
        foreach (Match label in Label().Matches(text))
        {
            html.Append(HtmlEncoder.Default.Encode(text[last..label.Index]));
            var key = label.Groups["key"].Value;
            var value = label.Groups["arg"].Success ? t[key, label.Groups["arg"].Value] : t[key];
            html.Append("<strong class=\"ui-label\">").Append(HtmlEncoder.Default.Encode(value)).Append("</strong>");
            last = label.Index + label.Length;
        }
        html.Append(HtmlEncoder.Default.Encode(text[last..]));
        return new HtmlString(html.ToString());
    }

    /// <summary>"[[SendCodeButton]]" or "[[RequestSignaturesButton|3]]".</summary>
    [GeneratedRegex(@"\[\[(?<key>[A-Za-z0-9_]+)(\|(?<arg>[^\]]*))?\]\]")]
    public static partial Regex Label();
}
