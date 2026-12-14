using Complice.Core.Guides;
using Complice.Web.Localization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.RazorPages;

namespace Complice.Web.Pages.Guides;

/// <summary>
/// One public answer page: direct answer, who it applies to, steps, the next step, the rules quiz as the main call to
/// action (roadmap #60), sources, and the related tools, rules and guides (roadmap #62, the Related view component).
/// </summary>
public class DetailModel(GuideLibrary library) : PageModel
{
    public string Culture => Cultures.Current(HttpContext);
    public Guide? Guide { get; private set; }

    public IActionResult OnGet(string slug)
    {
        Guide = library.Find(slug, RequestJurisdiction.Get(HttpContext));
        if (Guide is null) return NotFound();

        // One address per guide and language: "/fr/guides/vacation-pay" goes to "/fr/guides/paie-de-vacances".
        var canonical = Guide.SlugFor(Culture);
        if (slug != canonical) return RedirectToPagePermanent("/Guides/Detail", new { culture = Culture, slug = canonical });
        return Page();
    }
}
