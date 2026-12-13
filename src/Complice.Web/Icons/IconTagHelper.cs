using Microsoft.AspNetCore.Mvc.Rendering;
using Microsoft.AspNetCore.Mvc.ViewFeatures;
using Microsoft.AspNetCore.Razor.TagHelpers;

namespace Complice.Web.Icons;

/// <summary>
/// <c>&lt;icon name="people" /&gt;</c>: one icon from the self-hosted sprite wwwroot/lib/bootstrap-icons/icons.svg
/// (roadmap #34). No CDN and no font. Decorative by default (aria-hidden); give <c>label</c>, already translated,
/// only when the icon is the only content of a link or button, so screen readers read it.
/// </summary>
[HtmlTargetElement("icon", TagStructure = TagStructure.WithoutEndTag)]
public sealed class IconTagHelper(IFileVersionProvider versions) : TagHelper
{
    public const string SpritePath = "/lib/bootstrap-icons/icons.svg";

    public string Name { get; set; } = "";

    /// <summary>Text read by screen readers when the icon stands alone; leave empty for a decorative icon.</summary>
    public string? Label { get; set; }

    [HtmlAttributeName("class")]
    public string? CssClass { get; set; }

    [ViewContext, HtmlAttributeNotBound]
    public ViewContext ViewContext { get; set; } = default!;

    public override void Process(TagHelperContext context, TagHelperOutput output)
    {
        var pathBase = ViewContext.HttpContext.Request.PathBase;
        var sprite = versions.AddFileVersionToPath(pathBase, pathBase + SpritePath);

        output.TagName = "svg";
        output.TagMode = TagMode.StartTagAndEndTag;
        output.Attributes.SetAttribute("class", string.IsNullOrWhiteSpace(CssClass) ? "bi" : "bi " + CssClass);
        output.Attributes.SetAttribute("width", "16");
        output.Attributes.SetAttribute("height", "16");
        output.Attributes.SetAttribute("focusable", "false");
        if (string.IsNullOrWhiteSpace(Label))
        {
            output.Attributes.SetAttribute("aria-hidden", "true");
        }
        else
        {
            output.Attributes.SetAttribute("role", "img");
            output.Attributes.SetAttribute("aria-label", Label);
        }
        output.Content.SetHtmlContent($"<use href=\"{System.Net.WebUtility.HtmlEncode(sprite)}#{System.Net.WebUtility.HtmlEncode(Name)}\"></use>");
    }
}
