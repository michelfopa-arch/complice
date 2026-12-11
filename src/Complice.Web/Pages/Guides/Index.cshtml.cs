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

    public IActionResult OnGet()
    {
        if (RequestJurisdiction.Get(HttpContext) != "ON") return NotFound();
        Groups = library.All.GroupBy(g => g.Group).ToList();
        return Page();
    }
}
