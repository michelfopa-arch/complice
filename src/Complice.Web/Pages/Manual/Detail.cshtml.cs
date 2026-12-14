using Complice.Core.Guides;
using Complice.Web.Localization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.RazorPages;

namespace Complice.Web.Pages.Manual;

/// <summary>One page of the user guide: what the task is for, the steps on the real screens, screenshots, what next.</summary>
public class DetailModel : PageModel
{
    public string Culture => Cultures.Current(HttpContext);
    public UserGuidePage? GuidePage { get; private set; }

    public IActionResult OnGet(string guide, string slug)
    {
        GuidePage = UserGuide.Find(slug);
        if (GuidePage is null) return NotFound();

        // One address per page and language: "/fr/user-guide/add-your-staff" goes to "/fr/guide-utilisation/ajouter-votre-personnel".
        var canonical = UserGuide.PathFor(GuidePage, Culture);
        if ($"/{guide}/{slug}" != canonical) return RedirectPermanent($"/{Culture}{canonical}");
        return Page();
    }
}
