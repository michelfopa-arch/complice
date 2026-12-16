using Microsoft.AspNetCore.Razor.TagHelpers;

namespace Complice.Web.TagHelpers;

/// <summary>
/// <c>scroll-on-load="@cond"</c> and <c>focus-on-load="@cond"</c>: write <c>data-scroll-on-load</c> or
/// <c>data-focus-on-load</c> (read by page.js) only when the condition is true. Razor writes every <c>data-*</c>
/// attribute even when its value is null, so <c>data-scroll-on-load="@(cond ? "" : null)"</c> marked every element
/// and the sign page opened at the quiz (simplify review 2026-12-16, bug B1).
/// </summary>
[HtmlTargetElement(Attributes = ScrollName)]
[HtmlTargetElement(Attributes = FocusName)]
public sealed class OnLoadTagHelper : TagHelper
{
    private const string ScrollName = "scroll-on-load";
    private const string FocusName = "focus-on-load";

    [HtmlAttributeName(ScrollName)]
    public bool ScrollOnLoad { get; set; }

    [HtmlAttributeName(FocusName)]
    public bool FocusOnLoad { get; set; }

    public override void Process(TagHelperContext context, TagHelperOutput output)
    {
        if (ScrollOnLoad) output.Attributes.SetAttribute(new TagHelperAttribute("data-scroll-on-load"));
        if (FocusOnLoad) output.Attributes.SetAttribute(new TagHelperAttribute("data-focus-on-load"));
    }
}
