using Complice.Core.Rules;
using Complice.Web.Localization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.RazorPages;

namespace Complice.Web.Pages.Obligations;

/// <summary>Public page for one obligation: what it asks, who it applies to, the official sources, how Complice helps.</summary>
public class DetailModel(ObligationData obligations, JurisdictionData jurisdictions) : PageModel
{
    public string Culture => Cultures.Current(HttpContext);
    public string JurisdictionName { get; private set; } = "";
    public string JurisdictionCode { get; private set; } = "";
    public PublicObligation? Obligation { get; private set; }
    public IReadOnlyList<PublicObligation> Related { get; private set; } = [];

    /// <summary>Conditions grouped by setup question: "How many people work...?" → 25 to 49, 50 to 99, 100 or more.</summary>
    public IReadOnlyList<IGrouping<string, ObligationConditionText>> Conditions { get; private set; } = [];

    public async Task<IActionResult> OnGetAsync(string slug, CancellationToken cancellationToken)
    {
        var code = RequestJurisdiction.Get(HttpContext);
        JurisdictionCode = code;
        var all = await obligations.PublicListAsync(code, cancellationToken: cancellationToken);
        var wanted = PublicObligation.FromSlug(slug);
        Obligation = all.FirstOrDefault(o => o.ObligationCode == wanted);
        if (Obligation is null) return NotFound();

        // One address per obligation: "/en/obligations/Job-Postings" goes to the lowercase address.
        if (slug != Obligation.Slug) return RedirectToPagePermanent("/Obligations/Detail", new { culture = Culture, slug = Obligation.Slug });

        JurisdictionName = (await jurisdictions.ListAsync(activeOnly: false, cancellationToken))
            .FirstOrDefault(j => j.JurisdictionCode == code)?.Name(Culture) ?? code;
        Conditions = Obligation.Conditions.OrderBy(c => c.QuestionOrder).ThenBy(c => c.OptionOrder)
            .GroupBy(c => c.Question(Culture)).ToList();
        Related = all.Where(o => o.Category == Obligation.Category && o.ObligationCode != Obligation.ObligationCode).Take(5).ToList();
        return Page();
    }
}
