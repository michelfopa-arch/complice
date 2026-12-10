using System.Security.Claims;
using Complice.Core.Rules;
using Complice.Core.Tenants;
using Complice.Web.Auth;
using Complice.Web.Localization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.RazorPages;

namespace Complice.Web.Pages.App;

/// <summary>Owner dashboard: the business and the obligations that apply to it. Sends a user without a business to the setup first.</summary>
public class IndexModel(BusinessData business, ObligationData obligations) : PageModel
{
    public string Email { get; private set; } = "";
    public BusinessProfile? Business { get; private set; }
    public IReadOnlyList<Obligation> Obligations { get; private set; } = [];
    public bool JustSaved { get; private set; }
    public string Culture => Cultures.Current(HttpContext);

    public async Task<IActionResult> OnGetAsync(CancellationToken cancellationToken)
    {
        if (UserClaims.TenantId(User) is not { } tenantId)
        {
            return RedirectToPage("/App/Business", new { culture = Culture });
        }

        Business = await business.GetAsync(tenantId, cancellationToken);
        if (Business is null) return NotFound();

        if (Business.AllEmployeesInJurisdiction)
        {
            Obligations = await obligations.ForTenantAsync(tenantId, cancellationToken: cancellationToken);
        }

        Email = User.FindFirstValue(ClaimTypes.Email) ?? "";
        JustSaved = TempData[BusinessModel.SavedKey] is true;
        return Page();
    }
}
