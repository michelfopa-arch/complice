using Complice.Core.Guides;
using Complice.Core.News;
using Complice.Core.Rules;
using Complice.Web.Localization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.RazorPages;

namespace Complice.Web.Pages.News;

/// <summary>One change or deadline: what it says, what to do, the guides and rules behind it, the official sources.</summary>
public class DetailModel(NewsLibrary library, GuideLibrary guides, ObligationData obligations) : PageModel
{
    public string Culture => Cultures.Current(HttpContext);
    public NewsItem? Item { get; private set; }
    public IReadOnlyList<Guide> Guides { get; private set; } = [];
    public IReadOnlyList<PublicObligation> Rules { get; private set; } = [];

    public async Task<IActionResult> OnGetAsync(string slug, CancellationToken cancellationToken)
    {
        var jurisdiction = RequestJurisdiction.Get(HttpContext);
        Item = library.Find(slug);
        if (Item is null || !string.Equals(Item.Jurisdiction, jurisdiction, StringComparison.OrdinalIgnoreCase)) return NotFound();

        // One address per item and language, as for guides.
        var canonical = Item.SlugFor(Culture);
        if (slug != canonical) return RedirectToPagePermanent("/News/Detail", new { culture = Culture, slug = canonical });

        Guides = Item.Guides.Select(guides.Find).OfType<Guide>().ToList();
        if (Item.Obligations.Count > 0)
        {
            var all = await obligations.PublicListAsync(jurisdiction, cancellationToken: cancellationToken);
            Rules = Item.Obligations.Select(code => all.FirstOrDefault(o => o.ObligationCode == code)).OfType<PublicObligation>().ToList();
        }
        return Page();
    }
}
