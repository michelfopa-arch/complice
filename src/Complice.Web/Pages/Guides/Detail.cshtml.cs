using Complice.Core.Guides;
using Complice.Core.Rules;
using Complice.Web.Localization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.RazorPages;

namespace Complice.Web.Pages.Guides;

/// <summary>One public answer page: direct answer, who it applies to, steps, sources, next step (content plan).</summary>
public class DetailModel(GuideLibrary library, ObligationData obligations) : PageModel
{
    public string Culture => Cultures.Current(HttpContext);
    public Guide? Guide { get; private set; }
    public IReadOnlyList<PublicObligation> Rules { get; private set; } = [];
    public IReadOnlyList<Guide> Related { get; private set; } = [];

    public async Task<IActionResult> OnGetAsync(string slug, CancellationToken cancellationToken)
    {
        var jurisdiction = RequestJurisdiction.Get(HttpContext);
        Guide = library.Find(slug, jurisdiction);
        if (Guide is null) return NotFound();

        // One address per guide and language: "/fr/guides/vacation-pay" goes to "/fr/guides/paie-de-vacances".
        var canonical = Guide.SlugFor(Culture);
        if (slug != canonical) return RedirectToPagePermanent("/Guides/Detail", new { culture = Culture, slug = canonical });

        if (Guide.Obligations.Count > 0)
        {
            var all = await obligations.PublicListAsync(jurisdiction, cancellationToken: cancellationToken);
            Rules = Guide.Obligations.Select(code => all.FirstOrDefault(o => o.ObligationCode == code)).OfType<PublicObligation>().ToList();
        }
        Related = library.For(jurisdiction).Where(g => g.Group == Guide.Group && g.Slug != Guide.Slug).ToList();
        return Page();
    }
}
