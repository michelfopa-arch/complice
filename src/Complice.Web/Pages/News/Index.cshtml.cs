using Complice.Core.News;
using Complice.Web.Localization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.RazorPages;

namespace Complice.Web.Pages.News;

/// <summary>"What changed in Ontario law": rules that took effect and deadlines coming up, newest date first.</summary>
public class IndexModel(NewsLibrary library) : PageModel
{
    public string Culture => Cultures.Current(HttpContext);
    public IReadOnlyList<NewsItem> Items { get; private set; } = [];

    public IActionResult OnGet()
    {
        Items = library.For(RequestJurisdiction.Get(HttpContext));
        if (Items.Count == 0) return NotFound();
        return Page();
    }
}
