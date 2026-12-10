using Complice.Core.Policies;
using Complice.Web.Auth;
using Complice.Web.Localization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.RazorPages;

namespace Complice.Web.Pages.App;

/// <summary>The policy templates of the business's province, and which ones it adopted.</summary>
public class PoliciesModel(PolicyData policies) : PageModel
{
    public IReadOnlyList<PolicySummary> Policies { get; private set; } = [];
    public string Culture => Cultures.Current(HttpContext);

    public async Task<IActionResult> OnGetAsync(CancellationToken cancellationToken)
    {
        if (UserClaims.TenantId(User) is not { } tenantId) return RedirectToPage("/App/Business", new { culture = Culture });
        Policies = await policies.ListAsync(tenantId, cancellationToken);
        return Page();
    }
}
