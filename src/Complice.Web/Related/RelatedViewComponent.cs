using Complice.Core.Guides;
using Complice.Core.Rules;
using Microsoft.AspNetCore.Mvc;

namespace Complice.Web.Related;

/// <summary>
/// The "Related" block of the public guides, tools and rule pages (roadmap #62). The links come from the guides' data
/// (Guides/Content/*.json) and PublicTools through RelatedLinks, and only point to pages of the province's site that
/// shows the block.
/// </summary>
public class RelatedViewComponent(GuideLibrary library, ObligationData obligations) : ViewComponent
{
    /// <summary>
    /// One of guide, tool (a PublicTools page) or obligationCode says whose block it is. rules: the province's public
    /// rules when the page already has them (saves a query).
    /// </summary>
    public async Task<IViewComponentResult> InvokeAsync(
        Guide? guide = null, string? tool = null, string? obligationCode = null, IReadOnlyList<PublicObligation>? rules = null)
    {
        var jurisdiction = RequestJurisdiction.Get(HttpContext);
        rules ??= await obligations.PublicListAsync(jurisdiction, cancellationToken: HttpContext.RequestAborted);
        var links = guide is not null ? RelatedLinks.ForGuide(library, jurisdiction, rules, guide)
            : tool is not null ? RelatedLinks.ForTool(library, jurisdiction, rules, tool)
            : obligationCode is not null ? RelatedLinks.ForObligation(library, jurisdiction, rules, obligationCode)
            : RelatedLinks.None;
        return View(links);
    }
}
