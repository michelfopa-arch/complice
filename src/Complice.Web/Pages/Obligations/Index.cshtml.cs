using Complice.Core.Rules;
using Complice.Web.Localization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.RazorPages;

namespace Complice.Web.Pages.Obligations;

/// <summary>Public list of the province's workplace obligations, grouped by kind. Brings owners in from search.</summary>
public class IndexModel(ObligationData obligations, JurisdictionData jurisdictions) : PageModel
{
    public string Culture => Cultures.Current(HttpContext);
    public string JurisdictionName { get; private set; } = "";
    public IReadOnlyList<IGrouping<string, PublicObligation>> Groups { get; private set; } = [];

    public async Task<IActionResult> OnGetAsync(CancellationToken cancellationToken)
    {
        var code = RequestJurisdiction.Get(HttpContext);
        var all = await obligations.PublicListAsync(code, cancellationToken: cancellationToken);
        if (all.Count == 0) return NotFound();

        JurisdictionName = (await jurisdictions.ListAsync(activeOnly: false, cancellationToken))
            .FirstOrDefault(j => j.JurisdictionCode == code)?.Name(Culture) ?? code;
        // Groups in the order their first obligation appears, which follows the rules' SortOrder.
        Groups = all.GroupBy(o => o.Category).ToList();
        return Page();
    }
}
