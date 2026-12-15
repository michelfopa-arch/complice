using Complice.Core.Billing;
using Complice.Core.Policies;
using Complice.Web.Auth;
using Complice.Web.Localization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.RazorPages;

namespace Complice.Web.Pages.App;

/// <summary>The policy templates of the business's province, which ones it adopted, and its own policies (roadmap #40).</summary>
public class PoliciesModel(PolicyData policies, BillingData billing, Complice.Core.Employees.EmployeeData employees) : PageModel
{
    public const string MessageKey = "PoliciesMessage";

    public IReadOnlyList<PolicySummary> Policies { get; private set; } = [];
    public IReadOnlyList<OwnPolicySummary> OwnPolicies { get; private set; } = [];
    /// <summary>A paid plan or the trial: own policies can be added.</summary>
    public bool HasPaidFeatures { get; private set; }
    /// <summary>Who has anything to sign, for "Send all unsigned policies" (roadmap #87).</summary>
    public SendAllSummary SendAll { get; private set; } = new(0, 0);
    public string? Message { get; private set; }
    public string Culture => Cultures.Current(HttpContext);

    public async Task<IActionResult> OnGetAsync(CancellationToken cancellationToken)
    {
        if (UserClaims.TenantId(User) is not { } tenantId) return RedirectToPage("/App/Business", new { culture = Culture });
        Policies = await policies.ListAsync(tenantId, cancellationToken);
        OwnPolicies = await policies.ListOwnAsync(tenantId, cancellationToken);
        HasPaidFeatures = (await billing.GetPlanAsync(tenantId, cancellationToken))?.HasPaidFeatures == true;
        if (HasPaidFeatures) SendAll = SendAllSummary.Of(await employees.PeopleToSignAsync(tenantId, cancellationToken));
        Message = TempData[MessageKey] as string;
        return Page();
    }
}
