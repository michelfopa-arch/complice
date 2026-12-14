using Complice.Core.Guides;
using Complice.Web.Localization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.RazorPages;

namespace Complice.Web.Pages.Manual;

/// <summary>The user guide's contents: one link a task, in the order a new business meets them.</summary>
public class IndexModel : PageModel
{
    public string Culture => Cultures.Current(HttpContext);

    public IActionResult OnGet(string guide)
    {
        // One address per language: "/fr/user-guide" goes to "/fr/guide-utilisation".
        var canonical = UserGuide.ContentsPath(Culture);
        if ("/" + guide != canonical) return RedirectPermanent($"/{Culture}{canonical}");
        return Page();
    }
}
