using Complice.Core.Guides;
using Complice.Web.Localization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.RazorPages;

namespace Complice.Web.Pages.Guides;

/// <summary>Public list of the answer pages, by group.</summary>
public class IndexModel(GuideLibrary library) : PageModel
{
    public string Culture => Cultures.Current(HttpContext);
    public IReadOnlyList<IGrouping<string, Guide>> Groups { get; private set; } = [];

    /// <summary>The province's overview video (roadmap #64), loaded only after a click; none on the Ontario site yet.</summary>
    public GuideVideo? Video { get; private set; }

    public IActionResult OnGet()
    {
        var guides = library.For(RequestJurisdiction.Get(HttpContext));
        if (guides.Count == 0) return NotFound();
        Groups = guides.GroupBy(g => g.Group).ToList();
        Video = Videos.ForGuides(RequestJurisdiction.Get(HttpContext));
        return Page();
    }
}
