using Complice.Core.Rules;
using Complice.Web.Localization;
using Microsoft.AspNetCore.Mvc.RazorPages;

namespace Complice.Web.Pages;

public class IndexModel(JurisdictionData jurisdictions) : PageModel
{
    public string JurisdictionCode { get; private set; } = "ON";
    public string JurisdictionName { get; private set; } = "";

    public async Task OnGetAsync(CancellationToken cancellationToken)
    {
        JurisdictionCode = RequestJurisdiction.Get(HttpContext);
        var all = await jurisdictions.ListAsync(activeOnly: false, cancellationToken);
        JurisdictionName = all.FirstOrDefault(j => j.JurisdictionCode == JurisdictionCode)?.Name(Cultures.Current(HttpContext))
            ?? JurisdictionCode;
    }
}
